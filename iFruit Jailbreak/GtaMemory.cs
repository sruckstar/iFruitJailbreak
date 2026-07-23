using System;

namespace iFruitJailbreak
{
    internal static class GtaMemory
    {
        // ------------------------------------------------------------------
        // Game-version handling
        //
        // The numbered global-variable arrays that this library writes into
        // shift their indices between GTA V title updates. Rather than hard-
        // coding one layout per version, the indices live in an external file
        // (ifruit_globals.ini) hosted on GitHub, keyed by GTA Online version.
        //
        // On first access GlobalsDatabase reads the Online version
        // (GET_ONLINE_VERSION), downloads the matching section and caches it
        // in "scripts/ifruit_globals". If the running version has no section
        // it throws GlobalsVersionException, which aborts initialization here
        // and stops the consuming script. See GlobalsDatabase.cs.
        //
        // New versions - including builds below 1.72 - are supported purely by
        // adding a section to ifruit_globals.ini; no code change is required.
        // ------------------------------------------------------------------

        // Loaded first so every G(...) below reads from a ready database.
        private static readonly GlobalsDatabase Globals = GlobalsDatabase.Load();

        // Fetches a version-specific index by its database key.
        private static int G(string key) => Globals.Get(key);

        // Optional key: returns fallback when the running version omits it, so
        // a feature that depends on it can degrade instead of aborting the
        // whole library at type-init time.
        private static int GOpt(string key, int fallback) => Globals.GetOptional(key, fallback);

        // ------------------------------------------------------------------
        // SMS feed (cellphone_controller text-message array)
        // ------------------------------------------------------------------

        internal static readonly int SavedGlobalsBase = G("SavedGlobalsBase");
        internal static readonly int TextMessageArrayOffset = G("TextMessageArrayOffset");
        internal static readonly int ArrayBase = SavedGlobalsBase + TextMessageArrayOffset + 1;

        internal static readonly int PhoneOwnerIndex = G("PhoneOwnerIndex");
        internal const int CharSheetStride = 29;
        internal static readonly int CharSheetBase = G("CharSheetBase");
        internal static readonly int PedHeadshotArray = G("PedHeadshotArray");

        internal const int TextMsgPoolStart = 0;
        internal const int TextMsgPoolEnd = 19;
        internal const int TextMsgDirectorPoolStart = 24;
        internal const int TextMsgDirectorPoolEnd = 32;

        internal static readonly int DirectorModeGlobal = G("DirectorModeGlobal");

        internal const int SlotSize = 104;

        internal const int ChunkMaxBytes = 99;
        internal const int ChunkFieldCapacity = 128;
        internal const int MaxChunks = 3;

        internal const int TxtMsgStateFree = 0;
        internal const int TxtMsgStateActive = 1;
        internal const int TxtMsgStateLocked = 2;

        internal static readonly int PrologueGlobal = G("PrologueGlobal");

        internal const int NoCharacterSenderId = 145;

        internal static readonly int CharSheet145IconGlobal = CharSheetBase + 1 + 145 * CharSheetStride + 7;

        internal static readonly int TxtMsgFreeIndexGlobal = G("TxtMsgFreeIndexGlobal");

        internal static readonly int TxtMsgHeadshotIdGlobal = G("TxtMsgHeadshotIdGlobal");

        internal static readonly int LastTxtMsgSenderGlobal = G("LastTxtMsgSenderGlobal");

        internal static readonly int CellphoneFlagsGlobal = G("CellphoneFlagsGlobal");
        internal const int NewTxtMsgFeedBit = 1;
        internal const int NewTxtMsgDrainBit = 7;

        internal static readonly int CustomSenderNameGlobal = G("CustomSenderNameGlobal");

        // ------------------------------------------------------------------
        // Email feed / inbox (appEmail)
        // ------------------------------------------------------------------

        internal static readonly int EmailFeedArrayBase = G("EmailFeedArrayBase") + 1;
        // 104 up to GTA Online 1.69, 296 from 1.70 on - so it comes from the database.
        internal static readonly int EmailFeedSlotSize = G("EmailFeedSlotSize");
        internal const int EmailFeedMaxSlots = 12;

        internal static readonly int EmailFeedFreeIndexGlobal = G("EmailFeedFreeIndexGlobal");

        internal static readonly int CellphoneTuBitsetGlobal = G("CellphoneTuBitsetGlobal");
        internal const int DisplayEmailSignifierBit = 0;

        internal static readonly int EmailUnreadCountBase = G("EmailUnreadCountBase");
        internal static readonly int EmailData = G("EmailData");
        internal static readonly int EmailCampaigns = G("EmailCampaigns");
        internal static readonly int EmailInbox = G("EmailInbox");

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

        internal static readonly int ContactInvolvedInCallGlobal = G("ContactInvolvedInCallGlobal");

        internal static readonly int PhoneStateGlobal = PhoneOwnerIndex + 1;

        internal const int PhoneStateHomeScreen = 3;
        internal const int PhoneStateInCall = 9;
        internal const int PhoneStateDialing = 10;

        internal static readonly int ConversationStatusGlobal = G("ConversationStatusGlobal");

        internal static readonly int ConversationRepeatTimerGlobal = G("ConversationRepeatTimerGlobal");

        internal const int ConversationStatusEnded = 6;

        internal static readonly int PhoneScaleformHandleGlobal = G("PhoneScaleformHandleGlobal");

        internal static readonly int ContactListRowMapBase = G("ContactListRowMapBase");

        // Number of character-sheet entries the game scans when building the
        // contact list ("while (i < N)" in appcontacts). Grows with title
        // updates as R* adds characters: 172 on 1.50 up to 222 on 1.73.
        // Slots at or above it are never scanned, so both the row map size
        // and the free-slot pool must stay below this bound.
        internal static readonly int CharSheetScanCount = G("CharSheetScanCount");

        // The game fills one row per scanned entry ("while (i < N) { ...
        // Global_21655[i] = pick; }" in appcontacts), so the row map holds
        // exactly N rows - not N-1.
        internal static readonly int ContactListRowCount = CharSheetScanCount;

        internal static readonly int CallViewIndexGlobal = G("CallViewIndexGlobal");

        internal const int PhoneStateContactList = 7;
        internal const int PhoneStateKeypad = 8;

        internal static int ContactListRow(int row)
        {
            return ContactListRowMapBase + 1 + row;
        }

        internal static readonly int CallAnswerTimeGlobal = G("CallAnswerTimeGlobal");
        internal static readonly int CallBusyTimeoutGlobal = G("CallBusyTimeoutGlobal");

        internal static readonly int ContactSlotPoolTop = Math.Min(220, CharSheetScanCount - 1);
        internal const int ContactSlotPoolBottom = 162;

        internal static bool IsReservedSlot(int slot)
        {
            return slot == 212 || slot == 213 || slot == 214;
        }

        internal static int CharSheetField(int character, int fieldOffset)
        {
            return CharSheetBase + 1 + character * CharSheetStride + fieldOffset;
        }

        // ------------------------------------------------------------------
        // Keypad-dialed numbers (appDialer)
        //
        // When the player types a number on the phone keypad and presses call,
        // appcontacts.c persists the typed digits into the per-owner array
        // Global_10293[owner] (stride 4, a TEXT_LABEL_15) and sets the
        // "contact involved in call" global to the KeypadDialSlot pseudo-slot
        // (144) before the phone enters the dialing state. appDialer reads the
        // string back to detect custom numbers. See phone-number research.
        //
        // DialedNumberArray is OPTIONAL: a version whose section omits it
        // returns -1 here, which disables appDialer on that version while the
        // rest of the library keeps working.
        // ------------------------------------------------------------------

        internal static readonly int DialedNumberArray = GOpt("DialedNumberArray", -1);
        internal const int DialedNumberStride = 4;
        internal const int DialedNumberCapacity = 16;
        internal const int KeypadDialSlot = 144;

        internal static bool DialerSupported => DialedNumberArray >= 0;

        // Global index of the dialed-number string for a given phone owner.
        internal static int DialedNumberField(int owner)
        {
            return DialedNumberArray + 1 + owner * DialedNumberStride;
        }
    }
}
