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

        /// <summary>
        /// When the character-sheet pool runs out, <see cref="AddContact(string, string, bool, int, bool)"/>
        /// returns a <i>virtual</i> contact instead of throwing: one that owns
        /// no slot and is drawn into the contact list below the game's own
        /// rows. Set to <c>false</c> to get the old exception instead.
        /// </summary>
        public static bool UseVirtualContacts = true;

        // ------------------------------------------------------------------
        // Virtual contacts
        //
        // The pool is the ~56 char-sheet slots the game scans but never saves.
        // The contact list itself has no such limit: the movie's list grows
        // with whatever rows it is sent. So a contact past the pool is drawn
        // as an extra row after the last row the game built, and the call is
        // made through ONE shared "proxy" slot - unlisted, so the game never
        // lists or counts it - whose name and picture are rewritten to the
        // contact being called.
        //
        // The rows cannot be selected the game's way. appcontacts sends any
        // row at or past its own row count down the online-players branch
        // (func_176: "iLocal_76 >= iLocal_70" whenever the player is signed
        // in), so the select press on a virtual row is taken by this module:
        // it starts the call itself, before appcontacts sees the press when
        // this script runs first in the frame, or right after it (switching
        // its players screen into our call) when it runs second. The game's
        // own rows are never drawn, remapped or answered here.
        // ------------------------------------------------------------------

        private class VirtualContact
        {
            public ContactInfo Info;
            public int SortKey;
            public int Order;
            public int OnlyOwner; // -1: every phone owner
        }

        // Far above any char-sheet index, so an id can never be mistaken for
        // a slot by code that reads the char sheet.
        private const int VirtualIdBase = 0x10000;
        private static int _nextVirtualId = VirtualIdBase;
        private static int _nextVirtualOrder;
        private static readonly Dictionary<int, VirtualContact> _virtual = new Dictionary<int, VirtualContact>();

        private static int _proxySlot = -1;
        private static int _proxyShows = -1;

        // What the movie holds right now: _drawnVirtual[i] was drawn at row
        // _drawnFirstRow + i. _drawnRows also counts rows blanked after their
        // contact was removed, which stay in the movie until the next rebuild.
        private static readonly List<int> _drawnVirtual = new List<int>();
        private static int _drawnFirstRow = -1;
        private static int _drawnRows;
        private static bool _virtualListChanged;

        // The highlighted row, as last reported by GET_CURRENT_SELECTION.
        // Fresh only when the query was issued after the last input or view
        // change that could have moved the highlight - a stale value is never
        // acted on, so a press on one of the game's rows is never taken.
        private static int _selection = -1;
        private static bool _selectionFresh;
        private static int _selQuery;
        private static int _selQueryFrame = -1;
        private static int _selInvalidFrame = -1;

        private static int _listPrevPhoneState = -1;
        private static int _listEnteredAt;
        private const int FirstDrawDelayMs = 250;

        // The movie keeps five rows on screen; a list built with fewer is
        // laid out for that many and has to be re-shown to take new rows.
        private const int ContactListVisibleRows = 5;

        private static bool _raisedPhoneToEar;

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

            int slot;
            if (listed && UseVirtualContacts)
            {
                slot = TryFindFreeSlot(-1);

                // The last free slot is worth more as the proxy than as one
                // more contact: without a proxy no virtual contact can be
                // called, and nothing frees a slot for it later.
                if (slot >= 0 && _proxySlot < 0 && TryFindFreeSlot(slot) < 0)
                {
                    ClaimProxySlot(slot);
                    slot = -1;
                }

                if (slot < 0)
                {
                    if (_proxySlot >= 0 || TryClaimProxySlot())
                        return AddVirtualContact(customText, iconLabel, allOwners, sortKey);

                    slot = FindFreeSlot();
                }
            }
            else
            {
                slot = FindFreeSlot();
            }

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
            int slot = TryFindFreeSlot(-1);
            if (slot >= 0)
                return slot;

            throw new InvalidOperationException(
                "iFruitJailbreak: All slots in the pool (" + GtaMemory.ContactSlotPoolBottom + ".." +
                GtaMemory.ContactSlotPoolTop + ") are occupied by ACTIVE contacts. Free up " +
                "unnecessary ones using RemoveContact");
        }

        // A free pool slot other than `skip`, or -1.
        private static int TryFindFreeSlot(int skip)
        {
            for (int slot = GtaMemory.ContactSlotPoolTop; slot >= GtaMemory.ContactSlotPoolBottom; slot--)
            {
                if (slot == skip || GtaMemory.IsReservedSlot(slot))
                    continue;

                if (IsOwnedSlot(slot))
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

            return -1;
        }

        private static bool IsOwnedSlot(int slot)
        {
            return _slotInfo.ContainsKey(slot) || slot == _proxySlot;
        }

        public static void RemoveContact(int slot)
        {
            if (IsVirtualContact(slot))
            {
                RemoveVirtualContact(slot);
                return;
            }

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
            if (!Exists(slot))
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
            if (!Exists(slot))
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

            // A call started from a virtual row has already moved the phone
            // on; the phase handlers below would read this frame's stale state.
            if (MonitorVirtualRows(phoneState, callee))
                return;

            switch (_phase)
            {
                case CallPhase.Idle:
                    if (phoneState == GtaMemory.PhoneStateDialing && _slotInfo.ContainsKey(callee))
                    {
                        BeginOutgoingCall(callee);
                    }
                    else if (phoneState == GtaMemory.PhoneStateDialing && callee == _proxySlot && _proxySlot >= 0)
                    {
                        // The game placed the call itself: a virtual row was
                        // picked before its highlight could be confirmed, and
                        // with nobody signed in appcontacts routes such a row
                        // through the row map, where every virtual row names
                        // the proxy. Which contact it was is the movie's last
                        // reported selection; without one there is nobody to
                        // put on the line.
                        int id = VirtualAtRow(_selection);
                        if (id >= 0)
                        {
                            PrepareProxy(id);
                            BeginOutgoingCall(id);
                        }
                        else
                        {
                            FinishHijackedCall(phoneState);
                        }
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

        // Takes over a call to `contact` (a slot or a virtual id) and puts
        // the ringing call screen up. The phone must already be showing a
        // call or the contact list; this is the in-call state either way.
        private static void BeginOutgoingCall(int contact)
        {
            GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Write<int>(GtaMemory.PhoneStateInCall);

            int dialMs;
            if (!_dialTimeoutMs.TryGetValue(contact, out dialMs))
                dialMs = Math.Max(DialingTimeMs, 500);

            _activeSlot = contact;
            _phase = CallPhase.Dialing;
            _connectAtGameTime = Game.GameTime + dialMs;

            if (dialMs > 0)
                StartRingSound();

            DrawCallScreen(contact, "CELL_211");

            if (dialMs <= 0)
                PickUp();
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

            ShowContactListView(scaleform);
        }

        // Re-shows the list, which rebuilds it from the data the movie holds
        // and puts the highlight back on the first row.
        private static void ShowContactListView(int scaleform)
        {
            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "DISPLAY_VIEW");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 2);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            InvalidateSelection();
        }

        private static bool IsContactsAppRunning()
        {
            return Function.Call<int>((Hash)0x2C83A9DA6BFFC4F9, Game.GenerateHash("appcontacts")) > 0;
        }

        // ------------------------------------------------------------------
        // Virtual contacts - registry and proxy slot
        // ------------------------------------------------------------------

        /// <summary>
        /// <c>true</c> when <paramref name="contact"/> is a virtual contact:
        /// one added after the character-sheet pool ran out, which owns no
        /// slot and is drawn into the contact list by this library, below the
        /// game's own contacts. Every appContacts and appIncomingCall method
        /// accepts it exactly like a slot.
        /// </summary>
        public static bool IsVirtualContact(int contact)
        {
            return contact >= VirtualIdBase;
        }

        private static bool Exists(int contact)
        {
            return _slotInfo.ContainsKey(contact) || _virtual.ContainsKey(contact);
        }

        private static bool TryGetInfo(int contact, out ContactInfo info)
        {
            if (_slotInfo.TryGetValue(contact, out info))
                return true;

            VirtualContact v;
            if (_virtual.TryGetValue(contact, out v))
            {
                info = v.Info;
                return true;
            }

            info = null;
            return false;
        }

        private static int AddVirtualContact(string customText, string iconLabel, bool allOwners, int sortKey)
        {
            int id = _nextVirtualId++;

            _virtual[id] = new VirtualContact
            {
                Info = new ContactInfo { CustomText = customText, IconTxd = iconLabel },
                SortKey = sortKey,
                Order = _nextVirtualOrder++,
                OnlyOwner = allOwners ? -1 : Owner
            };

            IconTextures.Request(iconLabel);
            _virtualListChanged = true;
            return id;
        }

        private static void RemoveVirtualContact(int id)
        {
            VirtualContact v;
            if (!_virtual.TryGetValue(id, out v))
                return;

            _virtual.Remove(id);
            _dialTimeoutMs.Remove(id);
            _busySlots.Remove(id);
            IconTextures.Release(v.Info.IconTxd);
            _virtualListChanged = true;

            if (_proxyShows == id)
                _proxyShows = -1;

            if (_activeSlot == id)
                ResetCallState();
        }

        private static bool TryClaimProxySlot()
        {
            int slot = TryFindFreeSlot(-1);
            if (slot < 0)
                return false;

            ClaimProxySlot(slot);
            return true;
        }

        // The proxy is a claimed slot that is never listed, so the list
        // builder neither shows it nor counts it as a row. Once claimed it is
        // kept for the session: giving it back could leave virtual contacts
        // with no slot to call through.
        private static void ClaimProxySlot(int slot)
        {
            ClearSlot(slot);

            // Owned before the claim marker goes down, for the same reason as
            // in AddContact: another fiber's sweep must never see a marker
            // with no owner.
            _proxySlot = slot;
            _proxyShows = -1;
            WriteClaimMarker(slot, GtaMemory.ClaimMarkerValue);
        }

        // Dresses the proxy as `id`, for whatever the game draws from the
        // char sheet on its own while the call is being set up.
        private static void PrepareProxy(int id)
        {
            if (_proxySlot < 0 || _proxyShows == id)
                return;

            VirtualContact v;
            if (!_virtual.TryGetValue(id, out v))
                return;

            WriteIdentity(_proxySlot, v.Info.CustomText, v.Info.IconTxd);
            _proxyShows = id;
        }

        // The char-sheet slot that stands for `contact` in the game's call
        // globals: the slot itself, or the proxy dressed as the virtual
        // contact. -1 when a virtual contact cannot be put on a call.
        internal static int CallSlotFor(int contact)
        {
            if (!IsVirtualContact(contact))
                return contact;

            if (_proxySlot < 0 || !_virtual.ContainsKey(contact))
                return -1;

            PrepareProxy(contact);
            return _proxySlot;
        }

        // ------------------------------------------------------------------
        // Virtual contacts - the rows in the contact list
        // ------------------------------------------------------------------

        private static bool VirtualRowsAllowed()
        {
            if (!UseVirtualContacts || _virtual.Count == 0 || _proxySlot < 0)
                return false;

            // Single player only: the online list is built by another
            // function, and its rows past the contacts are real players.
            if (Function.Call<bool>(Hash.NETWORK_IS_GAME_IN_PROGRESS))
                return false;

            // A mission picking a contact, the alternate list input and the
            // three-row special list all give a selection another meaning.
            int flags = GlobalVariable.Get(GtaMemory.CellphoneFlagsGlobal).Read<int>();
            if ((flags & (1 << GtaMemory.ContactPickModeBit)) != 0 ||
                (flags & (1 << GtaMemory.ContactListAltInputBit)) != 0)
                return false;

            int flags2 = GlobalVariable.Get(GtaMemory.CellphoneFlags2Global).Read<int>();
            if ((flags2 & (1 << GtaMemory.ContactListSpecialModeBit)) != 0)
                return false;

            return GlobalVariable.Get(GtaMemory.IncomingCallFlagGlobal).Read<int>() == GtaMemory.IncomingCallNone;
        }

        // Runs the virtual rows for this frame. Returns true when it started
        // a call, which has moved the phone to another state.
        private static bool MonitorVirtualRows(int phoneState, int callee)
        {
            int previousState = _listPrevPhoneState;
            _listPrevPhoneState = phoneState;

            // Only the list itself, and the frame right after leaving it (when
            // appcontacts may have acted on a press first), are of interest.
            if (phoneState != GtaMemory.PhoneStateContactList && previousState != GtaMemory.PhoneStateContactList)
                return false;

            if (_phase != CallPhase.Idle || !VirtualRowsAllowed())
            {
                InvalidateSelection();
                return false;
            }

            if (phoneState == GtaMemory.PhoneStateContactList && previousState != GtaMemory.PhoneStateContactList)
            {
                // Every way into the list re-shows it from the first row.
                _listEnteredAt = Game.GameTime;
                InvalidateSelection();
                return false;
            }

            if (phoneState == GtaMemory.PhoneStateContactList && _drawnFirstRow >= 0 && !RowMapHoldsProxy(_drawnFirstRow))
            {
                // The game rebuilt the list: the movie's rows were emptied,
                // the highlight went back to the top, and the rows have to be
                // drawn again after the game's new last row.
                _drawnFirstRow = -1;
                _drawnRows = 0;
                _drawnVirtual.Clear();
                InvalidateSelection();
            }

            // The press is aimed at the row that was highlighted before this
            // frame's input. A navigation press in the same frame is applied
            // first by the game, so the target is unknown - leave it to the game.
            int highlighted = _selectionFresh ? VirtualAtRow(_selection) : -1;
            if (NavigationJustPressed())
            {
                InvalidateSelection();
                highlighted = -1;
            }

            bool selectPressed = highlighted >= 0 && SelectJustPressed();

            if (phoneState == GtaMemory.PhoneStateContactList)
            {
                if (!IsContactsAppRunning())
                {
                    InvalidateSelection();
                    return false;
                }

                if (selectPressed && GlobalVariable.Get(GtaMemory.PhoneInputDebounceGlobal).Read<int>() == 0 &&
                    !Function.Call<bool>(Hash.IS_PLAYER_CLIMBING, Game.Player.Handle))
                {
                    // This script got to the press before appcontacts: take it.
                    if (StartVirtualCall(highlighted, true))
                        return true;

                    // Not callable now (a mission wants one particular
                    // contact). Mark the press handled the way the game does,
                    // so appcontacts does not send the row down its players branch.
                    GlobalVariable.Get(GtaMemory.PhoneInputDebounceGlobal).Write<int>(1);
                }

                KeepVirtualRowsDrawn();

                if (_drawnFirstRow >= 0)
                {
                    PollSelection();

                    int shown = _selectionFresh ? VirtualAtRow(_selection) : -1;
                    if (shown >= 0)
                        PrepareProxy(shown);
                }
                return false;
            }

            InvalidateSelection();

            if (!selectPressed || previousState != GtaMemory.PhoneStateContactList)
                return false;

            // appcontacts ran first this frame and already acted on the press.
            // Signed in, it took the virtual row for an online player and
            // opened its players screen (func_181): turn that into our call.
            if (phoneState == GtaMemory.PhoneStateAppNested && IsContactsAppRunning())
                return StartVirtualCall(highlighted, true);

            // Signed out, it looked the row up in the row map, found the
            // proxy and placed the call itself - phone at the ear included.
            if (phoneState == GtaMemory.PhoneStateDialing && callee == _proxySlot)
                return StartVirtualCall(highlighted, false);

            return false;
        }

        private static bool StartVirtualCall(int id, bool raisePhone)
        {
            if (!_virtual.ContainsKey(id) || !CallLockAllows())
                return false;

            PrepareProxy(id);
            GlobalVariable.Get(GtaMemory.ContactInvolvedInCallGlobal).Write<int>(_proxySlot);

            // What appcontacts does after acting on a select: the press is
            // spent until the button is released (flashhand clears it then).
            GlobalVariable.Get(GtaMemory.PhoneInputDebounceGlobal).Write<int>(1);

            if (raisePhone)
                RaisePhoneToEar();

            InvalidateSelection();
            BeginOutgoingCall(id);
            return true;
        }

        // While a mission insists on one contact, appcontacts refuses every
        // other call. A virtual contact is never that contact.
        private static bool CallLockAllows()
        {
            if (GtaMemory.CallLockContactGlobal < 0)
                return true;

            return GlobalVariable.Get(GtaMemory.CallLockContactGlobal).Read<int>() == GtaMemory.CallLockNone;
        }

        private static int _nextDrawAttemptAt;

        private static void KeepVirtualRowsDrawn()
        {
            if (_drawnFirstRow >= 0 && !_virtualListChanged)
                return;

            // A list that has just opened is still being built by appcontacts
            // (it empties the movie's list, waits a frame, then fills it).
            // Rows drawn before that would be wiped or land on stale rows.
            if (Game.GameTime - _listEnteredAt < FirstDrawDelayMs || Game.GameTime < _nextDrawAttemptAt)
                return;

            int scaleform = GlobalVariable.Get(GtaMemory.PhoneScaleformHandleGlobal).Read<int>();
            if (scaleform == 0)
                return;

            DrawVirtualRows(scaleform);
        }

        private static void DrawVirtualRows(int scaleform)
        {
            // Redraw in place when only our own contacts changed; after a
            // rebuild, start right after the game's last row.
            int first = _drawnFirstRow >= 0 ? _drawnFirstRow : FindFirstFreeRow();
            if (first >= GtaMemory.ContactListRowCount)
            {
                // Every row is the game's: nowhere to go, and nowhere to put
                // the marker that tells a rebuild apart.
                _nextDrawAttemptAt = Game.GameTime + 1000;
                return;
            }

            List<int> ids = VisibleVirtualContacts();

            _drawnVirtual.Clear();
            _drawnVirtual.AddRange(ids);

            for (int i = 0; i < ids.Count; i++)
                PushContactRow(scaleform, first + i, _virtual[ids[i]].Info);

            // Rows of contacts removed while the list is open cannot be taken
            // out of the movie; blank them until the next rebuild does.
            for (int i = ids.Count; i < _drawnRows; i++)
                PushBlankRow(scaleform, first + i);

            // Every virtual row names the proxy in the row map. The first one
            // doubles as the marker: the game rewrites the whole map when it
            // rebuilds the list, and never puts an unlisted slot in it. The
            // rest are there for a press appcontacts handles itself while
            // signed out - it then calls the proxy instead of an empty slot.
            int rows = Math.Max(1, Math.Max(ids.Count, _drawnRows));
            for (int i = 0; i < rows && first + i < GtaMemory.ContactListRowCount; i++)
                GlobalVariable.Get(GtaMemory.ContactListRow(first + i)).Write<int>(_proxySlot);

            bool wasDrawn = _drawnFirstRow >= 0;
            _drawnRows = Math.Max(_drawnRows, ids.Count);
            _drawnFirstRow = first;
            _virtualListChanged = false;

            // A list shown with fewer than five rows is laid out for that many
            // and ignores rows added after it; show it again to pick them up.
            // With five or more it reads new rows as the player scrolls.
            if (ids.Count > 0 && first < ContactListVisibleRows)
                ShowContactListView(scaleform);
            else if (!wasDrawn)
                InvalidateSelection();
        }

        // The first row the game did not fill: it gives every row it has no
        // contact left for the scan bound as a sentinel, and those rows are
        // always a tail, because the rows are filled in sort order.
        private static int FindFirstFreeRow()
        {
            int sentinel = GtaMemory.ContactListRowSentinel;

            for (int row = 0; row < GtaMemory.ContactListRowCount; row++)
            {
                int slot = GlobalVariable.Get(GtaMemory.ContactListRow(row)).Read<int>();
                if (slot == sentinel || slot == _proxySlot)
                    return row;
            }

            return GtaMemory.ContactListRowCount;
        }

        private static bool RowMapHoldsProxy(int row)
        {
            if (row >= GtaMemory.ContactListRowCount)
                return false;

            return GlobalVariable.Get(GtaMemory.ContactListRow(row)).Read<int>() == _proxySlot;
        }

        private static List<int> VisibleVirtualContacts()
        {
            int owner = Owner;
            var ids = new List<int>();

            foreach (KeyValuePair<int, VirtualContact> entry in _virtual)
            {
                if (entry.Value.OnlyOwner < 0 || entry.Value.OnlyOwner == owner)
                    ids.Add(entry.Key);
            }

            ids.Sort((a, b) =>
            {
                VirtualContact x = _virtual[a], y = _virtual[b];
                int bySortKey = x.SortKey.CompareTo(y.SortKey);
                return bySortKey != 0 ? bySortKey : x.Order.CompareTo(y.Order);
            });

            return ids;
        }

        private static int VirtualAtRow(int row)
        {
            if (_drawnFirstRow < 0)
                return -1;

            int i = row - _drawnFirstRow;
            if (i < 0 || i >= _drawnVirtual.Count)
                return -1;

            int id = _drawnVirtual[i];
            return _virtual.ContainsKey(id) ? id : -1;
        }

        private static void PushContactRow(int scaleform, int row, ContactInfo info)
        {
            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 2);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, row);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
            PushScaleformLabel("CELL_2000", info.CustomText);
            PushScaleformLabel("CELL_2000", info.CustomText);
            PushScaleformLabel("CELL_2000", info.IconTxd);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        }

        // A data slot with nothing after its index is an empty row: no name,
        // no picture, no missed-call mark.
        private static void PushBlankRow(int scaleform, int row)
        {
            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 2);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, row);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        }

        // ------------------------------------------------------------------
        // Virtual contacts - the highlighted row and the player's input
        // ------------------------------------------------------------------

        // Asks the movie for its highlighted row every frame. The answer
        // arrives a frame or so later, and only counts if the question went
        // out after the last thing that could have moved the highlight.
        private static void PollSelection()
        {
            int frame = Function.Call<int>(Hash.GET_FRAME_COUNT);

            if (_selQueryFrame >= 0)
            {
                if (Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, _selQuery))
                {
                    int row = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, _selQuery);
                    if (_selQueryFrame > _selInvalidFrame)
                    {
                        _selection = row;
                        _selectionFresh = true;
                    }
                    _selQueryFrame = -1;
                }
                else if (frame - _selQueryFrame > 60)
                {
                    _selQueryFrame = -1;
                }
            }

            if (_selQueryFrame >= 0)
                return;

            int scaleform = GlobalVariable.Get(GtaMemory.PhoneScaleformHandleGlobal).Read<int>();
            if (scaleform == 0)
                return;

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "GET_CURRENT_SELECTION");
            _selQuery = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
            _selQueryFrame = frame;
        }

        private static void InvalidateSelection()
        {
            _selectionFresh = false;
            _selInvalidFrame = Function.Call<int>(Hash.GET_FRAME_COUNT);
        }

        // Cellphone up / down / left / right and the two scroll inputs. The
        // phone's own ids are read from its globals as well; any one of them
        // counts, since treating an extra press as navigation only costs a
        // frame of waiting for the movie.
        private static readonly int[] ListNavigationControls = { 172, 173, 174, 175, 180, 181 };

        private static bool NavigationJustPressed()
        {
            if (PhoneControlJustPressed(GtaMemory.PhoneListUpControlGlobal) ||
                PhoneControlJustPressed(GtaMemory.PhoneListDownControlGlobal) ||
                PhoneControlJustPressed(GtaMemory.PhoneListPageUpControlGlobal) ||
                PhoneControlJustPressed(GtaMemory.PhoneListPageDownControlGlobal))
                return true;

            foreach (int control in ListNavigationControls)
            {
                if (ControlJustPressed(control))
                    return true;
            }
            return false;
        }

        // The select press exactly as appcontacts reads it (func_174): the
        // phone's select control, ignored under the pause menu, a warning
        // screen or an open on-screen keyboard.
        private static bool SelectJustPressed()
        {
            if (!PhoneControlJustPressed(GtaMemory.PhoneSelectControlGlobal))
                return false;

            if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) || Function.Call<bool>(Hash.IS_WARNING_MESSAGE_ACTIVE))
                return false;

            return Function.Call<int>(Hash.UPDATE_ONSCREEN_KEYBOARD) != 0;
        }

        private static bool PhoneControlJustPressed(int controlGlobal)
        {
            return ControlJustPressed(GlobalVariable.Get(controlGlobal).Read<int>());
        }

        private static bool ControlJustPressed(int control)
        {
            if (control < 0 || control > 400)
                return false;

            return Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 2, control) ||
                   Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, control);
        }

        // What appcontacts does when it places a call itself (func_122): the
        // phone goes to the ear, on foot and without a helmet in the way.
        private static void RaisePhoneToEar()
        {
            Ped ped = Game.Player.Character;
            if (ped == null || !ped.Exists() || ped.IsDead)
                return;

            if (ped.IsInVehicle() ||
                Function.Call<bool>(Hash.IS_PED_WEARING_HELMET, ped) ||
                Function.Call<bool>(Hash.IS_PED_IN_COVER, ped, false))
                return;

            if (GlobalVariable.Get(GtaMemory.PrologueGlobal).Read<int>() != 0)
                return;

            var flags = GlobalVariable.Get(GtaMemory.CellphoneFlagsGlobal);
            flags.Write<int>(flags.Read<int>() | (1 << GtaMemory.PhoneAtEarBit));
            Function.Call(Hash.TASK_USE_MOBILE_PHONE, ped, true, 1);
            _raisedPhoneToEar = true;
        }

        // Undoes RaisePhoneToEar the way appcontacts does (func_315), unless
        // the game has already lowered the phone itself.
        private static void LowerPhoneFromEar()
        {
            if (!_raisedPhoneToEar)
                return;
            _raisedPhoneToEar = false;

            var flags = GlobalVariable.Get(GtaMemory.CellphoneFlagsGlobal);
            int value = flags.Read<int>();
            if ((value & (1 << GtaMemory.PhoneAtEarBit)) == 0)
                return;

            flags.Write<int>(value & ~(1 << GtaMemory.PhoneAtEarBit));

            Ped ped = Game.Player.Character;
            if (ped != null && ped.Exists() && !ped.IsDead)
                Function.Call(Hash.TASK_USE_MOBILE_PHONE, ped, false, 1);
        }

        public static bool JustConnected(int slot)
        {
            if (!Exists(slot))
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

                // This session's own slots, listed or not (callers and the
                // proxy are unlisted but very much alive).
                if (IsOwnedSlot(slot))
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
            if (TryGetInfo(slot, out info))
                return info.CustomText;

            // A virtual id names no char sheet; one that is gone has no name.
            if (IsVirtualContact(slot))
                return "";

            return ReadLabel(slot);
        }

        /// <summary>
        /// The icon texture name written into <paramref name="slot"/>, falling
        /// back to <see cref="ContactIcon.Default"/> when the slot carries none.
        /// </summary>
        public static string GetContactIcon(int slot)
        {
            ContactInfo info;
            if (TryGetInfo(slot, out info))
                return info.IconTxd;

            if (IsVirtualContact(slot))
                return ContactIcon.Default;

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
            return HasClaimMarker(slot) && !IsOwnedSlot(slot);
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
            if (!TryGetInfo(slot, out info))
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

            // The in-call keys appcontacts sets when it places a call itself
            // (its func_107): only hang up. A virtual call is started from the
            // contact list without appcontacts, so its keys would stay behind.
            DrawSoftKey(scaleform, 1, false, SoftKey.Blank);
            DrawSoftKey(scaleform, 2, false, SoftKey.Blank);
            DrawSoftKey(scaleform, 3, true, SoftKey.HangUp);
        }

        private static void DrawSoftKey(int scaleform, int button, bool visible, int label)
        {
            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_SOFT_KEYS");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, button);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, visible ? 1 : 0);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, label);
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
            LowerPhoneFromEar();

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
