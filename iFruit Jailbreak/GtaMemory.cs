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

        // State 3 is the phone put away, not a visible screen:
        // cellphone_controller starts at 3 and forces anything below 4 back to
        // it every frame, so 3 is the idle value and only states >= 4 are
        // drawn. 4 is the raise animation, and it is the ONLY way into a
        // visible state - the game never jumps straight to 7/8/9/10 from an
        // idle phone.
        internal const int PhoneStateHomeScreen = 3;
        internal const int PhoneStateOpening = 4;
        internal const int PhoneStateClosing = 6;
        internal const int PhoneStateInCall = 9;
        internal const int PhoneStateDialing = 10;

        // ------------------------------------------------------------------
        // Incoming calls (appIncomingCall)
        //
        // The phone-state global lives one slot above PhoneOwnerIndex because
        // both are fields of the same script struct (Global_21649 in the
        // decompiled scripts, whose .f_1 is the state). The word immediately
        // BELOW the owner index is that struct's base, and it doubles as the
        // "a call is coming in" flag: cellphone_controller and appcontacts
        // both branch on "Global_21648 == 1" in phone state 9 to draw the
        // INCOMING CALL screen (CELL_217) instead of the outgoing one, and to
        // put ANSWER (CELL_203) / DECLINE (CELL_204) on the soft keys.
        //
        // No script in the game ever writes 1 into it - only the engine does,
        // when a native starts a call - so setting it ourselves is what makes
        // the phone ring for a caller the game does not know about.
        //
        // It is not a boolean, though: cellphone_flashhand owns the ringing
        // itself and drives the value through four states. While it holds 1
        // flashhand plays the player's chosen RINGTONE on the player ped
        // (PLAY_PED_RINGTONE, the incoming sound - not the "Remote_Ring"
        // ringback the outgoing modules play as a frontend sound), shakes the
        // pad, and watches the phone's own accept / cancel controls. On accept
        // it writes 2, on cancel 3, stopping the ringtone either way. So a mod
        // that raises the flag gets the ringtone and the input handling for
        // free, and only has to watch the value change.
        // ------------------------------------------------------------------

        internal static readonly int IncomingCallFlagGlobal = PhoneOwnerIndex - 1;

        internal const int IncomingCallNone = 0;
        internal const int IncomingCallRinging = 1;
        internal const int IncomingCallAnswered = 2;
        internal const int IncomingCallDeclined = 3;

        internal static readonly int ConversationStatusGlobal = G("ConversationStatusGlobal");

        // The two "the phone is opening into a call" hints. cellphone_controller
        // reads them in exactly one place - phone state 4, the raise animation -
        // where "if (either is set)" makes the raise finish in state 9 (in call)
        // instead of state 6 (put it away again). That is how a call the player
        // did not place gets a phone on screen at all, since state 4 is the only
        // route out of an idle phone.
        //
        // They are fields of the same call block as the conversation status, and
        // sit at +10 / +11 from it on every build checked (b3889: 23023 ->
        // 23033/23034; the older flashhand build: 22983 -> 22993/22994), so they
        // are derived rather than given their own database keys.
        //
        // (Declared after ConversationStatusGlobal on purpose: static field
        // initialisers run in declaration order, so the base has to be read
        // before anything derives from it.)
        internal static readonly int PhoneOpenIntoCallGlobal = ConversationStatusGlobal + 10;
        internal static readonly int PhoneOpenIntoCallAltGlobal = ConversationStatusGlobal + 11;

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
        // Virtual contacts (appContacts rows drawn past the char-sheet pool)
        //
        // The contact-list builder fills EVERY row of the row map: a row with
        // no contact left to place gets the scan bound itself (its "no
        // contact" sentinel, which it also gives sort key 5000 so it never
        // wins the sort). So the first row holding the sentinel is where the
        // game's own rows end.
        // ------------------------------------------------------------------

        internal static int ContactListRowSentinel => CharSheetScanCount;

        // The phone's input controls, as control ids. The phone scripts do not
        // hard-code them: they read them from fields of the same script struct
        // as the phone state, which is why the ids are derived from
        // PhoneOwnerIndex like IncomingCallFlagGlobal. Verified on Legacy 1.72
        // (owner 21610), Legacy 1.73 b3889 (21649) and Enhanced 1.73 (21666).
        internal static readonly int PhoneSelectControlGlobal = PhoneOwnerIndex - 31;
        internal static readonly int PhoneBackControlGlobal = PhoneOwnerIndex - 32;
        internal static readonly int PhoneListPageUpControlGlobal = PhoneOwnerIndex - 26;
        internal static readonly int PhoneListPageDownControlGlobal = PhoneOwnerIndex - 25;
        internal static readonly int PhoneListUpControlGlobal = PhoneOwnerIndex - 24;
        internal static readonly int PhoneListDownControlGlobal = PhoneOwnerIndex - 23;

        // "Select was handled, wait for release": appcontacts only accepts a
        // select while it is 0, and flashhand puts it back to 0 once neither
        // select nor back is held. Same struct, same derivation.
        internal static readonly int PhoneInputDebounceGlobal = PhoneOwnerIndex - 22;

        // The contact a mission insists on: while it is not 145, appcontacts
        // refuses to call anyone else (func_176, "iLocal_64 = 1"). Its offset
        // from the owner index is NOT constant (+229 on Legacy 1.72, +230 on
        // Legacy 1.73 and Enhanced 1.73), so it is an optional database key.
        internal static readonly int CallLockContactGlobal = GOpt("CallLockContactGlobal", -1);
        internal const int CallLockNone = 145;

        // Contact-list modes that change what a selection means. Bit 9 of the
        // cellphone flags turns a pick into "choose this contact" for a mission
        // (func_180 marks the char sheet instead of calling), bit 16 runs
        // func_200 in place of the normal list input, and bit 0 of the NEXT
        // flags word is the three-row special list. Virtual rows stay out of
        // all three.
        internal const int ContactPickModeBit = 9;
        internal const int ContactListAltInputBit = 16;
        internal const int ContactListSpecialModeBit = 0;
        internal static readonly int CellphoneFlags2Global = CellphoneFlagsGlobal + 1;

        // Set while the player ped holds the phone to its ear; appcontacts sets
        // it together with TASK_USE_MOBILE_PHONE and clears it when it lowers
        // the phone again.
        internal const int PhoneAtEarBit = 11;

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

        // ------------------------------------------------------------------
        // Phone applications (appHome)
        //
        // The icons on the phone's home screen are rows in one global array,
        // stride 15, 35 rows. cellphone_controller's registration function
        // gives the whole layout: f_0..f_3 are the GXT KEY of the app's name
        // (a TEXT_LABEL_15, not the text itself), f_4 is the home-screen
        // position 0..8 with -99 meaning hidden, f_5..f_8 are the name of the
        // game script to launch, f_9 caches its joaat, f_10 is the icon id
        // inside cellphone_ifruit.gfx, f_11 is the page (1 or 2), and
        // f_12..f_14 are three flags nothing ever reads back.
        //
        // The row index is not the screen position - it is a stable app id
        // (Contacts = 0, Messages = 1, Internet = 2, Camera = 3, Trackify =
        // 17). Rows 6, 8, 12, 18, 19 and 22 are written by no script in any
        // decompile checked, which is where a mod's own app goes.
        //
        // Redrawing the home screen only READS the table, so a row written
        // here survives the player going into an app and coming back. It does
        // not survive the two places that rebuild the table - the controller
        // starting up (a load, a character switch, an SP/MP transition) and
        // the "open an app programmatically" path - because both begin by
        // hiding all 35 rows. appHome therefore rewrites its rows from
        // Update() whenever it finds them taken back.
        //
        // All three indices are OPTIONAL, like DialedNumberArray: a version
        // whose section omits them disables appHome instead of aborting the
        // whole library.
        // ------------------------------------------------------------------

        internal static readonly int AppSlotTableBase = GOpt("AppSlotTableBase", -1);
        internal static readonly int AppSlotGridMapBase = GOpt("AppSlotGridMapBase", -1);
        internal static readonly int AppSlotGridUsedBase = GOpt("AppSlotGridUsedBase", -1);

        internal const int AppSlotStride = 15;
        internal const int AppSlotCount = 35;
        internal const int AppGridPositions = 9;

        // Field offsets inside one app row.
        internal const int AppSlotNameOffset = 0;      // GXT key, TEXT_LABEL_15
        internal const int AppSlotPositionOffset = 4;
        internal const int AppSlotScriptOffset = 5;    // TEXT_LABEL_15
        internal const int AppSlotScriptHashOffset = 9;
        internal const int AppSlotIconOffset = 10;
        internal const int AppSlotPageOffset = 11;

        internal const int AppSlotLabelCapacity = 16;
        internal const int AppPositionHidden = -99;

        internal static bool AppsSupported =>
            AppSlotTableBase >= 0 && AppSlotGridMapBase >= 0 && AppSlotGridUsedBase >= 0;

        internal static int AppSlotField(int app, int fieldOffset)
        {
            return AppSlotTableBase + 1 + app * AppSlotStride + fieldOffset;
        }

        // Position -> app index, written by whoever last drew the grid.
        internal static int AppGridMap(int position)
        {
            return AppSlotGridMapBase + 1 + position;
        }

        // Position -> "already taken", so two rows on one position do not
        // both draw; the lower row index wins.
        internal static int AppGridUsed(int position)
        {
            return AppSlotGridUsedBase + 1 + position;
        }

        // The home-screen page the grid was last built for. The phone has two
        // pages in the movie but only ever shows page 1 in practice, since the
        // soft key that would turn the page is gated on a global every branch
        // sets to 0. It still has to be read rather than assumed, because it
        // is what the grid builder was last handed.
        //
        // The gap between it and the "used" array's base is NOT constant, so
        // it cannot be derived: it is 37 words on Legacy 1.70-1.73, 36 on
        // Legacy 1.50-1.69, and 38 on both Enhanced builds. Assuming 37 lands
        // on a neighbouring global - not the page - on most versions.
        //
        // So it is a key of its own. Every section of both databases states
        // it, and the +37 below is only a last-resort fallback for a
        // hand-written section that omits it.
        private static readonly int AppSlotGridPageIndex = GOpt("AppSlotGridPageBase", -1);

        internal static int AppGridPageGlobal =>
            AppSlotGridPageIndex >= 0 ? AppSlotGridPageIndex : AppSlotGridUsedBase + 37;

        // The grid cell the movie currently has highlighted. HOMEMENU reports
        // every selection change back through SET_GLOBAL_ACTIONSCRIPT_FLAG, and
        // the phone script keeps it here; re-showing the home view needs it, so
        // that a repaint does not move the player's selection.
        //
        // It is a field of the same script struct as the phone state, like
        // SelectedAppGlobal - 20 words below the owner index on both builds
        // (flashhand 21610 -> 21590; b3889 21649 -> 21629).
        internal static readonly int AppGridSelectionGlobal = PhoneOwnerIndex - 20;

        // The index of the app the player just pressed. cellphone_flashhand
        // reads the highlighted grid position back from the scaleform movie,
        // looks the position up in the grid map and stores the result here
        // before putting the phone into the "loading an app" state and
        // requesting the script named in the row. Reading it is how a mod
        // learns WHICH icon was pressed, exactly, without asking the movie
        // for the selection itself.
        //
        // It is a field of the same script struct as the phone state, three
        // words above the owner index on every build checked (b3889 numbering:
        // owner 21649 -> 21652; the older flashhand build: 21610 -> 21613), so
        // it is derived rather than given a database key - the same reasoning
        // as IncomingCallFlagGlobal one word below.
        internal static readonly int SelectedAppGlobal = PhoneOwnerIndex + 3;

        // Bit 23 of the cellphone flags is "an app script has been requested
        // and is still loading". flashhand sets it when it calls REQUEST_SCRIPT
        // and clears it only once HAS_SCRIPT_LOADED comes back true. Both the
        // in-app timeout that returns the phone to the home screen and the
        // handler that opens apps refuse to run while it is up, so a mod whose
        // row names a script that will never load MUST clear it itself or the
        // phone stays stuck on a blank loading screen.
        internal const int AppLoadingBit = 23;

        // The phone state an app runs in: 7 is its top level, 8 a nested
        // screen. flashhand writes 7 the moment an icon is pressed, before the
        // script it requested has loaded.
        internal const int PhoneStateApp = 7;
        internal const int PhoneStateAppNested = 8;

        // State 6 is the home screen being up and idle - not a transition.
        // The raise animation (state 4) ends by writing 6, the way back out of
        // an app writes 6, and the grid's own input handlers all test for it,
        // so it is where the phone rests whenever the player is looking at the
        // icons. It is the same value as PhoneStateClosing, which is the older
        // name this file already had for it from the dialer's point of view:
        // "the app screen is going away" and "the home screen is up" are one
        // state, seen from either side.
        internal const int PhoneStateHomeScreenVisible = 6;

        // Scaleform views inside cellphone_ifruit.gfx, from the movie's own
        // componentArray. Only these exist - a view number outside the list
        // draws nothing.
        internal const int PhoneViewShutdown = 0;
        internal const int PhoneViewHomeMenu = 1;
        internal const int PhoneViewContactList = 2;
        internal const int PhoneViewCallScreen = 4;
        internal const int PhoneViewMessageList = 6;
        internal const int PhoneViewMessageView = 7;
        internal const int PhoneViewEmailList = 8;
        internal const int PhoneViewEmailView = 9;
        internal const int PhoneViewNumberPad = 11;
        internal const int PhoneViewSettings = 13;
        internal const int PhoneViewTodoList = 14;
        internal const int PhoneViewTodoView = 15;
        internal const int PhoneViewMissionRepeat = 18;
        internal const int PhoneViewJobList = 20;
    }
}
