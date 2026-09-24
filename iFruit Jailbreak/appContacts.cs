using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;

namespace iFruitJailbreak
{
    public static class appContacts
    {
        private enum CallPhase { Idle, Dialing, Connected, Busy }

        private class ContactInfo
        {
            public string CustomText; 
            public string IconTxd;
        }

        private static readonly Dictionary<int, ContactInfo> _slotInfo = new Dictionary<int, ContactInfo>();

        private static CallPhase _phase = CallPhase.Idle;
        private static int _activeSlot = -1;
        private static int _connectAtGameTime;
        private static bool _justConnectedFlag;
        private static int _justConnectedSlot = -1;
        private static int _ringSoundId = -1;
        private static int _busySoundId = -1;
        private static int _busyEndsAtGameTime;

        // Per-slot overrides set by SetDialTimeout / SetBusy. A slot missing
        // from _dialTimeoutMs rings for the global DialingTimeMs.
        private static readonly Dictionary<int, int> _dialTimeoutMs = new Dictionary<int, int>();
        private static readonly HashSet<int> _busySlots = new HashSet<int>();
        private const int BusyToneMs = 5000;

        private static int _prevPhoneState = -1;
        private static int _repaintDueAtGameTime;
        private static int _lastRowMapHash;

        public static int DialingTimeMs = 4000;
        public static int DefaultSortKey = 4900;

        public static int AddContact(string customText, string iconLabel = ContactIcon.Default, bool allOwners = true, int sortKey = -1, bool listed = true)
        {
            if (string.IsNullOrEmpty(customText))
                throw new ArgumentException("customText cannot be empty.", nameof(customText));

            if (iconLabel.Length > GtaMemory.MaxContactIconLength)
                throw new ArgumentException("iconLabel is longer than " + GtaMemory.MaxContactIconLength +
                    " chars and cannot fit into the char sheet picture field.", nameof(iconLabel));

            if (sortKey < 0)
                sortKey = DefaultSortKey;
            if (sortKey >= GtaMemory.SortKeySentinel)
                sortKey = GtaMemory.SortKeySentinel - 1;

            // Находим любой свободный слот
            int slot = FindFreeSlot();

            ClearSlot(slot);

            // Registered before the claim marker goes down: scripts run on
            // separate fibers, so a sweep from another one must never see the
            // marker without an owner and reclaim the slot out from under us.
            _slotInfo[slot] = new ContactInfo { CustomText = customText, IconTxd = iconLabel };

            // DIA_/HC_N_/WEB_ dictionaries are not resident like CHAR_ ones;
            // without a stream-in request the phone draws a blank picture.
            IconTextures.Request(iconLabel);

            WriteIdentity(slot, customText, iconLabel);
            WriteSortKey(slot, sortKey);
            WriteClaimMarker(slot, GtaMemory.ClaimMarkerValue);

            int ownersTo = allOwners ? GtaMemory.MaxPhoneOwners : 1;
            for (int i = 0; i < ownersTo; i++)
            {
                int owner = allOwners ? i : Owner;
                SetPresenceForOwner(slot, owner, listed);
            }

            return slot;
        }

        // Binary compatibility: mods compiled before `listed` was added bind to
        // this exact 4-parameter signature. No defaults here, so source calls
        // still resolve to the overload above without ambiguity.
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static int AddContact(string customText, string iconLabel, bool allOwners, int sortKey)
        {
            return AddContact(customText, iconLabel, allOwners, sortKey, true);
        }

        private static int FindFreeSlot()
        {
            for (int slot = GtaMemory.ContactSlotPoolTop; slot >= GtaMemory.ContactSlotPoolBottom; slot--)
            {
                if (GtaMemory.IsReservedSlot(slot))
                    continue;

                if (_slotInfo.ContainsKey(slot))
                    continue;

                if (IsOrphanedClaim(slot))
                {
                    ClearSlot(slot);
                    return slot;
                }

                if (IsLiveContact(slot))
                    continue;

                return slot;
            }

            throw new InvalidOperationException(
                "iFruitJailbreak: All slots in the pool (" + GtaMemory.ContactSlotPoolBottom + ".." +
                GtaMemory.ContactSlotPoolTop + ") are occupied by ACTIVE contacts. Free up " +
                "unnecessary ones using RemoveContact");
        }

        public static void RemoveContact(int slot)
        {
            ContactInfo info;
            if (!_slotInfo.TryGetValue(slot, out info))
                return;

            ClearSlot(slot);
            _slotInfo.Remove(slot);
            _dialTimeoutMs.Remove(slot);
            _busySlots.Remove(slot);
            IconTextures.Release(info.IconTxd);

            if (_activeSlot == slot)
                ResetCallState();
        }

        /// <summary>
        /// How long <paramref name="slot"/> rings before it picks up (or
        /// reports busy), overriding <see cref="DialingTimeMs"/> for that slot
        /// alone. 0 answers at once; a negative value drops the override.
        /// Unlike the global setting, no 500 ms floor is applied.
        /// </summary>
        public static void SetDialTimeout(int slot, int milliseconds)
        {
            if (!_slotInfo.ContainsKey(slot))
                return;

            if (milliseconds < 0)
                _dialTimeoutMs.Remove(slot);
            else
                _dialTimeoutMs[slot] = milliseconds;
        }

        /// <summary>
        /// Marks <paramref name="slot"/> as engaged: a call to it rings as
        /// usual, then shows BUSY with the engaged tone for five seconds and
        /// hangs up. <see cref="JustConnected"/> never fires for such a call.
        /// </summary>
        public static void SetBusy(int slot, bool busy)
        {
            if (!_slotInfo.ContainsKey(slot))
                return;

            if (busy)
                _busySlots.Add(slot);
            else
                _busySlots.Remove(slot);
        }

        // A claimed slot with no _slotInfo entry belongs to nobody: either it
        // survived a game reload, or the script that added it was aborted
        // (an unhandled exception in ANY consuming script kills it mid-run).
        // Such a slot stays listed in the phone as a blank row that always
        // reports BUSY, because no live script paints or answers it. So the
        // sweep has to keep running, not just fire once at startup - back
        // then a second script was often still alive and holding the flag.
        private static int _nextOrphanSweepTime;
        private const int OrphanSweepIntervalMs = 2000;

        public static void Update()
        {
            AddonCompatCheck.Poll();

            int phoneState = GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Read<int>();
            int callee = GlobalVariable.Get(GtaMemory.ContactInvolvedInCallGlobal).Read<int>();

            if (Game.GameTime >= _nextOrphanSweepTime)
            {
                for (int slot = GtaMemory.ContactSlotPoolTop; slot >= GtaMemory.ContactSlotPoolBottom; slot--)
                {
                    if (GtaMemory.IsReservedSlot(slot))
                        continue;
                    if (IsOrphanedClaim(slot))
                        ClearSlot(slot);
                }
                _nextOrphanSweepTime = Game.GameTime + OrphanSweepIntervalMs;
            }

            MonitorContactList(phoneState);

            switch (_phase)
            {
                case CallPhase.Idle:
                    if (phoneState == GtaMemory.PhoneStateDialing && _slotInfo.ContainsKey(callee))
                    {
                        GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Write<int>(GtaMemory.PhoneStateInCall);

                        int dialMs;
                        if (!_dialTimeoutMs.TryGetValue(callee, out dialMs))
                            dialMs = Math.Max(DialingTimeMs, 500);

                        _activeSlot = callee;
                        _phase = CallPhase.Dialing;
                        _connectAtGameTime = Game.GameTime + dialMs;

                        if (dialMs > 0)
                            StartRingSound();

                        DrawCallScreen(callee, "CELL_211");

                        if (dialMs <= 0)
                            PickUp();
                    }
                    break;

                case CallPhase.Dialing:
                    if (phoneState != GtaMemory.PhoneStateInCall)
                    {
                        FinishHijackedCall(phoneState);
                        break;
                    }

                    MaintainRingSound();

                    if (Game.GameTime >= _connectAtGameTime)
                        PickUp();
                    break;

                case CallPhase.Connected:
                    if (phoneState != GtaMemory.PhoneStateInCall)
                        FinishHijackedCall(phoneState);
                    break;

                case CallPhase.Busy:
                    // Hanging up after the tone is the same exit as the player
                    // cancelling it: both leave through FinishHijackedCall.
                    if (phoneState != GtaMemory.PhoneStateInCall || Game.GameTime >= _busyEndsAtGameTime)
                        FinishHijackedCall(phoneState);
                    break;
            }
        }

        private static void FinishHijackedCall(int currentPhoneState)
        {
            if (currentPhoneState > GtaMemory.PhoneStateHomeScreen)
                GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Write<int>(GtaMemory.PhoneStateHomeScreen);

            ResetCallState();
        }

        private static void MonitorContactList(int phoneState)
        {
            bool inList = phoneState == GtaMemory.PhoneStateContactList && IsContactsAppRunning();
            bool wasInList = _prevPhoneState == GtaMemory.PhoneStateContactList;
            _prevPhoneState = phoneState;

            if (!inList)
            {
                _repaintDueAtGameTime = 0;
                _lastRowMapHash = 0;
                return;
            }

            int hash = 17;
            for (int row = 0; row < GtaMemory.ContactListRowCount; row++)
            {
                int slot = GlobalVariable.Get(GtaMemory.ContactListRow(row)).Read<int>();
                if (_slotInfo.ContainsKey(slot))
                    hash = unchecked(hash * 31 + (row << 9) + slot);
            }

            if ((inList && !wasInList) || hash != _lastRowMapHash)
                _repaintDueAtGameTime = Game.GameTime + 150;

            _lastRowMapHash = hash;

            if (_repaintDueAtGameTime != 0 && Game.GameTime >= _repaintDueAtGameTime)
            {
                RepaintContactList();
                _repaintDueAtGameTime = 0;
            }
        }

        public static void RepaintContactList()
        {
            int scaleform = GlobalVariable.Get(GtaMemory.PhoneScaleformHandleGlobal).Read<int>();
            if (scaleform == 0)
                return;

            bool any = false;

            for (int row = 0; row < GtaMemory.ContactListRowCount; row++)
            {
                int slot = GlobalVariable.Get(GtaMemory.ContactListRow(row)).Read<int>();

                ContactInfo info;
                if (!_slotInfo.TryGetValue(slot, out info))
                    continue;

                Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT");
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 2);
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, row);
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
                PushScaleformLabel("CELL_2000", info.CustomText);
                PushScaleformLabel("CELL_2000", info.CustomText);
                PushScaleformLabel("CELL_2000", info.IconTxd);
                Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

                any = true;
            }

            if (!any)
                return;

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "DISPLAY_VIEW");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 2);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        }

        private static bool IsContactsAppRunning()
        {
            return Function.Call<int>((Hash)0x2C83A9DA6BFFC4F9, Game.GenerateHash("appcontacts")) > 0;
        }

        public static bool JustConnected(int slot)
        {
            if (!_slotInfo.ContainsKey(slot))
                return false;

            if (_justConnectedFlag && _justConnectedSlot == slot)
            {
                _justConnectedFlag = false;
                return true;
            }
            return false;
        }

        public static bool IsInCall(int slot)
        {
            return _phase == CallPhase.Connected && _activeSlot == slot;
        }

        public static bool IsDialing(int slot)
        {
            return _phase == CallPhase.Dialing && _activeSlot == slot;
        }

        // The slot of the call this module is currently running (ringing,
        // connected or reporting busy), or -1. For the iFruitAddon2 layer,
        // which must not hang up a call that belongs to someone else.
        internal static int ActiveCallSlot
        {
            get { return _phase == CallPhase.Idle ? -1 : _activeSlot; }
        }

        public static void EndCall()
        {
            if (_phase == CallPhase.Idle)
                return;

            Function.Call(Hash.RESTART_SCRIPTED_CONVERSATION);
            GlobalVariable.Get(GtaMemory.ConversationRepeatTimerGlobal).Write<int>(0);
            Function.Call(Hash.STOP_SCRIPTED_CONVERSATION, false);
            GlobalVariable.Get(GtaMemory.ConversationStatusGlobal).Write<int>(GtaMemory.ConversationStatusEnded);
            GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Write<int>(GtaMemory.PhoneStateHomeScreen);

            ResetCallState();
        }

        public static void SweepStalePoolSlots()
        {
            for (int slot = GtaMemory.ContactSlotPoolTop; slot >= GtaMemory.ContactSlotPoolBottom; slot--)
            {
                if (GtaMemory.IsReservedSlot(slot))
                    continue;

                if (IsOrphanedClaim(slot))
                {
                    ClearSlot(slot);
                    continue;
                }

                if (IsLiveContact(slot))
                    continue;

                if (!string.IsNullOrEmpty(ReadLabel(slot)) || ReadSortKey(slot) != 0)
                    ClearSlot(slot);
            }
        }

        private static bool IsLiveContact(int slot)
        {
            if (string.IsNullOrEmpty(ReadLabel(slot)))
                return false;

            for (int o = 0; o < GtaMemory.MaxPhoneOwners; o++)
            {
                if (ReadPresence(slot, o) == GtaMemory.PhonebookListed)
                    return true;
            }
            return false;
        }

        private static int ReadPresence(int slot, int owner)
        {
            return GlobalVariable
                .Get(GtaMemory.CharSheetField(slot, GtaMemory.CharSheetPhonebookOffset) + 1 + owner)
                .Read<int>();
        }

        /// <summary>
        /// The display name written into <paramref name="slot"/>, or an empty
        /// string when the slot holds no contact. Reads the char sheet rather
        /// than the mod's own registry, so it also answers for slots added by
        /// an earlier session.
        /// </summary>
        public static string GetContactName(int slot)
        {
            ContactInfo info;
            if (_slotInfo.TryGetValue(slot, out info))
                return info.CustomText;

            return ReadLabel(slot);
        }

        /// <summary>
        /// The icon texture name written into <paramref name="slot"/>, falling
        /// back to <see cref="ContactIcon.Default"/> when the slot carries none.
        /// </summary>
        public static string GetContactIcon(int slot)
        {
            ContactInfo info;
            if (_slotInfo.TryGetValue(slot, out info))
                return info.IconTxd;

            string icon = ReadIcon(slot);
            return string.IsNullOrEmpty(icon) ? ContactIcon.Default : icon;
        }

        private static string ReadIcon(int slot)
        {
            return ReadCharSheetString(slot, GtaMemory.CharSheetIconOffset, GtaMemory.CharSheetIconCapacity);
        }

        private static string ReadLabel(int slot)
        {
            return ReadCharSheetString(slot, GtaMemory.CharSheetLabelOffset, GtaMemory.CharSheetLabelCapacity);
        }

        // Char-sheet strings are fixed-width NUL-terminated TEXT_LABELs, so the
        // read is bounded by the field capacity and cut at the terminator.
        private static string ReadCharSheetString(int slot, int fieldOffset, int capacity)
        {
            IntPtr addr = GlobalVariable.Get(GtaMemory.CharSheetField(slot, fieldOffset)).MemoryAddress;
            if (addr == IntPtr.Zero)
                return "";

            string raw = Marshal.PtrToStringAnsi(addr, capacity);
            if (string.IsNullOrEmpty(raw))
                return "";

            int nul = raw.IndexOf('\0');
            return nul >= 0 ? raw.Substring(0, nul) : raw;
        }

        private static int ReadSortKey(int slot)
        {
            return GlobalVariable.Get(GtaMemory.CharSheetField(slot, GtaMemory.CharSheetSortKeyOffset)).Read<int>();
        }

        private static void WriteSortKey(int slot, int sortKey)
        {
            GlobalVariable.Get(GtaMemory.CharSheetField(slot, GtaMemory.CharSheetSortKeyOffset)).Write<int>(sortKey);
        }

        private static void ClearSlot(int slot)
        {
            WriteIdentity(slot, "", "");
            WriteSortKey(slot, 0);
            WriteClaimMarker(slot, 0);

            for (int o = 0; o < GtaMemory.MaxPhoneOwners; o++)
                SetPresenceForOwner(slot, o, false);
        }

        private static void WriteClaimMarker(int slot, int value)
        {
            GlobalVariable.Get(GtaMemory.CharSheetField(slot, GtaMemory.CharSheetClaimMarkerOffset)).Write<int>(value);
        }

        private static bool HasClaimMarker(int slot)
        {
            return GlobalVariable.Get(GtaMemory.CharSheetField(slot, GtaMemory.CharSheetClaimMarkerOffset)).Read<int>()
                   == GtaMemory.ClaimMarkerValue;
        }

        private static bool IsOrphanedClaim(int slot)
        {
            return HasClaimMarker(slot) && !_slotInfo.ContainsKey(slot);
        }

        private static void PickUp()
        {
            if (_busySlots.Contains(_activeSlot))
                ReportBusy();
            else
                Connect();
        }

        private static void ReportBusy()
        {
            StopRingSound();
            DrawCallScreen(_activeSlot, "CELL_220");

            _busySoundId = Function.Call<int>(Hash.GET_SOUND_ID);
            Function.Call(Hash.PLAY_SOUND_FRONTEND, _busySoundId, "Remote_Engaged", "Phone_SoundSet_Default", true);

            _busyEndsAtGameTime = Game.GameTime + BusyToneMs;
            _phase = CallPhase.Busy;
        }

        private static void Connect()
        {
            StopRingSound();
            DrawCallScreen(_activeSlot, "CELL_219");

            _phase = CallPhase.Connected;
            _justConnectedFlag = true;
            _justConnectedSlot = _activeSlot;
        }

        private static void DrawCallScreen(int slot, string statusGxtLabel)
        {
            int scaleform = GlobalVariable.Get(GtaMemory.PhoneScaleformHandleGlobal).Read<int>();
            if (scaleform == 0)
                return;

            ContactInfo info;
            if (!_slotInfo.TryGetValue(slot, out info))
                return;

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT_EMPTY");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 3);

            PushScaleformLabel("CELL_2000", info.CustomText);
            PushScaleformLabel("CELL_2000", info.IconTxd);
            PushScaleformLabel(statusGxtLabel);

            PushScaleformLabel("CELL_2000", info.CustomText);

            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "DISPLAY_VIEW");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        }

        private static void PushScaleformLabel(string gxtLabel, string customText = null)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, gxtLabel);

            if (!string.IsNullOrEmpty(customText))
            {
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, customText);
            }

            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
        }

        private static void PushScaleformLabel(string gxtLabel)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, gxtLabel);
            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
        }

        private static void StartRingSound()
        {
            StopRingSound();
            _ringSoundId = Function.Call<int>(Hash.GET_SOUND_ID);
            Function.Call(Hash.PLAY_SOUND_FRONTEND, _ringSoundId, "Dial_and_Remote_Ring", GetPhoneSoundSet(), true);
        }

        private static void MaintainRingSound()
        {
            if (_ringSoundId == -1)
                return;

            if (Function.Call<bool>(Hash.HAS_SOUND_FINISHED, _ringSoundId))
                Function.Call(Hash.PLAY_SOUND_FRONTEND, _ringSoundId, "Remote_Ring", GetPhoneSoundSet(), true);
        }

        private static void StopRingSound()
        {
            if (_ringSoundId == -1)
                return;

            Function.Call(Hash.STOP_SOUND, _ringSoundId);
            Function.Call(Hash.RELEASE_SOUND_ID, _ringSoundId);
            _ringSoundId = -1;
        }

        private static string GetPhoneSoundSet()
        {
            uint model = (uint)Game.Player.Character.Model.Hash;

            if (model == (uint)PedHash.Michael) return "Phone_SoundSet_Michael";
            if (model == (uint)PedHash.Franklin) return "Phone_SoundSet_Franklin";
            if (model == (uint)PedHash.Trevor) return "Phone_SoundSet_Trevor";
            return "Phone_SoundSet_Default";
        }

        private static void ResetCallState()
        {
            StopRingSound();

            if (_busySoundId != -1)
            {
                Function.Call(Hash.STOP_SOUND, _busySoundId);
                Function.Call(Hash.RELEASE_SOUND_ID, _busySoundId);
                _busySoundId = -1;
            }

            _phase = CallPhase.Idle;
            _activeSlot = -1;
            _justConnectedFlag = false;
            _justConnectedSlot = -1;
        }

        private static int Owner
        {
            get { return GlobalVariable.Get(GtaMemory.PhoneOwnerIndex).Read<int>(); }
        }

        private static void SetPresenceForOwner(int slot, int owner, bool listed)
        {
            if (owner < 0 || owner >= GtaMemory.MaxPhoneOwners) return;

            GlobalVariable.Get(GtaMemory.CharSheetField(slot, GtaMemory.CharSheetPhonebookOffset) + 1 + owner)
                .Write<int>(listed ? GtaMemory.PhonebookListed : GtaMemory.PhonebookUnlisted);

            GlobalVariable.Get(GtaMemory.CharSheetField(slot, GtaMemory.CharSheetCallerStatusOffset) + 1 + owner)
                .Write<int>(listed ? GtaMemory.CallerKnown : 0);
        }

        private static void WriteIdentity(int slot, string nameText, string iconLabel)
        {
            GlobalVariable.Get(GtaMemory.CharSheetField(slot, GtaMemory.CharSheetLabelOffset))
                .WriteString(nameText, GtaMemory.CharSheetLabelCapacity);

            GlobalVariable.Get(GtaMemory.CharSheetField(slot, GtaMemory.CharSheetIconOffset))
                .WriteString(iconLabel, GtaMemory.CharSheetIconCapacity);
        }
    }
}
