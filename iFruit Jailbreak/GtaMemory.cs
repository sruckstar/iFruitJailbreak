namespace iFruitJailbreak
{
    internal static class GtaMemory
    {
        internal const int SavedGlobalsBase = 114904;
        internal const int TextMessageArrayOffset = 14148;
        internal const int ArrayBase = SavedGlobalsBase + TextMessageArrayOffset + 1;

        internal const int PhoneOwnerIndex = 21610;
        internal const int CharSheetBase = 2339;
        internal const int CharSheetStride = 29;
        internal const int PedHeadshotArray = 24053;

        internal const int TextMsgPoolStart = 0;         
        internal const int TextMsgPoolEnd = 19;          
        internal const int TextMsgDirectorPoolStart = 24; 
        internal const int TextMsgDirectorPoolEnd = 32;   

        internal const int DirectorModeGlobal = 80280;

        internal const int SlotSize = 104;

        internal const int ChunkMaxBytes = 99;
        internal const int ChunkFieldCapacity = 128;
        internal const int MaxChunks = 3;

        internal const int TxtMsgStateFree = 0;
        internal const int TxtMsgStateActive = 1;
        internal const int TxtMsgStateLocked = 2;

        internal const int PrologueGlobal = 21553;

        internal const int NoCharacterSenderId = 145;

        internal const int CharSheet145IconGlobal = CharSheetBase + 1 + 145 * CharSheetStride + 7; 

        internal const int TxtMsgFreeIndexGlobal = 24051;

        internal const int TxtMsgHeadshotIdGlobal = 24044;

        internal const int LastTxtMsgSenderGlobal = 10167;

        internal const int CellphoneFlagsGlobal = 9463;
        internal const int NewTxtMsgFeedBit = 1;
        internal const int NewTxtMsgDrainBit = 7;

        internal const int CustomSenderNameGlobal = 10168;

        internal const int EmailFeedArrayBase = 4521275 + 1;
        internal const int EmailFeedSlotSize = 296;
        internal const int EmailFeedMaxSlots = 12;

        internal const int EmailFeedFreeIndexGlobal = 4524828;

        internal const int CellphoneTuBitsetGlobal = 4524844;
        internal const int DisplayEmailSignifierBit = 0;

        internal const int EmailUnreadCountBase = 46105;
        internal const int EmailData = 46113;
        internal const int EmailCampaigns = 49438;
        internal const int EmailInbox = 55051;

        internal const int EmailDefStride = 12;
        internal const int EmailCampaignStride = 46;
        internal const int EmailInboxStride = 120;

        internal const int EmailCustomDefSlot = 180;
        internal const int EmailCustomCampaignSlot = 110;

        internal const int EmailCustomHeaderStringSlot = 900;
        internal const int EmailCustomBodyStringSlot = 901;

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

        internal const int ContactInvolvedInCallGlobal = 8778;

        internal const int PhoneStateGlobal = PhoneOwnerIndex + 1;

        internal const int PhoneStateHomeScreen = 3;
        internal const int PhoneStateInCall = 9;
        internal const int PhoneStateDialing = 10;

        internal const int ConversationStatusGlobal = 22983;

        internal const int ConversationRepeatTimerGlobal = 23994;

        internal const int ConversationStatusEnded = 6;

        internal const int PhoneScaleformHandleGlobal = 21591;

        internal const int ContactListRowMapBase = 21616;
        internal const int ContactListRowCount = 221;

        internal const int CallViewIndexGlobal = 21590;

        internal const int PhoneStateContactList = 7;
        internal const int PhoneStateKeypad = 8;

        internal static int ContactListRow(int row)
        {
            return ContactListRowMapBase + 1 + row;
        }

        internal const int CallAnswerTimeGlobal = 24003;
        internal const int CallBusyTimeoutGlobal = 24002;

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
