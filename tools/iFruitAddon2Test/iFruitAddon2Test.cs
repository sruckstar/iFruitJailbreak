using System;
using System.Drawing;
using System.Windows.Forms;
using GTA;
using Screen = GTA.UI.Screen;
using iFruitAddon2;

/// <summary>
/// An iFruitAddon2 mod in miniature, for testing the iFruit Jailbreak
/// compatibility layer in game. Uses the phone-customisation calls the layer
/// only stubs (wallpaper, soft keys, header) on purpose - every frame, as the
/// original's documentation asks - next to contacts of every kind.
///
/// Contacts (call them from the phone book):
///   IFA2 Instant     DialTimeout 0     answers at once, closes after 3 s
///   IFA2 Delayed     DialTimeout 4000  answers after 4 s, closes after 5 s
///   IFA2 Busy        Active = false    rings 3 s, then BUSY
///   IFA2 Bold        Bold = true       answers after 2 s, closes at once
///   IFA2 Long Name For Testing ...     answers after 1 s, redraws the call
///                                      screen via DisplayCallUI, closes after 4 s
///   (empty name)                       must be skipped (see the log)
///
/// Keys:
///   F5   add / remove the "IFA2 Dynamic" contact
///   F6   pause / resume Update()  (contacts leave after 3 s, return on resume)
///   F7   contact.Call() on "IFA2 Delayed"  (not supported: only a log line)
///   F8   EndCall() on every contact        (cancels a call still ringing)
///   F9   status
///   F10  toggle "IFA2 Busy" Active, and rename "IFA2 Instant"
/// </summary>
public class iFruitAddon2Test : Script
{
    private readonly CustomiFruit _iFruit;
    private readonly iFruitContact _instant;
    private readonly iFruitContact _delayed;
    private readonly iFruitContact _busy;
    private readonly iFruitContact _bold;
    private readonly iFruitContact _longName;
    private iFruitContact _dynamic;
    private bool _paused;
    private bool _renamed;
    private int _answeredCount;

    public iFruitAddon2Test()
    {
        _iFruit = new CustomiFruit();

        // --- Stubs: must be swallowed without effect or exception ---
#pragma warning disable 618
        _iFruit.SetWallpaper(Wallpaper.Orange8Bit);      // obsolete overload (Wallpaper)
        _iFruit.SetWallpaper(ContactIcon.Lester);        // obsolete overload (ContactIcon)
#pragma warning restore 618
        _iFruit.SetWallpaper((PhoneImage)Wallpaper.BlueAngles);
        _iFruit.SetWallpaper("prop_screen_dctl");

        _iFruit.LeftButtonColor = Color.LimeGreen;
        _iFruit.CenterButtonColor = Color.Orange;
        _iFruit.RightButtonColor = Color.Purple;
        _iFruit.LeftButtonIcon = SoftKeyIcon.Police;
        _iFruit.CenterButtonIcon = SoftKeyIcon.Fire;
        _iFruit.RightButtonIcon = SoftKeyIcon.Website;

        // --- Contacts ---
        _instant = Add(new iFruitContact("IFA2 Instant") { DialTimeout = 0, Icon = ContactIcon.Lester }, 3000);
        _delayed = Add(new iFruitContact("IFA2 Delayed") { DialTimeout = 4000, Icon = ContactIcon.Martin }, 5000);
        _busy = Add(new iFruitContact("IFA2 Busy") { DialTimeout = 3000, Active = false, Icon = ContactIcon.Blocked }, 0);
        _bold = Add(new iFruitContact("IFA2 Bold") { DialTimeout = 2000, Bold = true, Icon = ContactIcon.Franklin }, 0);

        _longName = new iFruitContact("IFA2 Long Name For Testing Truncation") { DialTimeout = 1000, Icon = ContactIcon.Chef };
        _longName.Answered += contact =>
        {
            OnAnswered(contact);
            iFruitContactCollection.DisplayCallUI(_iFruit.Handle, contact.Name + " (DisplayCallUI)", "CELL_219", "CHAR_CHEF");
            _iFruit.Close(4000);
        };
        _iFruit.Contacts.Add(_longName);

        _iFruit.Contacts.Add(new iFruitContact(""));     // must be skipped, not crash

        Tick += OnTick;
        KeyDown += OnKeyDown;
    }

    private iFruitContact Add(iFruitContact contact, int closeAfterMs)
    {
        contact.Answered += c =>
        {
            OnAnswered(c);
            _iFruit.Close(closeAfterMs);
        };
        _iFruit.Contacts.Add(contact);
        return contact;
    }

    private void OnAnswered(iFruitContact contact)
    {
        _answeredCount++;
        Screen.ShowSubtitle("~g~Answered:~s~ " + contact.Name + " (slot " + contact.Index + ")", 4000);
    }

    private void OnTick(object sender, EventArgs e)
    {
        // The original wants these every frame; the layer ignores them.
        _iFruit.SetTextHeader("iFruitAddon2 test");
        _iFruit.SetSoftKeyIcon(1, SoftKeyIcon.Police);
        _iFruit.SetSoftKeyColor(2, Color.Orange);

        if (!_paused)
            _iFruit.Update();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.F5:
                if (_dynamic == null)
                {
                    _dynamic = Add(new iFruitContact("IFA2 Dynamic") { DialTimeout = 1500, Icon = ContactIcon.Ron }, 2000);
                    Screen.ShowSubtitle("Dynamic contact ~g~added", 3000);
                }
                else
                {
                    _iFruit.Contacts.Remove(_dynamic);
                    _dynamic = null;
                    Screen.ShowSubtitle("Dynamic contact ~r~removed", 3000);
                }
                break;

            case Keys.F6:
                _paused = !_paused;
                Screen.ShowSubtitle(_paused
                    ? "Update() ~r~paused~s~ - contacts should leave within 3 s"
                    : "Update() ~g~resumed~s~ - contacts should come back", 4000);
                break;

            case Keys.F7:
                _delayed.Call();
                Screen.ShowSubtitle("Call() on IFA2 Delayed - expect only a log line", 3000);
                break;

            case Keys.F8:
                foreach (iFruitContact contact in _iFruit.Contacts)
                    contact.EndCall();
                Screen.ShowSubtitle("EndCall() on all contacts", 3000);
                break;

            case Keys.F9:
                Screen.ShowSubtitle(
                    "Handle " + _iFruit.Handle +
                    " | contacts " + _iFruit.Contacts.Count +
                    " | answered " + _answeredCount +
                    " | slots " + _instant.Index + "/" + _delayed.Index + "/" + _busy.Index + "/" +
                    _bold.Index + "/" + _longName.Index +
                    (_paused ? " | ~r~PAUSED" : ""), 6000);
                break;

            case Keys.F10:
                _busy.Active = !_busy.Active;
                _renamed = !_renamed;
                _instant.Name = _renamed ? "IFA2 Renamed" : "IFA2 Instant";
                Screen.ShowSubtitle("IFA2 Busy is now " + (_busy.Active ? "~g~available" : "~r~busy") +
                                    "~s~, instant contact renamed to " + _instant.Name, 4000);
                break;
        }
    }
}
