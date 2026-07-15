using GTA.Native;

namespace iFruitJailbreak
{
    internal static class GtaMemory
    {
        // ------------------------------------------------------------------
        // Game-version handling
        //
        // The numbered global-variable arrays that this library writes into
        // shift their indices between GTA V title updates. We keep the 1.72
        // layout intact and switch to the 1.73 layout at runtime.
        //
        // Detection uses the native const char* GET_ONLINE_VERSION()
        // (hash 0xFCA9373EF340AC0A), which returns the GTA Online content
        // version string, e.g. "1.72" or "1.73". Anything >= NewLayoutVersion
        // uses the 1.73 indices; older builds keep the 1.72 indices.
        //
        // ------------------------------------------------------------------

        private const string NewLayoutVersion = "1.73";

        internal static readonly bool IsNewLayout = DetectIsNewLayout();

        private static bool DetectIsNewLayout()
        {
            try
            {
                string online = Function.Call<string>((Hash)0xFCA9373EF340AC0A); // GET_ONLINE_VERSION
                // Unknown / unavailable -> assume the current (newest) layout.
                return VersionRank(online) >= VersionRank(NewLayoutVersion);
            }
            catch
            {
                return true;
            }
        }

        // "1.73" -> 1073, "1.100" -> 1100. Empty/unknown -> treat as newest.
        private static int VersionRank(string version)
        {
            if (string.IsNullOrEmpty(version))
                return int.MaxValue;

            string[] parts = version.Split('.');
            int major = 0, minor = 0;
            if (parts.Length > 0) int.TryParse(parts[0], out major);
            if (parts.Length > 1) int.TryParse(parts[1], out minor);
            return major * 1000 + minor;
        }

        // Picks the right index for the detected game version.
        private static int V(int v172, int v173)
        {
            return IsNewLayout ? v173 : v172;
        }

        // ------------------------------------------------------------------
        // SMS feed (cellphone_controller text-message array)
        // ------------------------------------------------------------------

        internal static readonly int SavedGlobalsBase = V(114904, 114963);
        internal static readonly int TextMessageArrayOffset = V(14148, 14150);
        internal static readonly int ArrayBase = SavedGlobalsBase + TextMessageArrayOffset + 1;

        internal static readonly int PhoneOwnerIndex = V(21610, 21649);
        internal const int CharSheetStride = 29;
        internal static readonly int CharSheetBase = V(2339, 2349);
        internal static readonly int PedHeadshotArray = V(24053, 24093);

        internal const int TextMsgPoolStart = 0;
        internal const int TextMsgPoolEnd = 19;
        internal const int TextMsgDirectorPoolStart = 24;
        internal const int TextMsgDirectorPoolEnd = 32;

        internal static readonly int DirectorModeGlobal = V(80280, 80337);

        internal const int SlotSize = 104;

        internal const int ChunkMaxBytes = 99;
        internal const int ChunkFieldCapacity = 128;
        internal const int MaxChunks = 3;

        internal const int TxtMsgStateFree = 0;
        internal const int TxtMsgStateActive = 1;
        internal const int TxtMsgStateLocked = 2;

        internal static readonly int PrologueGlobal = V(21553, 21592);

        internal const int NoCharacterSenderId = 145;

        internal static readonly int CharSheet145IconGlobal = CharSheetBase + 1 + 145 * CharSheetStride + 7;

        internal static readonly int TxtMsgFreeIndexGlobal = V(24051, 24091);

        internal static readonly int TxtMsgHeadshotIdGlobal = V(24044, 24083);

        internal static readonly int LastTxtMsgSenderGlobal = V(10167, 10206);

        internal static readonly int CellphoneFlagsGlobal = V(9463, 9502);
        internal const int NewTxtMsgFeedBit = 1;
        internal const int NewTxtMsgDrainBit = 7;

        internal static readonly int CustomSenderNameGlobal = V(10168, 10207);

        // ------------------------------------------------------------------
        // Email feed / inbox (appEmail)
        // ------------------------------------------------------------------

        internal static readonly int EmailFeedArrayBase = V(4521275, 4521354) + 1;
        internal const int EmailFeedSlotSize = 296;
        internal const int EmailFeedMaxSlots = 12;

        internal static readonly int EmailFeedFreeIndexGlobal = V(4524828, 4524907);

        internal static readonly int CellphoneTuBitsetGlobal = V(4524844, 4524923);
        internal const int DisplayEmailSignifierBit = 0;

        internal static readonly int EmailUnreadCountBase = V(46105, 46158);
        internal static readonly int EmailData = V(46113, 46166);
        internal static readonly int EmailCampaigns = V(49438, 49491);
        internal static readonly int EmailInbox = V(55051, 55104);

        internal const int EmailDefStride = 12;
        internal const int EmailCampaignStride = 46;
        internal const int EmailInboxStride = 120;

        internal const int EmailCustomDefSlot = 180;
        internal const int EmailCustomCampaignSlot = 110;

        internal const int EmailCustomHeaderStringSlot = 900;
        internal const int EmailCustomBodyStringSlot = 901;

        // ------------------------------------------------------------------
        // Character sheet field offsets (stable across versions)
        // ------------------------------------------------------------------

        internal const int CharSheetSortKeyOffset = 1;
        internal const int CharSheetLabelOffset = 3;
        internal const int CharSheetIconOffset = 7;

        internal const int CharSheetClaimMarkerOffset = 2;

        internal const int ClaimMarkerValue = 0x69467202;

        internal const int CharSheetLabelCapacity = 16;
        internal const int MaxContactNameLength = 15;

        internal const int CharSheetIconCapacity = 32;
        internal const int MaxContactIconLength = 31;
        internal const int CharSheetPhonebookOffset = 12;
        internal const int CharSheetCallerStatusOffset = 24;

        internal const int SortKeySentinel = 5000;

        internal const int MaxPhoneOwners = 5;
        internal const int PhonebookListed = 1;
        internal const int PhonebookUnlisted = 0;
        internal const int CallerKnown = 1;

        // ------------------------------------------------------------------
        // Call / phone state (cellphone_controller, appContacts)
        // ------------------------------------------------------------------

        internal static readonly int ContactInvolvedInCallGlobal = V(8778, 8817);

        internal static readonly int PhoneStateGlobal = PhoneOwnerIndex + 1;

        internal const int PhoneStateHomeScreen = 3;
        internal const int PhoneStateInCall = 9;
        internal const int PhoneStateDialing = 10;

        internal static readonly int ConversationStatusGlobal = V(22983, 23023);

        internal static readonly int ConversationRepeatTimerGlobal = V(23994, 24034);

        internal const int ConversationStatusEnded = 6;

        internal static readonly int PhoneScaleformHandleGlobal = V(21591, 21630);

        internal static readonly int ContactListRowMapBase = V(21616, 21655);
        internal const int ContactListRowCount = 221;

        internal static readonly int CallViewIndexGlobal = V(21590, 21629);

        internal const int PhoneStateContactList = 7;
        internal const int PhoneStateKeypad = 8;

        internal static int ContactListRow(int row)
        {
            return ContactListRowMapBase + 1 + row;
        }

        internal static readonly int CallAnswerTimeGlobal = V(24003, 24043);
        internal static readonly int CallBusyTimeoutGlobal = V(24002, 24042);

        internal const int ContactSlotPoolTop = 220;
        internal const int ContactSlotPoolBottom = 162;

        internal static bool IsReservedSlot(int slot)
        {
            return slot == 212 || slot == 213 || slot == 214;
        }

        internal static int CharSheetField(int character, int fieldOffset)
        {
            return CharSheetBase + 1 + character * CharSheetStride + fieldOffset;
        }
    }
}
