using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace iFruitJailbreak
{
    /// <summary>
    /// Puts a mod's own application on the phone's home screen.
    ///
    /// An app in GTA V is a row in a global table: a name, a home-screen
    /// position, an icon, and the name of the game script the phone launches
    /// when the icon is pressed. That last field is the whole launch
    /// contract - the phone does REQUEST_SCRIPT and START_NEW_SCRIPT on it -
    /// so a C# script can never BE an app the way appTextMessage is. Name a
    /// script that does not exist and the phone waits forever on a blank
    /// loading screen.
    ///
    /// So this module is reactive, the same shape as <see cref="appDialer"/>
    /// and <see cref="appContacts"/>: it registers the row so the icon and
    /// its name appear for real, then watches for the press and takes the
    /// screen over itself before the game gets anywhere. The press is read
    /// from the global cellphone_flashhand writes the pressed app's index
    /// into, so it is exact even with several mod icons on screen, and the
    /// "a script is loading" flag is cleared in the same breath - otherwise
    /// the phone would sit on that loading screen with its own timeout
    /// disabled.
    ///
    /// Two ways to use it, matching the two things a mod usually wants:
    ///
    /// <list type="number">
    /// <item><description><b>Just an icon.</b> <see cref="RegisterIcon"/>
    /// gives you a home-screen icon and a name, and
    /// <see cref="PhoneApp.JustOpened"/> tells you when it was pressed. The
    /// mod does whatever it likes - close the phone and start a mission, open
    /// its own NativeUI menu, toggle something. Nothing is drawn on the
    /// phone, and the phone is sent back to the home screen unless the mod
    /// asks to keep it (<see cref="PhoneApp.KeepPhoneOpen"/>).</description></item>
    /// <item><description><b>A real app.</b> <see cref="RegisterApp"/> does
    /// the same but hands back a <see cref="PhoneMenu"/>: a scrolling list of
    /// rows, each with an icon and a line of text, drawn with the phone's own
    /// Scaleform movie, with a header and soft keys. The framework paints it,
    /// moves the highlight, handles Back, and reports which row the player
    /// picked.</description></item>
    /// </list>
    ///
    /// Drive it with a per-frame <see cref="Update"/> call, like the other
    /// modules, and call <see cref="Shutdown"/> when the script unloads so the
    /// rows and borrowed text labels go back the way they were.
    ///
    /// <see cref="Update"/> also keeps the rows alive, which is not optional:
    /// the phone controller rebuilds the whole table from scratch - hiding
    /// every one of the 35 rows first - when it starts up and every time an
    /// app is launched programmatically. A row written once is therefore gone
    /// after a load, a character switch, or the game opening an app by itself,
    /// so every frame the row is compared against what was registered and
    /// written back if the game has taken it.
    /// </summary>
    public static class appHome
    {
        // Table rows no script in any decompile ever writes to. Registration
        // is not per-frame - the game rewrites the table only when the phone
        // controller starts and when an app is launched programmatically - so
        // a row parked here survives the player going into an app and back.
        private static readonly int[] FreeSlots = { 19, 18, 22, 12, 8, 6 };

        // The app name is a GXT KEY in the table, not text, so the name has to
        // live in a real label. These are the labels appHome borrows and
        // rewrites through GxtInject; they are restored on Shutdown, one per
        // app.
        //
        // They are picked for being dead weight: no script in any decompile
        // mentions them, so nothing else on the phone shows the text that is
        // about to be replaced. That has to be checked rather than assumed -
        // CELL_220, CELL_222 and especially CELL_225 look equally spare and
        // are not: CELL_225 labels the soft key that turns the home screen's
        // page, and borrowing it would relabel a button of the game's.
        //
        // A label is only usable if it exists in the loaded GXT and its
        // vanilla text is at least as long as the name going in - the text
        // is overwritten in place, so a longer name has nowhere to go. Both
        // are checked when the donor is claimed, which is why this is a pool
        // to search rather than a list to index.
        private static readonly string[] NameDonors =
        {
            "CELL_223", "CELL_224", "CELL_228", "CELL_230",
            "CELL_231", "CELL_234", "CELL_235", "CELL_236",
            "CELL_237", "CELL_238", "CELL_239", "CELL_242",
        };

        private static readonly Dictionary<int, PhoneApp> _apps = new Dictionary<int, PhoneApp>();
        private static readonly List<PhoneApp> _order = new List<PhoneApp>();

        private static PhoneApp _openApp;
        private static bool _sawPress;

        // The phone state Update saw last frame, so that arriving at the home
        // screen can be told apart from sitting on it.
        private static int _lastPhoneState = -1;

        /// <summary>
        /// Whether the running game version supports phone applications. It is
        /// <c>false</c> when the version's section of the globals database
        /// omits the app-table indices, in which case every call here is a
        /// no-op instead of writing into the wrong memory.
        /// </summary>
        public static bool Supported => GtaMemory.AppsSupported;

        /// <summary>The app whose screen is up right now, or <c>null</c>.</summary>
        public static PhoneApp OpenApp => _openApp;

        /// <summary>
        /// Adds an icon to the phone's home screen that does nothing on its
        /// own. Watch <see cref="PhoneApp.JustOpened"/> to find out when the
        /// player pressed it and do whatever the mod wants from there.
        /// </summary>
        /// <param name="name">The name shown under the icon. The phone shows
        /// it as the header of the highlighted icon, so keep it short.</param>
        /// <param name="icon">An icon id from <see cref="PhoneIcon"/>.</param>
        /// <param name="position">Home-screen cell 0-8, or -1 for the first
        /// free one.</param>
        /// <param name="page">Home-screen page, 1 or 2, or 0 to let appHome
        /// decide - which means page 1 if it has a free cell and page 2
        /// otherwise. In single player the game fills page 1 completely, so
        /// leaving this alone is usually what a mod wants.</param>
        /// <returns>The app, or <c>null</c> when the version is unsupported or
        /// the table is full.</returns>
        public static PhoneApp RegisterIcon(string name, int icon,
                                            int position = -1, int page = 0)
        {
            return Register(name, icon, position, page, withMenu: false);
        }

        /// <summary>
        /// Adds an icon that opens a screen of the mod's own: the returned
        /// app carries a <see cref="PhoneApp.Menu"/> to fill with rows. The
        /// framework draws it, scrolls it and reports the player's choice.
        /// </summary>
        /// <inheritdoc cref="RegisterIcon"/>
        public static PhoneApp RegisterApp(string name, int icon,
                                           int position = -1, int page = 0)
        {
            return Register(name, icon, position, page, withMenu: true);
        }

        private static PhoneApp Register(string name, int icon, int position,
                                         int page, bool withMenu)
        {
            if (!Supported)
                return null;

            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("name cannot be empty.", nameof(name));

            // Not every icon id can be a home-screen tile: the tile sprite has
            // frames only for the ones the game itself puts there, and asking
            // for any other leaves the tile showing blank or the artwork of
            // whichever app used that tile last. Refuse it here rather than
            // let it become a mystery on screen.
            if (!PhoneIcon.IsValidForHomeScreen(icon))
                throw new ArgumentOutOfRangeException(nameof(icon),
                    "icon must be one of PhoneIcon.HomeScreenIconList() - the home " +
                    "screen has artwork only for the icons the game uses there, and " +
                    "any other id draws a blank or stale tile.");

            if (page != 0 && page != 1 && page != 2)
                throw new ArgumentOutOfRangeException(nameof(page),
                    "page must be 1, 2, or 0 to let appHome choose.");

            if (position >= GtaMemory.AppGridPositions)
                throw new ArgumentOutOfRangeException(nameof(position),
                    "position must be 0-" + (GtaMemory.AppGridPositions - 1) + ", or -1 for the first free cell.");

            int slot = TakeFreeSlot();
            if (slot < 0)
                return null;

            string donor = TakeNameDonor(name);
            if (donor == null)
                return null;

            // A position of -1 stays -1 for now. Picking a free cell means
            // reading the table, and at the moment a script registers - the
            // first tick after a load - the controller may not have built it
            // yet, so anything read here is stale. Update() resolves it on the
            // first frame the table looks real, and re-resolves it whenever
            // the controller rebuilds the table underneath us.
            var app = new PhoneApp(slot, donor, name, icon, position, page, withMenu);
            _apps[slot] = app;
            _order.Add(app);

            app.WriteRow();
            return app;
        }

        /// <summary>
        /// Takes an app's icon off the home screen and gives its row and text
        /// label back. Anything the app was showing is closed first.
        /// </summary>
        public static void Remove(PhoneApp app)
        {
            if (app == null || !_apps.ContainsKey(app.Slot))
                return;

            if (_openApp == app)
                CloseCurrent(returnToHomeScreen: true);

            app.ClearRow();
            GxtInject.Restore(app.NameLabel);

            _apps.Remove(app.Slot);
            _order.Remove(app);
        }

        /// <summary>
        /// Per-frame driver. Call it from the script's tick, the same way
        /// <see cref="appContacts.Update"/> and <see cref="appDialer.Update"/>
        /// are called.
        /// </summary>
        public static void Update()
        {
            AddonCompatCheck.Poll();

            if (!Supported || _apps.Count == 0)
                return;

            bool rowsChanged = KeepRowsAlive();

            int phoneState = GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Read<int>();

            // The grid draws from a snapshot the phone pushes into the movie,
            // not from the table, and it only refreshes that snapshot on the
            // way in and out of a screen. So a row written while the player is
            // already looking at the home screen is invisible until they go
            // somewhere and come back - which is precisely the "open any app
            // and return, then the icons appear" symptom. Pushing the cell
            // ourselves is what makes a freshly written row show up now.
            //
            // Only while the home screen is actually up: below that the movie
            // is not showing the grid, and the phone rebuilds it on the way in
            // anyway. The rebuild on the way in is also why this must run when
            // the row did NOT change - that rebuild drops our cell from the
            // snapshot while leaving the table row intact, so "unchanged row"
            // and "still on screen" are not the same thing.
            // Arriving at the home screen from anywhere else means the phone
            // has just rebuilt the grid from the table, and a rebuild draws
            // our rows the game's way: the name resolved from the GXT key in
            // the row, not the text we push. It leaves the gridmap naming our
            // slot, so nothing below would notice. Treat every arrival as
            // stale and repaint - that is what keeps the name from reverting
            // to the borrowed label's vanilla text, or vanishing when the
            // rebuild gives the tile no title at all.
            bool arrivedAtHomeScreen =
                phoneState == GtaMemory.PhoneStateHomeScreenVisible &&
                _lastPhoneState != GtaMemory.PhoneStateHomeScreenVisible;

            _lastPhoneState = phoneState;

            if (phoneState == GtaMemory.PhoneStateHomeScreenVisible)
            {
                if (arrivedAtHomeScreen)
                    ForgetDrawnCells();

                if (rowsChanged || arrivedAtHomeScreen || !CellsAreDrawn())
                    PushRowsToMovie();
            }

            // The phone went away, or a call took the screen. Either way our
            // screen is gone and the app is over.
            if (phoneState < GtaMemory.PhoneStateApp ||
                phoneState == GtaMemory.PhoneStateInCall)
            {
                if (_openApp != null)
                    CloseCurrent(returnToHomeScreen: false);

                _sawPress = false;
                return;
            }

            if (_openApp != null)
            {
                _openApp.Tick();

                // The app asked to be done, or the player backed out of it.
                if (_openApp.WantsClose)
                    CloseCurrent(returnToHomeScreen: true);

                return;
            }

            // Not in an app yet: watch for one of ours being pressed. The
            // press shows up as the phone entering the app state with our row
            // index in the "app being opened" global.
            if (phoneState != GtaMemory.PhoneStateApp)
            {
                _sawPress = false;
                return;
            }

            if (_sawPress)
                return;

            int selected = GlobalVariable.Get(GtaMemory.SelectedAppGlobal).Read<int>();

            PhoneApp app;
            if (!_apps.TryGetValue(selected, out app))
                return;

            _sawPress = true;
            Open(app);
        }

        /// <summary>
        /// What the home screen looks like right now, one line per cell of the
        /// page: which app row occupies it, or that it is free. There are only
        /// nine cells on a page and the game fills most of page 1 by itself,
        /// so an icon that never shows up is usually a full page rather than a
        /// broken registration - this is how to tell the two apart.
        /// </summary>
        public static string DescribeGrid(int page = 1)
        {
            if (!Supported)
                return "phone apps are not supported on this game version";

            var text = new System.Text.StringBuilder();
            text.Append("page ").Append(page).Append(':');

            for (int pos = 0; pos < GtaMemory.AppGridPositions; pos++)
            {
                text.Append("  ").Append(pos).Append('=');

                int owner = -1;
                for (int slot = 0; slot < GtaMemory.AppSlotCount; slot++)
                {
                    int slotPage = GlobalVariable
                        .Get(GtaMemory.AppSlotField(slot, GtaMemory.AppSlotPageOffset))
                        .Read<int>();

                    if (slotPage != page)
                        continue;

                    if (GlobalVariable
                            .Get(GtaMemory.AppSlotField(slot, GtaMemory.AppSlotPositionOffset))
                            .Read<int>() == pos)
                    {
                        owner = slot;
                        break;
                    }
                }

                if (owner < 0)
                    text.Append("free");
                else if (_apps.ContainsKey(owner))
                    text.Append("OURS(").Append(owner).Append(')');
                else
                    text.Append("app").Append(owner);
            }

            return text.ToString();
        }

        /// <summary>
        /// Gives every row and borrowed label back. Call it when the script
        /// unloads, so a reloaded script does not leave a dead icon behind.
        /// </summary>
        public static void Shutdown()
        {
            if (_openApp != null)
                CloseCurrent(returnToHomeScreen: true);

            // Hiding the row is not enough on its own: the grid is drawing a
            // snapshot that still has our icon in it, and nothing will rebuild
            // that snapshot until the player leaves the home screen. Take the
            // cell out of the movie too, so unloading the script clears the
            // icon there and then.
            int scaleform = GlobalVariable
                .Get(GtaMemory.PhoneScaleformHandleGlobal).Read<int>();

            foreach (PhoneApp app in _order)
            {
                if (scaleform != 0)
                    ReleaseCell(scaleform, app);

                app.ClearRow();
                GxtInject.Restore(app.NameLabel);
            }

            if (scaleform != 0)
                RedrawGrid(scaleform);

            _apps.Clear();
            _order.Clear();
            _sawPress = false;
        }

        // ------------------------------------------------------------------
        // Internals
        // ------------------------------------------------------------------

        // Taking the screen over. The phone is already in the app state - the
        // press handler put it there - and it has already asked the streamer
        // for the script our row names. That script will never load, and the
        // "still loading" flag it set gates BOTH the handler that would open
        // another app and the timeout that would bail back to the home screen,
        // so clearing it is not optional: leave it up and the phone is stuck.
        private static void Open(PhoneApp app)
        {
            ClearAppLoadingFlag();

            _openApp = app;
            app.Open();

            if (app.Menu == null && !app.KeepPhoneOpen)
            {
                // Icon-only app that does not want the phone: hand the screen
                // straight back rather than leaving a blank app state up.
                CloseCurrent(returnToHomeScreen: true);
            }
        }

        private static void CloseCurrent(bool returnToHomeScreen)
        {
            PhoneApp app = _openApp;
            _openApp = null;

            if (app == null)
                return;

            app.Close();

            if (!returnToHomeScreen)
                return;

            // Only push the phone back to the grid if it is still on a screen
            // we own - never yank it out of a call that came in meanwhile.
            int phoneState = GlobalVariable.Get(GtaMemory.PhoneStateGlobal).Read<int>();
            if (phoneState == GtaMemory.PhoneStateApp ||
                phoneState == GtaMemory.PhoneStateAppNested)
            {
                GlobalVariable.Get(GtaMemory.PhoneStateGlobal)
                    .Write<int>(GtaMemory.PhoneStateClosing);

                // That state makes the phone rebuild the grid itself, from the
                // table - which means our tile comes back drawn the game's
                // way: the name as the GXT key in the row rather than the text
                // we push. The gridmap still names our slot afterwards, so the
                // usual staleness check would see nothing wrong. Forget the
                // drawn cells explicitly so the tile is repainted with its
                // real name once the grid is back up.
                ForgetDrawnCells();
            }
        }

        // Drop what we think the movie is showing, so the next Update repaints
        // every tile. Used whenever the phone is about to rebuild the grid on
        // its own and would draw our rows the game's way.
        private static void ForgetDrawnCells()
        {
            foreach (PhoneApp app in _order)
                app.DrawnPosition = -1;
        }

        private static void ClearAppLoadingFlag()
        {
            var flags = GlobalVariable.Get(GtaMemory.CellphoneFlagsGlobal);
            flags.Write<int>(flags.Read<int>() & ~(1 << GtaMemory.AppLoadingBit));
        }

        // The controller rebuilds the table wholesale: func_144 hides all 35
        // rows and rewrites the game's own, and it runs when the controller
        // starts (load, character switch, SP/MP transition) and inside the
        // "open an app programmatically" path. Both take our row with them,
        // which is why registration cannot be a one-off. Comparing the row
        // against what was registered is cheap - a handful of global reads -
        // and rewriting it costs nothing on the frames where it still matches.
        // Returns true when any row had to be written, i.e. the table changed
        // and whatever the movie is currently showing is now out of date.
        private static bool KeepRowsAlive()
        {
            bool wrote = false;

            foreach (PhoneApp app in _order)
            {
                bool intact = app.RowIsIntact();

                // An intact row is not the same as a VISIBLE one. Two rows can
                // name the same cell quite happily - the table has no rule
                // against it - and the grid then draws whichever has the lower
                // row index, silently. Our rows are high (18, 19, 22...), so a
                // cell a game app also claims is a cell we lose. That is what
                // an auto-assigned position picked off a half-built table looks
                // like afterwards: a perfectly intact row nobody can see. So
                // the conflict check runs every frame, not only when the row
                // has been taken back.
                if (!app.PositionIsFixed &&
                    (app.Position < 0 || !IsPositionFree(app.Page, app.Position, app.Slot)))
                {
                    int position = FindFreePosition(app.Page, app.Slot);

                    // Nothing free. Page 2 is not an escape hatch: the movie
                    // has one, but cellphone_flashhand gates it on a global it
                    // sets to 0 down every branch, so the soft key that would
                    // turn to it is never drawn and the page is unreachable.
                    // The only way onto a full screen is to take a cell, which
                    // is a real cost to the player and so is never done unless
                    // the mod said it may.
                    if (position < 0 && app.MayReplaceGameApp)
                        position = FindReplaceablePosition(app.Page, app.Slot);

                    if (position < 0)
                    {
                        // Nowhere to go right now. Keep the row written so the
                        // icon appears the moment a cell frees up.
                        if (!intact)
                        {
                            app.WriteRow();
                            wrote = true;
                        }
                        continue;
                    }

                    app.SetPositionInternal(position, app.Page);
                    intact = false;
                }

                if (!intact)
                {
                    app.WriteRow();
                    wrote = true;
                }
            }

            return wrote;
        }

        // Writing the row is only half the job. The table is not what the home
        // screen draws from - cellphone_flashhand's func_121 walks the table
        // once and pushes one SET_DATA_SLOT per cell into the movie, and the
        // grid then draws that snapshot until something makes it walk the
        // table again. Nothing does, per frame: func_121 runs when the phone
        // is raised, when a page turns, and on the way back out of an app.
        //
        // A row written after that walk is therefore a perfectly valid row
        // that nobody has told the movie about. That is exactly what "the
        // icons only appear after opening some other app and coming back"
        // is - the trip back through the app state is a func_121 call, and
        // the only one a player can reach on demand.
        //
        // So the mod pushes its own cell, the same way and with the same
        // parameters func_121 would: view 1 (HOMEMENU), the cell, the icon
        // id, a badge count of 0, the name, and full alpha. The movie's
        // HOMEMENU treats a slot whose icon entry is undefined as an empty
        // cell and hides it, which is the other half of the missing icon:
        // an app the game never announced has no entry there at all.
        private static void PushRowsToMovie()
        {
            int scaleform = GlobalVariable
                .Get(GtaMemory.PhoneScaleformHandleGlobal).Read<int>();

            if (scaleform == 0)
                return;

            foreach (PhoneApp app in _order)
            {
                if (app.Page != CurrentPage)
                    continue;

                // Hidden, or still waiting for a cell. Whatever the movie was
                // last told about the cell this app used to sit on is now a
                // lie, and the phone will not correct it until its next
                // rebuild - so hand the cell back explicitly rather than
                // leaving a ghost icon that still opens the app.
                if (app.RowPosition < 0 || app.RowPosition >= GtaMemory.AppGridPositions)
                {
                    ReleaseCell(scaleform, app);
                    continue;
                }

                Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT");
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT,
                    GtaMemory.PhoneViewHomeMenu);
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, app.RowPosition);
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, app.Icon);
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
                PushLabel(app.Name);
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, AppIconOpaque);
                Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

                // func_121 records the cell in the same breath: the gridmap
                // says which row owns the cell and the "used" flag stops a
                // later row claiming it. The press handler reads the pressed
                // app's index straight out of the gridmap, so a cell drawn
                // without this would open whatever the map still remembers.
                GlobalVariable.Get(GtaMemory.AppGridMap(app.RowPosition))
                    .Write<int>(app.Slot);
                GlobalVariable.Get(GtaMemory.AppGridUsed(app.RowPosition))
                    .Write<int>(1);

                // Moving to another cell leaves the old one drawn, so it has
                // to be given back before the new one is remembered.
                if (app.DrawnPosition >= 0 && app.DrawnPosition != app.RowPosition)
                    ClearCell(scaleform, app.DrawnPosition);

                app.DrawnPosition = app.RowPosition;
            }

            RedrawGrid(scaleform);
        }

        // Re-show the home view so the slots just written are picked up. The
        // second parameter is the highlighted cell, which must be left where
        // the player put it - this is a repaint, not a selection change.
        private static void RedrawGrid(int scaleform)
        {
            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "DISPLAY_VIEW");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT,
                GtaMemory.PhoneViewHomeMenu);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, HighlightedCell);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        }

        // Give a cell back: blank it in the movie and let go of the grid
        // bookkeeping, but only if it is still ours. A rebuild may already
        // have handed the cell to a game app, and blanking it then would take
        // that app's icon off the screen instead of ours.
        private static void ReleaseCell(int scaleform, PhoneApp app)
        {
            int cell = app.DrawnPosition;
            app.DrawnPosition = -1;

            if (cell < 0 || cell >= GtaMemory.AppGridPositions)
                return;

            if (GlobalVariable.Get(GtaMemory.AppGridMap(cell)).Read<int>() != app.Slot)
                return;

            ClearCell(scaleform, cell);
        }

        // An empty cell is a data slot with nothing after the slot number:
        // HOMEMENU reads the icon entry as undefined and hides the tile, which
        // is how the grid draws a page with fewer than nine apps on it.
        private static void ClearCell(int scaleform, int cell)
        {
            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT,
                GtaMemory.PhoneViewHomeMenu);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, cell);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            GlobalVariable.Get(GtaMemory.AppGridMap(cell)).Write<int>(0);
            GlobalVariable.Get(GtaMemory.AppGridUsed(cell)).Write<int>(0);
        }

        // Whether the grid's own bookkeeping still credits our cells to us.
        // The phone's rebuild clears the map and the "used" flags before it
        // walks the table, so a cell that no longer names our row is a cell
        // the movie has been redrawn without - even though the table row
        // itself survived. That is the cheap way to notice a rebuild we did
        // not cause, without pushing to the movie on every single frame.
        private static bool CellsAreDrawn()
        {
            foreach (PhoneApp app in _order)
            {
                if (app.RowPosition < 0 || app.RowPosition >= GtaMemory.AppGridPositions)
                    continue;

                if (app.Page != CurrentPage)
                    continue;

                // What we last drew is not where the app now belongs - a
                // change on our side, like a new icon or a move, that the
                // movie has not been told about yet.
                if (app.DrawnPosition != app.RowPosition)
                    return false;

                if (GlobalVariable.Get(GtaMemory.AppGridMap(app.RowPosition))
                        .Read<int>() != app.Slot)
                    return false;
            }

            return true;
        }

        // Free text into a scaleform string, via the GXT key the row's name
        // was injected into - the movie wants the name as a text component,
        // exactly as func_121 passes it.
        private static void PushLabel(string text)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "CELL_2000");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text ?? "");
            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
        }

        // Which page the home screen is showing, as func_121 was last told.
        private static int CurrentPage
        {
            get
            {
                int page = GlobalVariable.Get(GtaMemory.AppGridPageGlobal).Read<int>();
                return page <= 0 ? 1 : page;
            }
        }

        // The cell the grid has highlighted. The movie reports it back into a
        // global on every selection change, so re-showing the view can put the
        // highlight back exactly where it was.
        private static int HighlightedCell
        {
            get
            {
                int cell = GlobalVariable.Get(GtaMemory.AppGridSelectionGlobal).Read<int>();
                return cell >= 0 && cell < GtaMemory.AppGridPositions ? cell : 0;
            }
        }

        private static int TakeFreeSlot()
        {
            foreach (int slot in FreeSlots)
            {
                if (!_apps.ContainsKey(slot))
                    return slot;
            }
            return -1;
        }

        // A donor has to be free, real, and roomy enough for the name, since
        // the text is written over the vanilla string in place.
        private static string TakeNameDonor(string name)
        {
            int needed = System.Text.Encoding.UTF8.GetByteCount(name) + 1;

            foreach (string label in NameDonors)
            {
                bool taken = false;
                foreach (PhoneApp app in _order)
                {
                    if (app.NameLabel == label)
                    {
                        taken = true;
                        break;
                    }
                }

                if (taken)
                    continue;

                if (GxtInject.Capacity(label) >= needed)
                    return label;
            }
            return null;
        }

        // A cell is free when no app row on that page claims it. The game's
        // own rows are read straight out of the table, so this sees vanilla
        // apps and mod apps alike. <paramref name="ignoreSlot"/> is the row
        // asking, which must not count itself as the thing in its own way.
        private static int FindFreePosition(int page, int ignoreSlot = -1)
        {
            bool[] taken = TakenPositions(page, ignoreSlot);

            for (int pos = 0; pos < taken.Length; pos++)
            {
                if (!taken[pos])
                    return pos;
            }
            return -1;
        }

        // Rows the game puts on the home screen that a mod may take the cell
        // of, worst first. Row 10 is the second Settings icon - the phone
        // carries two, row 20 being the other - so it is the one cell on a
        // full page that costs the player nothing. The rest are ordered by how
        // little they are missed; Contacts (0), Messages (1) and Camera (3)
        // are not on the list at all, because a phone without them is broken.
        private static readonly int[] EvictionOrder = { 10, 17, 4, 2, 7, 20 };

        // The alpha the grid draws an icon at. The movie takes it as a
        // percentage and defaults to 100 when the slot leaves it out; the
        // phone passes 255 for a normal icon and 42 for one it wants greyed
        // out (a locked Trackify, say). 255 is out of range for a percentage
        // and simply clamps to fully opaque, but it is what the game sends,
        // so it is what a mod's icon sends too.
        private const int AppIconOpaque = 255;

        // The cell of the least valuable game app on the page, or -1 when the
        // page holds nothing this is willing to displace. The row it belongs
        // to is not touched here - it is simply out-ranked, because the grid
        // draws whichever row on a cell has the LOWER index and every row a
        // mod gets (18, 19, 22...) is higher. So the game app is hidden
        // explicitly, and put back by the controller's next rebuild if the
        // mod ever gives the cell up.
        private static int FindReplaceablePosition(int page, int slot)
        {
            foreach (int victim in EvictionOrder)
            {
                int slotPage = GlobalVariable
                    .Get(GtaMemory.AppSlotField(victim, GtaMemory.AppSlotPageOffset))
                    .Read<int>();

                if (slotPage != page)
                    continue;

                int position = GlobalVariable
                    .Get(GtaMemory.AppSlotField(victim, GtaMemory.AppSlotPositionOffset))
                    .Read<int>();

                if (position < 0 || position >= GtaMemory.AppGridPositions)
                    continue;

                GlobalVariable.Get(GtaMemory.AppSlotField(victim, GtaMemory.AppSlotPositionOffset))
                    .Write<int>(GtaMemory.AppPositionHidden);

                return position;
            }

            return -1;
        }

        private static bool IsPositionFree(int page, int position, int ignoreSlot)
        {
            if (position < 0 || position >= GtaMemory.AppGridPositions)
                return false;

            return !TakenPositions(page, ignoreSlot)[position];
        }

        private static bool[] TakenPositions(int page, int ignoreSlot)
        {
            var taken = new bool[GtaMemory.AppGridPositions];

            for (int slot = 0; slot < GtaMemory.AppSlotCount; slot++)
            {
                if (slot == ignoreSlot)
                    continue;

                int slotPage = GlobalVariable
                    .Get(GtaMemory.AppSlotField(slot, GtaMemory.AppSlotPageOffset))
                    .Read<int>();

                if (slotPage != page)
                    continue;

                int pos = GlobalVariable
                    .Get(GtaMemory.AppSlotField(slot, GtaMemory.AppSlotPositionOffset))
                    .Read<int>();

                if (pos >= 0 && pos < GtaMemory.AppGridPositions)
                    taken[pos] = true;
            }

            return taken;
        }
    }

    /// <summary>
    /// One application registered with <see cref="appHome"/>: its icon on the
    /// home screen, and either the bare "it was pressed" event or a
    /// <see cref="PhoneMenu"/> screen the framework draws.
    /// </summary>
    public class PhoneApp
    {
        // What the icon's row points its "script to launch" field at. The
        // phone requests this by name; nothing by this name exists, so nothing
        // ever starts, which is exactly what we want - appHome takes the
        // screen over instead. The name only has to be unique enough not to
        // collide with a real script and short enough for a TEXT_LABEL_15.
        private const string DecoyScript = "ifruit_jb_app";

        // joaat of the decoy, computed once. The row is rewritten whenever the
        // controller takes it back, so this is read on frames where nothing
        // has changed and is not worth a native call each time.
        private static int _decoyScriptHash;

        private string _name;
        private bool _justOpenedFlag;

        private static int DecoyScriptHash
        {
            get
            {
                if (_decoyScriptHash == 0)
                {
                    _decoyScriptHash = unchecked(
                        (int)Function.Call<uint>(Hash.GET_HASH_KEY, DecoyScript));
                }
                return _decoyScriptHash;
            }
        }

        internal PhoneApp(int slot, string nameLabel, string name, int icon,
                          int position, int page, bool withMenu)
        {
            Slot = slot;
            NameLabel = nameLabel;
            _name = name;
            Icon = icon;
            Position = position;
            PositionIsFixed = position >= 0;
            PageIsFixed = page != 0;
            Page = PageIsFixed ? page : 1;

            if (withMenu)
                Menu = new PhoneMenu(name);
        }

        /// <summary>The app table row this app occupies.</summary>
        public int Slot { get; }

        /// <summary>The GXT label whose text this app's name is written into.</summary>
        internal string NameLabel { get; }

        /// <summary>The app's name, as shown above the highlighted icon.</summary>
        public string Name => _name;

        /// <summary>The app's icon id, from <see cref="PhoneIcon"/>.</summary>
        public int Icon { get; private set; }

        /// <summary>
        /// The home-screen cell, 0-8, or -1 while the app is still waiting for
        /// <see cref="appHome.Update"/> to hand it a free one.
        /// </summary>
        public int Position { get; private set; }

        /// <summary>The home-screen page, 1 or 2.</summary>
        public int Page { get; private set; }

        // Set when the mod named a cell rather than leaving the choice to
        // appHome. A fixed cell is never silently moved, even if a game app
        // ends up sharing it - the lower row index wins the draw, and that is
        // the mod's problem to see and fix, not appHome's to paper over.
        internal bool PositionIsFixed { get; private set; }

        // Set when the mod named a page.
        internal bool PageIsFixed { get; private set; }

        /// <summary>
        /// Whether this app may take a cell from one of the game's own icons
        /// when the home screen is full, which in single player it always is.
        /// It is <c>false</c> by default: an icon quietly pushing Trackify or
        /// the Internet off the player's phone is not something a mod should
        /// do without saying so. Set it right after registering. The icon
        /// displaced is the least useful one on the page - the phone's second
        /// Settings entry first - and the game puts it back the next time it
        /// rebuilds the table if this app has gone.
        /// </summary>
        public bool MayReplaceGameApp { get; set; }

        /// <summary>
        /// The screen this app shows, or <c>null</c> for an app registered
        /// with <see cref="appHome.RegisterIcon"/>, which draws nothing.
        /// </summary>
        public PhoneMenu Menu { get; }

        /// <summary>
        /// For an icon-only app: whether the phone should stay open after the
        /// icon is pressed. It is <c>false</c> by default, so the phone goes
        /// back to the home screen and the mod can do its own thing. Set it
        /// <c>true</c> in the frame the press is handled to keep the phone up -
        /// then close it yourself, or set <see cref="Close"/>'s
        /// <see cref="WantsClose"/>. Ignored for an app with a menu.
        /// </summary>
        public bool KeepPhoneOpen { get; set; }

        /// <summary><c>true</c> while this app owns the phone screen.</summary>
        public bool IsOpen { get; private set; }

        internal bool WantsClose { get; private set; }

        /// <summary>
        /// <c>true</c> for one frame, in the frame the player pressed this
        /// app's icon. Read it once per frame - it clears itself.
        /// </summary>
        public bool JustOpened()
        {
            if (!_justOpenedFlag)
                return false;

            _justOpenedFlag = false;
            return true;
        }

        /// <summary>
        /// Asks for this app's screen to be handed back to the phone. The
        /// close happens on the next <see cref="appHome.Update"/>.
        /// </summary>
        public void RequestClose()
        {
            WantsClose = true;
        }

        /// <summary>
        /// Renames the app. The name is pushed to the phone as literal text,
        /// so it is not limited by the borrowed label's length.
        /// </summary>
        public bool Rename(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            _name = name;

            if (Menu != null)
                Menu.Header = name;

            // The borrowed label is still the row's name field, and the game
            // reads it whenever it rebuilds the grid itself, so keep it in
            // step where it fits. A name too long for the donor is not a
            // failure any more: what the player sees is pushed as literal
            // text, and this only decides what a rebuild would fall back to.
            GxtInject.Overwrite(NameLabel, name);

            // Force the tile to be repainted with the new name.
            DrawnPosition = -1;
            return true;
        }

        /// <summary>Moves the icon to another cell, and optionally page.</summary>
        public void MoveTo(int position, int page = 0)
        {
            if (position < 0 || position >= GtaMemory.AppGridPositions)
                throw new ArgumentOutOfRangeException(nameof(position));

            if (page != 0 && page != 1 && page != 2)
                throw new ArgumentOutOfRangeException(nameof(page));

            Position = position;
            PositionIsFixed = true;
            if (page != 0)
            {
                Page = page;
                PageIsFixed = true;
            }

            GlobalVariable.Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotPositionOffset))
                .Write<int>(RowPosition);
            GlobalVariable.Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotPageOffset))
                .Write<int>(Page);
        }

        /// <summary>Changes the home-screen icon.</summary>
        public void SetIcon(int icon)
        {
            if (!PhoneIcon.IsValidForHomeScreen(icon))
                throw new ArgumentOutOfRangeException(nameof(icon),
                    "icon must be one of PhoneIcon.HomeScreenIconList().");

            Icon = icon;
            GlobalVariable.Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotIconOffset))
                .Write<int>(icon);

            // The tile on screen is a snapshot the phone pushed into the movie
            // and will not rebuild by itself, so the new icon has to be sent
            // there too. Forgetting the drawn cell is enough: the next Update
            // sees the grid as stale and repaints it.
            DrawnPosition = -1;
        }

        /// <summary>
        /// Hides or shows the icon without giving the row up. A hidden row
        /// keeps its position for when it comes back.
        /// </summary>
        public void SetVisible(bool visible)
        {
            Visible = visible;
            GlobalVariable.Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotPositionOffset))
                .Write<int>(RowPosition);
        }

        /// <summary>Whether the icon is currently on the home screen.</summary>
        public bool Visible { get; private set; } = true;

        // ------------------------------------------------------------------
        // Internals
        // ------------------------------------------------------------------

        // What the row's position field should hold right now: the chosen
        // cell, or the "not on the home screen" marker while the app is
        // hidden or still waiting for a cell to come free.
        internal int RowPosition =>
            Visible && Position >= 0 ? Position : GtaMemory.AppPositionHidden;

        internal void SetPositionInternal(int position, int page)
        {
            Position = position;
            Page = page;
        }

        // The cell this app was last drawn on, so that hiding it or moving it
        // can take the old cell back out of the grid. -1 once nothing of ours
        // is on screen.
        internal int DrawnPosition { get; set; } = -1;

        // Whether the table still holds the row that was written. Only the
        // fields the phone actually reads are checked, and the position field
        // is the one that matters most: the controller's rebuild hides every
        // row by writing -99 into exactly that field, so an app that should be
        // visible and is not is the signal to write the row again.
        internal bool RowIsIntact()
        {
            if (Position < 0)
                return false;

            int position = GlobalVariable
                .Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotPositionOffset))
                .Read<int>();

            if (position != RowPosition)
                return false;

            int page = GlobalVariable
                .Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotPageOffset))
                .Read<int>();

            if (page != Page)
                return false;

            int hash = GlobalVariable
                .Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotScriptHashOffset))
                .Read<int>();

            return hash == DecoyScriptHash;
        }

        internal void WriteRow()
        {
            GxtInject.Overwrite(NameLabel, _name);

            WriteLabel(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotNameOffset), NameLabel);
            WriteLabel(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotScriptOffset), DecoyScript);

            GlobalVariable.Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotScriptHashOffset))
                .Write<int>(DecoyScriptHash);

            GlobalVariable.Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotIconOffset))
                .Write<int>(Icon);
            GlobalVariable.Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotPageOffset))
                .Write<int>(Page);

            // Position last: it is what makes the row visible, so everything
            // else is already in place by the time the grid can draw it.
            GlobalVariable.Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotPositionOffset))
                .Write<int>(RowPosition);
        }

        internal void ClearRow()
        {
            GlobalVariable.Get(GtaMemory.AppSlotField(Slot, GtaMemory.AppSlotPositionOffset))
                .Write<int>(GtaMemory.AppPositionHidden);
        }

        internal void Open()
        {
            IsOpen = true;
            WantsClose = false;
            KeepPhoneOpen = false;
            _justOpenedFlag = true;

            Menu?.Open();
        }

        internal void Tick()
        {
            if (Menu == null)
                return;

            Menu.Tick();

            if (Menu.WantsClose)
                WantsClose = true;
        }

        internal void Close()
        {
            IsOpen = false;
            WantsClose = false;
            Menu?.Close();
        }

        // A TEXT_LABEL_15 in the table: 16 bytes, four global words.
        private static void WriteLabel(int global, string text)
        {
            byte[] bytes = new byte[GtaMemory.AppSlotLabelCapacity];
            int length = System.Text.Encoding.ASCII.GetBytes(
                text ?? "", 0,
                Math.Min((text ?? "").Length, GtaMemory.AppSlotLabelCapacity - 1),
                bytes, 0);
            bytes[length] = 0;

            for (int word = 0; word < GtaMemory.AppSlotLabelCapacity / 4; word++)
            {
                int value = bytes[word * 4]
                          | (bytes[word * 4 + 1] << 8)
                          | (bytes[word * 4 + 2] << 16)
                          | (bytes[word * 4 + 3] << 24);

                GlobalVariable.Get(global + word).Write<int>(value);
            }
        }
    }
}
