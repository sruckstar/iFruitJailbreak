using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;

namespace iFruitJailbreak
{
    public static class ContactIcon
    {
        public const string Default = "CHAR_DEFAULT";
        public const string Michael = "CHAR_MICHAEL";
        public const string Trevor = "CHAR_TREVOR";
        public const string Franklin = "CHAR_FRANKLIN";
        public const string Castro = "CHAR_CASTRO";
        public const string Arthur = "CHAR_ARTHUR";
        public const string Lester = "CHAR_LESTER";
        public const string StripperJuliet = "CHAR_STRIPPER_JULIET";
        public const string StripperNikki = "CHAR_STRIPPER_NIKKI";
        public const string StripperChastity = "CHAR_STRIPPER_CHASTITY";
        public const string StripperCheetah = "CHAR_STRIPPER_CHEETAH";
        public const string StripperSapphire = "CHAR_STRIPPER_SAPPHIRE";
        public const string StripperInfernus = "CHAR_STRIPPER_INFERNUS";
        public const string StripperFufu = "CHAR_STRIPPER_FUFU";
        public const string StripperPeach = "CHAR_STRIPPER_PEACH";
        public const string BrokenDownGirl = "CHAR_BROKEN_DOWN_GIRL";
        public const string TaxiLiz = "CHAR_TAXI_LIZ";
        public const string Stretch = "CHAR_STRETCH";
        public const string Ortega = "CHAR_ORTEGA";
        public const string Jimmy = "CHAR_JIMMY";
        public const string Tracey = "CHAR_TRACEY";
        public const string Amanda = "CHAR_AMANDA";
        public const string Simeon = "CHAR_SIMEON";
        public const string Lamar = "CHAR_LAMAR";
        public const string Ron = "CHAR_RON";
        public const string DetonateBomb = "CHAR_DETONATEBOMB";
        public const string Call911 = "CHAR_CALL911";
        public const string Cheng = "CHAR_CHENG";
        public const string Steve = "CHAR_STEVE";
        public const string Wade = "CHAR_WADE";
        public const string TennisCoach = "CHAR_TENNIS_COACH";
        public const string Solomon = "CHAR_SOLOMON";
        public const string Lazlow = "CHAR_LAZLOW";
        public const string EstateAgent = "CHAR_ESTATE_AGENT";
        public const string DomesticGirl = "CHAR_DOMESTIC_GIRL";
        public const string HitcherGirl = "CHAR_HITCHER_GIRL";
        public const string Devin = "CHAR_DEVIN";
        public const string Dave = "CHAR_DAVE";
        public const string Martin = "CHAR_MARTIN";
        public const string Floyd = "CHAR_FLOYD";
        public const string GayMilitary = "CHAR_GAYMILITARY";
        public const string Barry = "CHAR_BARRY";
        public const string Beverly = "CHAR_BEVERLY";
        public const string Dale = "CHAR_DALE";
        public const string Dom = "CHAR_DOM";
        public const string Joe = "CHAR_JOE";
        public const string Josef = "CHAR_JOSEF";
        public const string Josh = "CHAR_JOSH";
        public const string Magenta = "CHAR_MAGENTA";
        public const string Manuel = "CHAR_MANUEL";
        public const string JimmyBoston = "CHAR_JIMMY_BOSTON";
        public const string MaryAnn = "CHAR_MARY_ANN";
        public const string MrsA = "CHAR_MRS_A";
        public const string MrsB = "CHAR_MRS_B";
        public const string MrsThornhill = "CHAR_MRS_THORNHILL";
        public const string Nigel = "CHAR_NIGEL";
        public const string Oscar = "CHAR_OSCAR";
        public const string Cris = "CHAR_CRIS";
        public const string Hunter = "CHAR_HUNTER";
        public const string Sasquatch = "CHAR_SASQUATCH";
        public const string Ashley = "CHAR_ASHLEY";
        public const string Andreas = "CHAR_ANDREAS";
        public const string TowTonya = "CHAR_TOW_TONYA";
        public const string LsTouristBoard = "CHAR_LS_TOURIST_BOARD";
        public const string SocialClub = "CHAR_SOCIAL_CLUB";
        public const string Mechanic = "CHAR_MECHANIC";
        public const string ONeil = "CHAR_ONEIL";
        public const string Patricia = "CHAR_PATRICIA";
        public const string Rickie = "CHAR_RICKIE";
        public const string Tanisha = "CHAR_TANISHA";
        public const string Chef = "CHAR_CHEF";
        public const string Chop = "CHAR_CHOP";
        public const string Denise = "CHAR_DENISE";
        public const string Molly = "CHAR_MOLLY";
        public const string SteveMikeConf = "CHAR_STEVE_MIKE_CONF";
        public const string SteveTrevConf = "CHAR_STEVE_TREV_CONF";
        public const string FrankTrevConf = "CHAR_FRANK_TREV_CONF";
        public const string MikeFrankConf = "CHAR_MIKE_FRANK_CONF";
        public const string MikeTrevConf = "CHAR_MIKE_TREV_CONF";
        public const string Taxi = "CHAR_TAXI";
        public const string ChengSr = "CHAR_CHENGSR";
        public const string AllPlayersConf = "CHAR_ALL_PLAYERS_CONF";
        public const string DrFriedlander = "CHAR_DR_FRIEDLANDER";
        public const string Dreyfuss = "CHAR_DREYFUSS";
        public const string Omega = "CHAR_OMEGA";
        public const string GangApp = "CHAR_GANGAPP";
        public const string AlphaMailCouriers = "CHAR_ALPHA_MAIL_COURIERS";
        public const string Carsite4 = "CHAR_CARSITE4";
        public const string Paige = "CHAR_PAIGE";
        public const string Carsite3 = "CHAR_CARSITE3";
        public const string Malc = "CHAR_MALC";
        public const string Ljt = "CHAR_LJT";
        public const string BobcatSecurity = "CHAR_BOBCAT_SECURITY";
        public const string Bryony = "CHAR_BRYONY";
        public const string CasinoManager = "CHAR_CASINO_MANAGER";
        public const string Tom = "CHAR_TOM";
        public const string Casino = "CHAR_CASINO";
        public const string Tw = "CHAR_TW";
        public const string AirMech = "CHAR_AIRMECH";
        public const string ComicStore = "CHAR_COMIC_STORE";
        public const string Cook = "CHAR_COOK";
        public const string ProgressHub = "CHAR_PROGRESS_HUB";
        public const string Dax = "CHAR_DAX";
        public const string Ary = "CHAR_ARY";
        public const string LsCustoms = "CHAR_LS_CUSTOMS";
        public const string Marnie = "CHAR_MARNIE";
        public const string LesterDeathwish = "CHAR_LESTER_DEATHWISH";
        public const string DialASub = "CHAR_DIAL_A_SUB";
        public const string GunCar = "CHAR_GUN_CAR";
        public const string ChatCall = "CHAR_CHAT_CALL";
        public const string Ammunation = "CHAR_AMMUNATION";
        public const string Antonia = "CHAR_ANTONIA";
        public const string FilmNoir = "CHAR_FILMNOIR";
        public const string ActingUp = "CHAR_ACTING_UP";
        public const string Maude = "CHAR_MAUDE";
        public const string Hao = "CHAR_HAO";
        public const string PegasusDelivery = "CHAR_PEGASUS_DELIVERY";
        public const string PropertyTaxiLot = "CHAR_PROPERTY_TAXI_LOT";
        public const string PropertyCinemaVinewood = "CHAR_PROPERTY_CINEMA_VINEWOOD";
        public const string PropertyCinemaDowntown = "CHAR_PROPERTY_CINEMA_DOWNTOWN";
        public const string PropertyCinemaMorningwood = "CHAR_PROPERTY_CINEMA_MORNINGWOOD";
        public const string PropertyCarScrapYard = "CHAR_PROPERTY_CAR_SCRAP_YARD";
        public const string PropertyWeedShop = "CHAR_PROPERTY_WEED_SHOP";
        public const string PropertyBarTequilala = "CHAR_PROPERTY_BAR_TEQUILALA";
        public const string PropertyBarPitchers = "CHAR_PROPERTY_BAR_PITCHERS";
        public const string PropertyBarHenHouse = "CHAR_PROPERTY_BAR_HEN_HOUSE";
        public const string PropertyBarHookies = "CHAR_PROPERTY_BAR_HOOKIES";
        public const string Minotaur = "CHAR_MINOTAUR";
        public const string PropertyGolfClub = "CHAR_PROPERTY_GOLF_CLUB";
        public const string PropertyCarModShop = "CHAR_PROPERTY_CAR_MOD_SHOP";
        public const string PropertyTowingImpound = "CHAR_PROPERTY_TOWING_IMPOUND";
        public const string PropertyArmsTrafficking = "CHAR_PROPERTY_ARMS_TRAFFICKING";
        public const string PropertySonarCollections = "CHAR_PROPERTY_SONAR_COLLECTIONS";
        public const string LifeInvader = "CHAR_LIFEINVADER";
        public const string Abigail = "CHAR_ABIGAIL";
        public const string Blimp = "CHAR_BLIMP";
        public const string Saeeda = "CHAR_SAEEDA";
        public const string LestFrankConf = "CHAR_LEST_FRANK_CONF";
        public const string LestMikeConf = "CHAR_LEST_MIKE_CONF";
        public const string MonkeyMan = "CHAR_MONKEY_MAN";
        public const string Noir = "CHAR_NOIR";
        public const string Blimp2 = "CHAR_BLIMP2";
        public const string Sm25Faber = "CHAR_SM25_FABER";
        public const string Xm25FakeAvi = "CHAR_XM25_FAKEAVI";
        public const string LosSantosFire = "CHAR_LOS_SANTOS_FIRE";
        public const string FrankImaniConf = "CHAR_FRANK_IMANI_CONF";
        public const string FixFranklin = "CHAR_FIXFRANKLIN";
        public const string GhostsExposedParanormalInvestigators = "CHAR_GHOSTS_EXPOSED_PARANORMAL_INVESTIGATORS";
        public const string GruppeSechsSecurity = "CHAR_GRUPPE_SECHS_SECURITY";
        public const string Imani = "CHAR_IMANI";
        public const string Jamal = "CHAR_JAMAL";
        public const string S24Jenette = "CHAR_S24_JENETTE";
        public const string Jodi = "CHAR_JODI";
        public const string JunkJump = "CHAR_JUNK_JUMP";
        public const string Kdj = "CHAR_KDJ";
        public const string Keinemusik = "CHAR_KEINEMUSIK";
        public const string LsCarMeet = "CHAR_LS_CAR_MEET";
        public const string LosSantosMeteor = "CHAR_LOS_SANTOS_METEOR";
        public const string Wboss1 = "CHAR_WBOSS1";
        public const string Sum2FeedLuxuryAutos = "CHAR_SUM2_FEED_LUXURY_AUTOS";
        public const string MansionAiF = "CHAR_MANSION_AI_F";
        public const string MansionAiM = "CHAR_MANSION_AI_M";
        public const string MansionAiG = "CHAR_MANSION_AI_G";
        public const string Marcel = "CHAR_MARCEL";
        public const string BankMaze = "CHAR_BANK_MAZE";
        public const string MedicalCourier = "CHAR_MEDICAL_COURIER";
        public const string MiguelMadroza = "CHAR_MIGUEL_MADROZA";
        public const string Isldj4 = "CHAR_ISLDJ4";
        public const string MpBikerBoss = "CHAR_MP_BIKER_BOSS";
        public const string MpFamBoss = "CHAR_MP_FAM_BOSS";
        public const string MpMexBoss = "CHAR_MP_MEX_BOSS";
        public const string MpProfBoss = "CHAR_MP_PROF_BOSS";
        public const string Agent14 = "CHAR_AGENT14";
        public const string MpStretch = "CHAR_MP_STRETCH";
        public const string MpProstitute = "CHAR_MP_PROSTITUTE";
        public const string MpFmContact = "CHAR_MP_FM_CONTACT";
        public const string MpBrucie = "CHAR_MP_BRUCIE";
        public const string MpMerryweather = "CHAR_MP_MERRYWEATHER";
        public const string MpStripclubPr = "CHAR_MP_STRIPCLUB_PR";
        public const string MpMorsMutual = "CHAR_MP_MORS_MUTUAL";
        public const string MpGerald = "CHAR_MP_GERALD";
        public const string Carsite2 = "CHAR_CARSITE2";
        public const string Boatsite = "CHAR_BOATSITE";
        public const string Carsite = "CHAR_CARSITE";
        public const string Milsite = "CHAR_MILSITE";
        public const string Bikesite = "CHAR_BIKESITE";
        public const string Planesite = "CHAR_PLANESITE";
        public const string HumanDefault = "CHAR_HUMANDEFAULT";
        public const string EnglishDave = "CHAR_ENGLISH_DAVE";
        public const string Lazlow2 = "CHAR_LAZLOW2";
        public const string TonyPrince = "CHAR_TONY_PRINCE";
        public const string Oscar2 = "CHAR_OSCAR2";
        public const string PaMale = "CHAR_PA_MALE";
        public const string PaFemale = "CHAR_PA_FEMALE";
        public const string Pavel = "CHAR_PAVEL";
        public const string PrixLuxury = "CHAR_PRIX_LUXURY";
        public const string Sum2FeedPremiumDeluxe = "CHAR_SUM2_FEED_PREMIUM_DELUXE";
        public const string PizzaDelivery = "CHAR_PIZZA_DELIVERY";
        public const string Sm25Raf = "CHAR_SM25_RAF";
        public const string PilotRooster = "CHAR_PILOTROOSTER";
        public const string GtaPlusGarage = "CHAR_GTA_PLUS_GARAGE";
        public const string Sessanta = "CHAR_SESSANTA";
        public const string Sindy = "CHAR_SINDY";
        public const string StillSlipping = "CHAR_STILL_SLIPPING";
        public const string Tanner = "CHAR_TANNER";
        public const string Ulp = "CHAR_ULP";
        public const string VincentXm4 = "CHAR_VINCENTXM4";
        public const string Wendy = "CHAR_WENDY";
        public const string WestCoastClassics = "CHAR_WEST_COAST_CLASSICS";
        public const string Boatsite2 = "CHAR_BOATSITE2";
        public const string Yohan = "CHAR_YOHAN";
        public const string Yusuf = "CHAR_YUSUF";
        public const string S24Maude = "CHAR_S24_MAUDE";
    }

    public static class appContacts
    {
        private enum CallPhase { Idle, Dialing, Connected }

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

        private static int _prevPhoneState = -1;
        private static int _repaintDueAtGameTime;
        private static int _lastRowMapHash;

        public static int DialingTimeMs = 4000;
        public static int DefaultSortKey = 4900;

        public static int AddContact(string customText, string iconLabel = ContactIcon.Default, bool allOwners = true, int sortKey = -1)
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

            WriteIdentity(slot, customText, iconLabel);
            WriteSortKey(slot, sortKey);
            WriteClaimMarker(slot, GtaMemory.ClaimMarkerValue);

            int ownersTo = allOwners ? GtaMemory.MaxPhoneOwners : 1;
            for (int i = 0; i < ownersTo; i++)
            {
                int owner = allOwners ? i : Owner;
                SetPresenceForOwner(slot, owner, true);
            }

            _slotInfo[slot] = new ContactInfo { CustomText = customText, IconTxd = iconLabel };

            return slot; 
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
            if (!_slotInfo.ContainsKey(slot))
                return;

            ClearSlot(slot);
            _slotInfo.Remove(slot);

            if (_activeSlot == slot)
                ResetCallState();
        }

        private static bool _orphansReclaimed;

        public static void Update()
        {
            int phoneState = GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Read<int>();
            int callee = GlobalVariable.Get(GtaMemory.ContactInvolvedInCallGlobal).Read<int>();

            if (!_orphansReclaimed)
            {
                for (int slot = GtaMemory.ContactSlotPoolTop; slot >= GtaMemory.ContactSlotPoolBottom; slot--)
                {
                    if (GtaMemory.IsReservedSlot(slot))
                        continue;
                    if (IsOrphanedClaim(slot))
                        ClearSlot(slot);
                }
                _orphansReclaimed = true;
            }

            MonitorContactList(phoneState);

            switch (_phase)
            {
                case CallPhase.Idle:
                    if (phoneState == GtaMemory.PhoneStateDialing && _slotInfo.ContainsKey(callee))
                    {
                        GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Write<int>(GtaMemory.PhoneStateInCall);

                        _activeSlot = callee;
                        _phase = CallPhase.Dialing;
                        _connectAtGameTime = Game.GameTime + Math.Max(DialingTimeMs, 500);

                        StartRingSound();

                        DrawCallScreen(callee, "CELL_211");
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

        private static string ReadLabel(int slot)
        {
            IntPtr addr = GlobalVariable.Get(GtaMemory.CharSheetField(slot, GtaMemory.CharSheetLabelOffset)).MemoryAddress;
            if (addr == IntPtr.Zero)
                return "";

            string raw = Marshal.PtrToStringAnsi(addr, 16);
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
