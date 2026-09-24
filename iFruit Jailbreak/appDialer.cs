using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using GTA;
using GTA.Native;

namespace iFruitJailbreak
{
    /// <summary>
    /// Reacts to numbers the player types on the phone keypad, by analogy with
    /// <see cref="appContacts"/>.
    ///
    /// Unlike a contact, a keypad number is not a writable table entry - the
    /// game resolves the typed digits against hard-coded logic in appcontacts.c
    /// (the named table Global_8821, plus the 1-999 / 555-01 patterns). So this
    /// module does not register anything with the game. Instead it watches the
    /// same signals the game leaves behind: when "Call" is pressed the game
    /// stores the typed digits in the per-owner array
    /// <c>Global_10293[owner]</c> (see <see cref="GtaMemory.DialedNumberArray"/>)
    /// and sets the "contact involved in call" global to
    /// <see cref="GtaMemory.KeypadDialSlot"/> (144). When those match a number
    /// registered here, appDialer hijacks the call exactly like appContacts:
    /// it forces the phone into the connected state, plays the ring, paints a
    /// custom call screen and exposes the call state to the caller.
    ///
    /// Requires <see cref="GtaMemory.DialerSupported"/> (the running version
    /// must define DialedNumberArray). Drive it with a per-frame
    /// <see cref="Update"/> call, like appContacts.
    /// </summary>
    public static class appDialer
    {
        private enum CallPhase { Idle, Dialing, Connected }

        private class NumberInfo
        {
            public string Digits;       // normalized: digits only
            public string DisplayName;  // shown on the call screen
            public string IconTxd;      // character texture label
        }

        private static readonly Dictionary<int, NumberInfo> _numbers = new Dictionary<int, NumberInfo>();
        private static int _nextId = 1;

        private static CallPhase _phase = CallPhase.Idle;
        private static int _activeId = -1;
        private static int _connectAtGameTime;

        private static bool _justDialedFlag;
        private static int _justDialedId = -1;
        private static bool _justConnectedFlag;
        private static int _justConnectedId = -1;

        private static int _ringSoundId = -1;

        /// <summary>How long the call rings before it connects (ms).</summary>
        public static int DialingTimeMs = 4000;

        /// <summary>
        /// Registers a keypad number. <paramref name="digits"/> may contain any
        /// separators (e.g. "1-999-932-7667") - only the digits are matched, so
        /// it matches whatever the player types on the keypad. Returns an id used
        /// with the query methods below. Throws if the running version has no
        /// DialedNumberArray index (see <see cref="GtaMemory.DialerSupported"/>).
        /// </summary>
        public static int RegisterNumber(string digits, string displayName, string icon = ContactIcon.Default)
        {
            if (!GtaMemory.DialerSupported)
                throw new InvalidOperationException(
                    "iFruitJailbreak: appDialer is not supported on this GTA version - " +
                    "its section in ifruit_globals has no DialedNumberArray index.");

            string normalized = NormalizeDigits(digits);
            if (string.IsNullOrEmpty(normalized))
                throw new ArgumentException("digits must contain at least one digit.", nameof(digits));

            if (string.IsNullOrEmpty(displayName))
                throw new ArgumentException("displayName cannot be empty.", nameof(displayName));

            if (icon.Length > GtaMemory.MaxContactIconLength)
                throw new ArgumentException("icon is longer than " + GtaMemory.MaxContactIconLength +
                    " chars and cannot fit the icon field.", nameof(icon));

            int id = _nextId++;
            _numbers[id] = new NumberInfo { Digits = normalized, DisplayName = displayName, IconTxd = icon };

            // DIA_/HC_N_/WEB_ dictionaries are not resident like CHAR_ ones;
            // without a stream-in request the call screen draws a blank picture.
            IconTextures.Request(icon);

            return id;
        }

        /// <summary>Removes a number previously registered with <see cref="RegisterNumber"/>.</summary>
        public static void UnregisterNumber(int id)
        {
            NumberInfo info;
            if (!_numbers.TryGetValue(id, out info))
                return;

            _numbers.Remove(id);
            IconTextures.Release(info.IconTxd);

            if (_activeId == id)
                ResetCallState();
        }

        /// <summary><b>Call every frame.</b> Detects dialed numbers and runs the call state machine.</summary>
        public static void Update()
        {
            AddonCompatCheck.Poll();

            if (!GtaMemory.DialerSupported || _numbers.Count == 0)
                return;

            int phoneState = GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Read<int>();
            int callee = GlobalVariable.Get(GtaMemory.ContactInvolvedInCallGlobal).Read<int>();

            switch (_phase)
            {
                case CallPhase.Idle:
                    if (phoneState == GtaMemory.PhoneStateDialing && callee == GtaMemory.KeypadDialSlot)
                    {
                        int id = FindMatch(ReadDialedNumber());
                        if (id == -1)
                            break;

                        GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Write<int>(GtaMemory.PhoneStateInCall);

                        _activeId = id;
                        _phase = CallPhase.Dialing;
                        _connectAtGameTime = Game.GameTime + Math.Max(DialingTimeMs, 500);

                        _justDialedFlag = true;
                        _justDialedId = id;

                        StartRingSound();
                        DrawCallScreen(id, "CELL_211");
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
                        Connect();
                    break;

                case CallPhase.Connected:
                    if (phoneState != GtaMemory.PhoneStateInCall)
                        FinishHijackedCall(phoneState);
                    break;
            }
        }

        /// <summary><c>true</c> for one frame, when the player dials <paramref name="id"/>.</summary>
        public static bool JustDialed(int id)
        {
            if (_justDialedFlag && _justDialedId == id)
            {
                _justDialedFlag = false;
                return true;
            }
            return false;
        }

        /// <summary><c>true</c> for one frame, when a call to <paramref name="id"/> connects.</summary>
        public static bool JustConnected(int id)
        {
            if (_justConnectedFlag && _justConnectedId == id)
            {
                _justConnectedFlag = false;
                return true;
            }
            return false;
        }

        /// <summary><c>true</c> while the call to <paramref name="id"/> is connected.</summary>
        public static bool IsInCall(int id)
        {
            return _phase == CallPhase.Connected && _activeId == id;
        }

        /// <summary><c>true</c> while the call to <paramref name="id"/> is still ringing.</summary>
        public static bool IsDialing(int id)
        {
            return _phase == CallPhase.Dialing && _activeId == id;
        }

        /// <summary>Ends the active hijacked call and returns the phone to the home screen.</summary>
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

        // ------------------------------------------------------------------
        // Internals
        // ------------------------------------------------------------------

        private static void FinishHijackedCall(int currentPhoneState)
        {
            if (currentPhoneState > GtaMemory.PhoneStateHomeScreen)
                GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Write<int>(GtaMemory.PhoneStateHomeScreen);

            ResetCallState();
        }

        private static void Connect()
        {
            StopRingSound();
            DrawCallScreen(_activeId, "CELL_219");

            _phase = CallPhase.Connected;
            _justConnectedFlag = true;
            _justConnectedId = _activeId;
        }

        private static int FindMatch(string dialedDigits)
        {
            if (string.IsNullOrEmpty(dialedDigits))
                return -1;

            foreach (KeyValuePair<int, NumberInfo> kv in _numbers)
            {
                if (kv.Value.Digits == dialedDigits)
                    return kv.Key;
            }
            return -1;
        }

        // Reads the digits stored for the current phone owner in
        // Global_10293[owner]. The field is a 16-byte NUL-terminated label.
        private static string ReadDialedNumber()
        {
            int owner = Owner;
            if (owner < 0 || owner >= GtaMemory.MaxPhoneOwners)
                return "";

            IntPtr addr = GlobalVariable.Get(GtaMemory.DialedNumberField(owner)).MemoryAddress;
            if (addr == IntPtr.Zero)
                return "";

            string raw = Marshal.PtrToStringAnsi(addr, GtaMemory.DialedNumberCapacity);
            if (string.IsNullOrEmpty(raw))
                return "";

            int nul = raw.IndexOf('\0');
            if (nul >= 0)
                raw = raw.Substring(0, nul);

            return NormalizeDigits(raw);
        }

        private static string NormalizeDigits(string s)
        {
            if (string.IsNullOrEmpty(s))
                return "";

            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (c >= '0' && c <= '9')
                    sb.Append(c);
            }
            return sb.ToString();
        }

        private static int Owner
        {
            get { return GlobalVariable.Get(GtaMemory.PhoneOwnerIndex).Read<int>(); }
        }

        // ------------------------------------------------------------------
        // Call screen + ring (mirrors appContacts; kept self-contained so the
        // dialer never depends on appContacts' private state)
        // ------------------------------------------------------------------

        private static void DrawCallScreen(int id, string statusGxtLabel)
        {
            int scaleform = GlobalVariable.Get(GtaMemory.PhoneScaleformHandleGlobal).Read<int>();
            if (scaleform == 0)
                return;

            NumberInfo info;
            if (!_numbers.TryGetValue(id, out info))
                return;

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT_EMPTY");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 3);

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
            _phase = CallPhase.Idle;
            _activeId = -1;
            _justConnectedFlag = false;
            _justConnectedId = -1;
        }
    }
}
