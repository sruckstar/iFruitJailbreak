using System;
using System.Windows.Forms;
using GTA;
using GTA.Native;
using iFruitJailbreak;

namespace iFruitAppTest
{
    /// <summary>
    /// In-game test for appHome: registers one icon-only app and one app with
    /// a real screen, and reports every event it can see on screen.
    ///
    /// F7  - registration status / diagnostics
    /// F8  - hide / show the Panic icon
    /// Both icons appear on the phone's home screen.
    /// </summary>
    public class AppTest : Script
    {
        private bool _tried;
        private string _status = "not registered yet";

        private PhoneApp _panic;
        private PhoneApp _bank;
        private PhoneMenuItem _balanceRow;
        private PhoneMenuItem _toggleRow;

        private int _balance = 1250000;
        private bool _flag;
        private bool _panicVisible = true;

        public AppTest()
        {
            Tick += OnTick;
            KeyDown += OnKeyDown;
            Aborted += (s, e) => appHome.Shutdown();

            Interval = 0;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!_tried)
            {
                _tried = true;
                Register();
            }

            appHome.Update();

            // --- variant 1: icon only ---------------------------------------
            if (_panic != null && _panic.JustOpened())
            {
                _flag = !_flag;
                GTA.UI.Screen.ShowSubtitle(
                    "~y~PANIC~s~ icon pressed. Toggle is now " +
                    (_flag ? "~g~ON" : "~r~OFF"), 4000);
            }

            // --- variant 2: a real app --------------------------------------
            if (_bank == null)
                return;

            if (_bank.Menu.JustBackedOut())
                GTA.UI.Screen.ShowSubtitle("Bank: back pressed.", 2000);

            int row;
            if (!_bank.Menu.JustSelected(out row))
                return;

            switch (row)
            {
                case 0:
                    GTA.UI.Screen.ShowSubtitle(
                        "Balance: ~g~$" + _balance.ToString("N0"), 4000);
                    break;

                case 1:
                    if (_balance >= 10000)
                    {
                        _balance -= 10000;
                        Game.Player.Money += 10000;

                        _balanceRow.Text = "Balance: $" + _balance.ToString("N0");
                        _bank.Menu.Refresh();

                        GTA.UI.Screen.ShowSubtitle("~g~$10,000~s~ withdrawn.", 3000);
                    }
                    else
                    {
                        GTA.UI.Screen.ShowSubtitle("~r~Insufficient funds.", 3000);
                    }
                    break;

                case 2:
                    // A row that changes its own text and icon in place.
                    _flag = !_flag;
                    _toggleRow.Text = "Toggle: " + (_flag ? "ON" : "OFF");
                    _toggleRow.Icon = _flag ? PhoneIcon.VibrateOn : PhoneIcon.VibrateOff;
                    _bank.Menu.Refresh();
                    break;

                case 3:
                    GTA.UI.Screen.ShowSubtitle("A disabled row should never fire.", 3000);
                    break;

                case 4:
                    GTA.UI.Screen.ShowSubtitle("Closing the app from script.", 3000);
                    _bank.RequestClose();
                    break;
            }
        }

        private void Register()
        {
            try
            {
                if (!appHome.Supported)
                {
                    _status = "appHome.Supported == FALSE (no app indices for this version)";
                    Notify("~r~iFruit AppTest: " + _status);
                    return;
                }

                // Single player fills all nine home-screen cells, so without
                // this both icons would register fine and never be seen.
                _panic = appHome.RegisterIcon("Panic", PhoneIcon.Sniper);
                if (_panic != null)
                    _panic.MayReplaceGameApp = true;

                _bank = appHome.RegisterApp("Maze Bank", PhoneIcon.Save);
                if (_bank != null)
                    _bank.MayReplaceGameApp = true;

                if (_bank != null)
                {
                    _balanceRow = _bank.Menu.AddItem(
                        "Balance: $" + _balance.ToString("N0"), PhoneIcon.Bawsaq);
                    _bank.Menu.AddItem("Withdraw $10,000", PhoneIcon.Attachment);
                    _toggleRow = _bank.Menu.AddItem("Toggle: OFF", PhoneIcon.VibrateOff);

                    // Row with no icon, and deliberately not selectable.
                    PhoneMenuItem disabled = _bank.Menu.AddItem("Disabled row");
                    disabled.Enabled = false;

                    // Sixth row proves the list scrolls (only five fit).
                    _bank.Menu.AddItem("Close this app", PhoneIcon.Ticked);
                    _bank.Menu.AddItem("Extra row (scroll test)", PhoneIcon.Checklist);
                }

                _status = "registered: panic=" + Describe(_panic) +
                          "  bank=" + Describe(_bank);
                Notify("~g~iFruit AppTest ready.~s~ " + _status);
            }
            catch (Exception ex)
            {
                _status = "EXCEPTION: " + ex.Message;
                Notify("~r~iFruit AppTest failed: " + ex.Message);
            }
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F7)
            {
                Notify("~b~AppTest:~s~ " + _status);
                Notify("live: panic=" + Describe(_panic) + "  bank=" + Describe(_bank));
                Notify("Supported=" + appHome.Supported +
                       " open=" + (appHome.OpenApp == null ? "none" : appHome.OpenApp.Slot.ToString()));
                Notify(appHome.DescribeGrid(1));
                Notify(appHome.DescribeGrid(2));
            }
            else if (e.KeyCode == Keys.F8 && _panic != null)
            {
                _panicVisible = !_panicVisible;
                _panic.SetVisible(_panicVisible);
                Notify("Panic icon " + (_panicVisible ? "shown" : "hidden") +
                       " (reopen the phone to see it)");
            }
        }

        private static string Describe(PhoneApp app)
        {
            return app == null
                ? "NULL"
                : "slot " + app.Slot + " pos " + app.Position + " page " + app.Page +
                  (app.Visible ? "" : " (hidden)");
        }

        private static void Notify(string text)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_THEFEED_POST, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text);
            Function.Call(Hash.END_TEXT_COMMAND_THEFEED_POST_TICKER, false, true);
        }
    }
}
