using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace iFruitJailbreak
{
    /// <summary>
    /// One row of a <see cref="PhoneMenu"/>: a line of text, an optional icon
    /// down the left, and whatever the mod wants to hang off it.
    /// </summary>
    public class PhoneMenuItem
    {
        /// <summary>Creates a row.</summary>
        /// <param name="text">The row's text. Shown as typed.</param>
        /// <param name="icon">An icon id from <see cref="PhoneIcon"/>, or 0
        /// for a row with no icon (the text then starts at the left edge).</param>
        public PhoneMenuItem(string text, int icon = 0)
        {
            if (icon != 0 && !PhoneIcon.IsValid(icon))
                throw new ArgumentOutOfRangeException(nameof(icon),
                    "icon must be a PhoneIcon id, or 0 for none.");

            Text = text ?? "";
            Icon = icon;
        }

        /// <summary>The row's text.</summary>
        public string Text { get; set; }

        /// <summary>The row's icon, or 0 for none.</summary>
        public int Icon { get; set; }

        /// <summary>
        /// Whether the row can be picked. A disabled row is still drawn and
        /// still scrolled past, but selecting it does nothing.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Anything the mod wants to keep with the row.</summary>
        public object Tag { get; set; }
    }

    /// <summary>
    /// A screen of the mod's own, drawn on the phone with the phone's own
    /// Scaleform movie.
    ///
    /// The movie has no way to show a layout that is not already in it, so
    /// this uses the one general-purpose list it does have - the one the
    /// settings app is built from: a scrolling column of rows, each an icon
    /// and a line of text, five visible at a time, with a header above and
    /// three soft keys below. Everything about a row's content is the mod's;
    /// the movie handles the scrollbar and the highlight artwork.
    ///
    /// The mod does not have to touch any of this. Fill it with
    /// <see cref="AddItem(string, int)"/>, then read
    /// <see cref="JustSelected()"/> once a frame - <see cref="appHome"/> does
    /// the drawing, the up/down navigation and the Back key.
    /// </summary>
    public class PhoneMenu
    {
        private readonly List<PhoneMenuItem> _items = new List<PhoneMenuItem>();

        private int _selected;
        private bool _needsRedraw = true;
        private bool _justSelectedFlag;
        private int _justSelectedIndex = -1;
        private bool _justBackedOutFlag;

        private int _positiveKey = SoftKey.Select;
        private int _middleKey = SoftKey.Blank;
        private int _negativeKey = SoftKey.Back;

        internal PhoneMenu(string header)
        {
            Header = header ?? "";
        }

        /// <summary>
        /// The title across the top of the screen. It defaults to the app's
        /// name and can be changed at any time.
        /// </summary>
        public string Header { get; set; }

        /// <summary>
        /// Whether backing out of the screen closes the app. It is
        /// <c>true</c> by default, which is how every stock app behaves. Set
        /// it <c>false</c> to handle Back yourself with
        /// <see cref="JustBackedOut"/> - for a menu with sub-screens, where
        /// Back should go up one level instead of leaving.
        /// </summary>
        public bool CloseOnBack { get; set; } = true;

        /// <summary>The rows, in the order they are drawn.</summary>
        public IReadOnlyList<PhoneMenuItem> Items => _items;

        /// <summary>The highlighted row, or -1 when the menu is empty.</summary>
        public int SelectedIndex
        {
            get { return _items.Count == 0 ? -1 : _selected; }
            set
            {
                if (_items.Count == 0)
                    return;

                int clamped = Math.Max(0, Math.Min(value, _items.Count - 1));
                if (clamped == _selected)
                    return;

                _selected = clamped;
                _needsRedraw = true;
            }
        }

        /// <summary>The highlighted row itself, or <c>null</c>.</summary>
        public PhoneMenuItem SelectedItem =>
            _items.Count == 0 ? null : _items[_selected];

        internal bool WantsClose { get; private set; }

        /// <summary>Appends a row and returns it.</summary>
        public PhoneMenuItem AddItem(string text, int icon = 0)
        {
            var item = new PhoneMenuItem(text, icon);
            AddItem(item);
            return item;
        }

        /// <summary>Appends a row.</summary>
        public PhoneMenu AddItem(PhoneMenuItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            _items.Add(item);
            _needsRedraw = true;
            return this;
        }

        /// <summary>Removes a row.</summary>
        public void RemoveItem(PhoneMenuItem item)
        {
            if (!_items.Remove(item))
                return;

            if (_selected >= _items.Count)
                _selected = Math.Max(0, _items.Count - 1);

            _needsRedraw = true;
        }

        /// <summary>Empties the menu.</summary>
        public void Clear()
        {
            _items.Clear();
            _selected = 0;
            _needsRedraw = true;
        }

        /// <summary>
        /// Redraws the screen on the next frame. Call it after changing a
        /// row's text or icon in place - adding and removing rows already
        /// does it.
        /// </summary>
        public void Refresh()
        {
            _needsRedraw = true;
        }

        /// <summary>
        /// Sets one of the three soft keys along the bottom.
        /// </summary>
        /// <param name="button">1 = left/positive, 2 = middle, 3 = right/negative.</param>
        /// <param name="label">A label id from <see cref="SoftKey"/>.</param>
        public void SetSoftKey(int button, int label)
        {
            if (button < 1 || button > 3)
                throw new ArgumentOutOfRangeException(nameof(button), "button must be 1, 2 or 3.");

            if (!SoftKey.IsValid(label))
                throw new ArgumentOutOfRangeException(nameof(label));

            switch (button)
            {
                case 1: _positiveKey = label; break;
                case 2: _middleKey = label; break;
                default: _negativeKey = label; break;
            }

            _needsRedraw = true;
        }

        /// <summary>
        /// <c>true</c> for one frame, when the player picks a row. Read it
        /// once per frame - it clears itself. Use
        /// <see cref="SelectedIndex"/> or <see cref="SelectedItem"/> for
        /// which row it was.
        /// </summary>
        public bool JustSelected()
        {
            if (!_justSelectedFlag)
                return false;

            _justSelectedFlag = false;
            return true;
        }

        /// <summary>
        /// <c>true</c> for one frame, when the player picks a row, with the
        /// row's index.
        /// </summary>
        public bool JustSelected(out int index)
        {
            index = _justSelectedIndex;
            return JustSelected();
        }

        /// <summary>
        /// <c>true</c> for one frame, when the player presses Back. With
        /// <see cref="CloseOnBack"/> left on this is followed by the app
        /// closing anyway; turn it off to handle Back yourself.
        /// </summary>
        public bool JustBackedOut()
        {
            if (!_justBackedOutFlag)
                return false;

            _justBackedOutFlag = false;
            return true;
        }

        // ------------------------------------------------------------------
        // Internals - driven by appHome
        // ------------------------------------------------------------------

        internal void Open()
        {
            WantsClose = false;
            _needsRedraw = true;
            _justSelectedFlag = false;
            _justBackedOutFlag = false;

            if (_selected >= _items.Count)
                _selected = 0;
        }

        internal void Close()
        {
            WantsClose = false;
        }

        internal void Tick()
        {
            ReadInput();

            if (_needsRedraw)
            {
                Draw();
                _needsRedraw = false;
            }
        }

        // The phone disables the frontend controls it draws over, so every
        // press has to be read in its disabled form too - the same reason
        // appIncomingCall reads answer and decline that way.
        private void ReadInput()
        {
            if (JustPressed(Control.PhoneUp))
                Move(-1);
            else if (JustPressed(Control.PhoneDown))
                Move(1);

            if (JustPressed(Control.PhoneSelect))
            {
                PhoneMenuItem item = SelectedItem;
                if (item != null && item.Enabled)
                {
                    _justSelectedFlag = true;
                    _justSelectedIndex = _selected;
                    Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "SELECT", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
                }
            }

            if (JustPressed(Control.PhoneCancel))
            {
                _justBackedOutFlag = true;
                Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "BACK", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);

                if (CloseOnBack)
                    WantsClose = true;
            }
        }

        private static bool JustPressed(Control control)
        {
            return Game.IsControlJustPressed(control) ||
                   Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)control);
        }

        private void Move(int delta)
        {
            if (_items.Count == 0)
                return;

            int next = _selected + delta;

            // The stock lists do not wrap, and neither does this.
            if (next < 0 || next >= _items.Count)
                return;

            _selected = next;
            _needsRedraw = true;

            Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "NAV_UP_DOWN", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
        }

        // One full repaint: clear the view's data, write every row, then show
        // it with the highlight where we want it. DISPLAY_VIEW's second
        // parameter is the row to highlight, which is how the movie is told
        // about a selection change - it also scrolls to bring it into sight.
        private void Draw()
        {
            int scaleform = GlobalVariable.Get(GtaMemory.PhoneScaleformHandleGlobal).Read<int>();
            if (scaleform == 0)
                return;

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT_EMPTY");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, GtaMemory.PhoneViewSettings);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            for (int row = 0; row < _items.Count; row++)
            {
                PhoneMenuItem item = _items[row];

                Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_DATA_SLOT");
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, GtaMemory.PhoneViewSettings);
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, row);
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, item.Icon);
                PushText(item.Text);
                Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
            }

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "DISPLAY_VIEW");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, GtaMemory.PhoneViewSettings);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, _items.Count == 0 ? 0 : _selected);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_HEADER");
            PushText(Header);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            DrawSoftKey(scaleform, 1, _positiveKey);
            DrawSoftKey(scaleform, 2, _middleKey);
            DrawSoftKey(scaleform, 3, _negativeKey);
        }

        private static void DrawSoftKey(int scaleform, int button, int label)
        {
            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, scaleform, "SET_SOFT_KEYS");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, button);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, label == SoftKey.Blank ? 0 : 1);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, label);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        }

        // Free text into a scaleform string. CELL_2000 is the phone's own
        // "just print what you are given" label, the one every module here
        // already uses to get literal text onto the screen.
        private static void PushText(string text)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "CELL_2000");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text ?? "");
            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
        }
    }
}
