using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace iFruitJailbreak
{
    /// <summary>
    /// Starts calls that come <i>in</i> to the player, the mirror image of
    /// <see cref="appContacts"/> and <see cref="appDialer"/>.
    ///
    /// Those two are reactive: the player dials, and the mod hijacks the call
    /// the game was about to place. An incoming call has no player action to
    /// react to, so this module starts the call itself - but it starts it the
    /// way the game does, rather than forcing the phone into the in-call
    /// state, because a phone that is put away draws nothing no matter what
    /// state is written into it.
    ///
    /// So it points the "contact involved in call" global at the caller,
    /// raises the game's own "a call is coming in" flag
    /// (<see cref="GtaMemory.IncomingCallFlagGlobal"/>) together with the
    /// "open into a call" hints, and then asks the phone to <i>rise</i>
    /// (<see cref="GtaMemory.PhoneStateOpening"/>). The game takes it from
    /// there: cellphone_controller plays the raise animation and lands the
    /// phone in the in-call state showing the INCOMING CALL screen with
    /// ANSWER / DECLINE on the soft keys, and cellphone_flashhand plays the
    /// player's own ringtone and reads the answer / decline press, writing the
    /// result back into the flag. This module only repaints the caller's name
    /// and picture and watches the flag for the player's answer - exactly as
    /// happens for a scripted story call.
    ///
    /// The caller is identified by a character-sheet slot, so a caller must be
    /// registered with <see cref="RegisterCaller"/> (which takes a slot from
    /// the same pool <see cref="appContacts"/> uses) or be an existing contact
    /// slot returned by <see cref="appContacts.AddContact"/>.
    ///
    /// Drive it with a per-frame <see cref="Update"/> call, like the other
    /// modules.
    /// </summary>
    public static class appIncomingCall
    {
        private enum CallPhase { Idle, Ringing, Connected }

        private class CallerInfo
        {
            public string DisplayName;
            public string IconTxd;
            public bool OwnsSlot;   // registered here, so RemoveCaller may free it
        }

        private static readonly Dictionary<int, CallerInfo> _callers = new Dictionary<int, CallerInfo>();

        private static CallPhase _phase = CallPhase.Idle;
        private static int _activeSlot = -1;
        private static int _ringUntilGameTime;

        private static bool _justAnsweredFlag;
        private static int _justAnsweredSlot = -1;
        private static bool _justDeclinedFlag;
        private static int _justDeclinedSlot = -1;
        private static bool _justMissedFlag;
        private static int _justMissedSlot = -1;

        /// <summary>
        /// How long the phone rings before the call counts as missed (ms).
        /// </summary>
        public static int RingTimeMs = 15000;

        /// <summary>
        /// Whether an unanswered call hangs up on its own after
        /// <see cref="RingTimeMs"/>. Set <c>false</c> to ring until the player
        /// answers or declines, or the script calls <see cref="EndCall"/>.
        /// </summary>
        public static bool MissedCallTimeout = true;

        /// <summary>
        /// Registers a caller that is not in the phonebook, by taking a
        /// character-sheet slot the same way <see cref="appContacts"/> does but
        /// leaving it unlisted, so the caller can ring without showing up in
        /// the contact list. Returns the slot, which identifies the caller in
        /// every other member here.
        ///
        /// To have an existing contact call the player, skip this and pass the
        /// slot from <see cref="appContacts.AddContact"/> straight to
        /// <see cref="StartCall"/>.
        /// </summary>
        public static int RegisterCaller(string displayName, string icon = ContactIcon.Default)
        {
            if (string.IsNullOrEmpty(displayName))
                throw new ArgumentException("displayName cannot be empty.", nameof(displayName));

            if (icon.Length > GtaMemory.MaxContactIconLength)
                throw new ArgumentException("icon is longer than " + GtaMemory.MaxContactIconLength +
                    " chars and cannot fit into the char sheet picture field.", nameof(icon));

            // An unlisted contact: it occupies a slot and carries a name and a
            // picture, but no owner has it in their phonebook, so it is only
            // ever seen on the call screen.
            int slot = appContacts.AddContact(displayName, icon, allOwners: true, listed: false);

            _callers[slot] = new CallerInfo { DisplayName = displayName, IconTxd = icon, OwnsSlot = true };
            return slot;
        }

        /// <summary>
        /// Releases a caller registered with <see cref="RegisterCaller"/>,
        /// freeing its slot. A slot that came from
        /// <see cref="appContacts.AddContact"/> is left alone - remove it with
        /// <see cref="appContacts.RemoveContact"/> instead.
        /// </summary>
        public static void RemoveCaller(int slot)
        {
            CallerInfo info;
            if (!_callers.TryGetValue(slot, out info))
                return;

            if (_activeSlot == slot)
                EndCall();

            _callers.Remove(slot);

            if (info.OwnsSlot)
                appContacts.RemoveContact(slot);
        }

        /// <summary>
        /// Makes the phone ring for <paramref name="slot"/> - either a caller
        /// from <see cref="RegisterCaller"/> or a contact from
        /// <see cref="appContacts.AddContact"/>. Returns <c>false</c> when the
        /// call cannot start right now: another call (the mod's or the game's)
        /// is already up, the player cannot take a call, or the slot is
        /// unknown. Ask first with <see cref="CanStartCall"/> if you would
        /// rather retry later than lose the call.
        /// </summary>
        public static bool StartCall(int slot)
        {
            if (_phase != CallPhase.Idle)
                return false;

            // A slot registered here is described by our own entry; anything
            // else has to be a live appContacts slot, and is re-read on every
            // call rather than cached, so a slot that has since been freed and
            // handed to a different contact never rings under the old name.
            if (!_callers.ContainsKey(slot) && !TryAdoptContactSlot(slot))
                return false;

            if (!CanStartCall())
            {
                DiscardAdoptedSlot(slot);
                return false;
            }

            // A virtual contact has no char sheet of its own; the game's call
            // globals get the proxy slot appContacts dresses up as it.
            int callSlot = appContacts.CallSlotFor(slot);
            if (callSlot < 0)
            {
                DiscardAdoptedSlot(slot);
                return false;
            }

            GlobalVariable.Get(GtaMemory.ContactInvolvedInCallGlobal).Write<int>(callSlot);
            GlobalVariable.Get(GtaMemory.IncomingCallFlagGlobal).Write<int>(GtaMemory.IncomingCallRinging);

            // The hints have to be up BEFORE the phone rises: the raise
            // animation reads them once, at its end, to decide whether to
            // finish on the call screen or put the phone straight back away.
            GlobalVariable.Get(GtaMemory.PhoneOpenIntoCallGlobal).Write<int>(1);
            GlobalVariable.Get(GtaMemory.PhoneOpenIntoCallAltGlobal).Write<int>(1);

            // Ask for the raise rather than writing the in-call state
            // directly. A phone that is put away is not drawn at all, whatever
            // state it is in, and the raise is the only way out of that.
            GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Write<int>(GtaMemory.PhoneStateOpening);

            _activeSlot = slot;
            _phase = CallPhase.Ringing;
            _ringUntilGameTime = Game.GameTime + Math.Max(RingTimeMs, 1000);

            return true;
        }

        /// <summary>
        /// Whether <see cref="StartCall"/> would be able to ring right now:
        /// no call in progress on either side, and the player is in a state
        /// where the phone can be used.
        /// </summary>
        public static bool CanStartCall()
        {
            if (_phase != CallPhase.Idle)
                return false;

            // The game's own call, placed by a mission or another mod.
            if (Function.Call<bool>(Hash.IS_MOBILE_PHONE_CALL_ONGOING))
                return false;

            if (GlobalVariable.Get(GtaMemory.IncomingCallFlagGlobal).Read<int>() != GtaMemory.IncomingCallNone)
                return false;

            // The raise has to start from an idle phone. Anything at or above
            // the raise state means the player already has it out - reading
            // messages, dialling, mid-call - and pushing it back to state 4
            // there would yank them out of whatever they were doing.
            int phoneState = GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Read<int>();
            if (phoneState >= GtaMemory.PhoneStateOpening)
                return false;

            Ped player = Game.Player.Character;
            if (player == null || !player.Exists() || player.IsDead)
                return false;

            if (Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING))
                return false;

            return true;
        }

        /// <summary><b>Call every frame.</b> Runs the incoming-call state machine.</summary>
        public static void Update()
        {
            AddonCompatCheck.Poll();

            if (_phase == CallPhase.Idle)
                return;

            int phoneState = GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Read<int>();

            switch (_phase)
            {
                case CallPhase.Ringing:
                    // flashhand answers and declines for us, writing the result
                    // into the same flag we raised. Read that first: it is the
                    // player's decision, and it arrives before the phone state
                    // has moved anywhere.
                    int ringFlag = GlobalVariable.Get(GtaMemory.IncomingCallFlagGlobal).Read<int>();

                    if (ringFlag == GtaMemory.IncomingCallAnswered)
                    {
                        Answer();
                        break;
                    }

                    if (ringFlag == GtaMemory.IncomingCallDeclined || ringFlag == GtaMemory.IncomingCallNone)
                    {
                        Decline();
                        break;
                    }

                    // The phone is still on its way up (state 4) for the first
                    // few frames, and only then reaches the in-call state.
                    // Anything else means something took the phone away.
                    if (phoneState != GtaMemory.PhoneStateInCall &&
                        phoneState != GtaMemory.PhoneStateOpening)
                    {
                        Decline();
                        break;
                    }

                    // Whoever paints last wins, and the game repaints the call
                    // screen every frame from its own char-sheet fields.
                    if (phoneState == GtaMemory.PhoneStateInCall)
                        DrawCallScreen(_activeSlot, "CELL_217");

                    if (MissedCallTimeout && Game.GameTime >= _ringUntilGameTime)
                        Miss();
                    break;

                case CallPhase.Connected:
                    if (phoneState != GtaMemory.PhoneStateInCall)
                    {
                        FinishCall();
                        break;
                    }

                    DrawCallScreen(_activeSlot, "CELL_219");
                    break;
            }
        }

        /// <summary><c>true</c> while the phone is ringing for <paramref name="slot"/>.</summary>
        public static bool IsRinging(int slot)
        {
            return _phase == CallPhase.Ringing && _activeSlot == slot;
        }

        /// <summary><c>true</c> while the answered call to <paramref name="slot"/> is up.</summary>
        public static bool IsInCall(int slot)
        {
            return _phase == CallPhase.Connected && _activeSlot == slot;
        }

        /// <summary><c>true</c> for one frame, when the player answers <paramref name="slot"/>.</summary>
        public static bool JustAnswered(int slot)
        {
            if (_justAnsweredFlag && _justAnsweredSlot == slot)
            {
                _justAnsweredFlag = false;
                return true;
            }
            return false;
        }

        /// <summary><c>true</c> for one frame, when the player declines <paramref name="slot"/>.</summary>
        public static bool JustDeclined(int slot)
        {
            if (_justDeclinedFlag && _justDeclinedSlot == slot)
            {
                _justDeclinedFlag = false;
                return true;
            }
            return false;
        }

        /// <summary>
        /// <c>true</c> for one frame, when a call to <paramref name="slot"/>
        /// rings out unanswered (see <see cref="RingTimeMs"/>).
        /// </summary>
        public static bool JustMissed(int slot)
        {
            if (_justMissedFlag && _justMissedSlot == slot)
            {
                _justMissedFlag = false;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Hangs up whatever this module has in progress - ringing or
        /// connected - and returns the phone to the home screen.
        /// </summary>
        public static void EndCall()
        {
            if (_phase == CallPhase.Idle)
                return;

            Function.Call(Hash.RESTART_SCRIPTED_CONVERSATION);
            GlobalVariable.Get(GtaMemory.ConversationRepeatTimerGlobal).Write<int>(0);
            Function.Call(Hash.STOP_SCRIPTED_CONVERSATION, false);
            GlobalVariable.Get(GtaMemory.ConversationStatusGlobal).Write<int>(GtaMemory.ConversationStatusEnded);

            FinishCall();
        }

        // ------------------------------------------------------------------
        // Internals
        // ------------------------------------------------------------------

        // A slot that appContacts owns can ring without being registered here.
        // Read its name and picture straight back out of the char sheet so the
        // call screen paints the same way it would for a registered caller.
        private static bool TryAdoptContactSlot(int slot)
        {
            string name = appContacts.GetContactName(slot);
            if (string.IsNullOrEmpty(name))
                return false;

            _callers[slot] = new CallerInfo
            {
                DisplayName = name,
                IconTxd = appContacts.GetContactIcon(slot),
                OwnsSlot = false
            };
            return true;
        }

        // Drops an entry that TryAdoptContactSlot put there, so the next call
        // to that slot re-reads the char sheet. Entries from RegisterCaller are
        // this module's own and are only removed by RemoveCaller.
        private static void DiscardAdoptedSlot(int slot)
        {
            CallerInfo info;
            if (_callers.TryGetValue(slot, out info) && !info.OwnsSlot)
                _callers.Remove(slot);
        }

        private static void Answer()
        {
            StopRinging();

            // Clearing the flag is what turns the game's own screen from
            // INCOMING CALL into a connected call, soft keys included.
            GlobalVariable.Get(GtaMemory.IncomingCallFlagGlobal).Write<int>(GtaMemory.IncomingCallNone);

            // The phone is up but still finishing its raise when the call is
            // answered early, and nothing else will move it on now that the
            // flag is down.
            if (GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Read<int>() != GtaMemory.PhoneStateInCall)
                GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Write<int>(GtaMemory.PhoneStateInCall);

            _phase = CallPhase.Connected;
            _justAnsweredFlag = true;
            _justAnsweredSlot = _activeSlot;

            DrawCallScreen(_activeSlot, "CELL_219");
        }

        private static void Decline()
        {
            int slot = _activeSlot;

            FinishCall();

            _justDeclinedFlag = true;
            _justDeclinedSlot = slot;
        }

        private static void Miss()
        {
            int slot = _activeSlot;

            FinishCall();

            _justMissedFlag = true;
            _justMissedSlot = slot;
        }

        // Puts the phone back the way it was found. The ring flag has to go
        // down before the state does: the game's scripts read it in state 9,
        // and a stale 1 would leave the next call the player places drawing an
        // INCOMING CALL screen.
        private static void FinishCall()
        {
            StopRinging();

            GlobalVariable.Get(GtaMemory.IncomingCallFlagGlobal).Write<int>(GtaMemory.IncomingCallNone);

            int phoneState = GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Read<int>();
            if (phoneState > GtaMemory.PhoneStateHomeScreen)
                GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Write<int>(GtaMemory.PhoneStateHomeScreen);

            int finished = _activeSlot;

            _phase = CallPhase.Idle;
            _activeSlot = -1;

            if (finished >= 0)
                DiscardAdoptedSlot(finished);
        }

        // ------------------------------------------------------------------
        // Call screen + ring (mirrors appContacts / appDialer; kept
        // self-contained so this module never depends on their private state)
        // ------------------------------------------------------------------

        private static void DrawCallScreen(int slot, string statusGxtLabel)
        {
            int scaleform = GlobalVariable.Get(GtaMemory.PhoneScaleformHandleGlobal).Read<int>();
            if (scaleform == 0)
                return;

            CallerInfo info;
            if (!_callers.TryGetValue(slot, out info))
                return;

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT_EMPTY");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);

            // Layout 2 is the one the game uses while the incoming-call flag
            // is up, 3 the one it uses for a connected call.
            bool ringing = statusGxtLabel == "CELL_217";
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, ringing ? 2 : 3);

            PushScaleformLabel("CELL_2000", info.DisplayName);
            PushScaleformLabel("CELL_2000", info.IconTxd);
            PushScaleformLabel(statusGxtLabel);

            PushScaleformLabel("CELL_2000", info.DisplayName);

            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "DISPLAY_VIEW");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        }

        private static void PushScaleformLabel(string gxtLabel, string customText = null)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, gxtLabel);

            if (!string.IsNullOrEmpty(customText))
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, customText);

            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
        }

        private static void PushScaleformLabel(string gxtLabel)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, gxtLabel);
            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
        }

        // Nothing here starts a sound. An incoming call rings on the PLAYER's
        // phone, and that ringtone is the one the player picked in the phone's
        // settings - cellphone_flashhand plays it on the player ped
        // (PLAY_PED_RINGTONE) for as long as the flag reads "ringing", and
        // stops it itself the moment the call is answered or declined. The
        // "Remote_Ring" / "Dial_and_Remote_Ring" sounds the outgoing modules
        // play are the ringback heard by the CALLER while waiting for a pickup,
        // which is why playing one here made an incoming call sound outgoing.
        //
        // This only has to cover the ways a call can end without flashhand
        // having noticed - a timed-out ring, or the script hanging up - where
        // the ringtone would otherwise play on into the silence.
        private static void StopRinging()
        {
            GlobalVariable.Get(GtaMemory.PhoneOpenIntoCallGlobal).Write<int>(0);
            GlobalVariable.Get(GtaMemory.PhoneOpenIntoCallAltGlobal).Write<int>(0);

            Ped player = Game.Player.Character;
            if (player != null && player.Exists() &&
                Function.Call<bool>(Hash.IS_PED_RINGTONE_PLAYING, player.Handle))
            {
                Function.Call(Hash.STOP_PED_RINGTONE, player.Handle);
            }
        }
    }
}
