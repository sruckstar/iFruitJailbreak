using GTA;
using System;
using iFruitJailbreak;

namespace iFruitAddon
{
    /// <summary>
    /// Shows both ways a mod can put an application on the phone.
    ///
    /// Drop this next to your other SHVDN scripts. Two new icons appear on the
    /// phone's home screen: one that just fires an event, and one that opens a
    /// real screen of its own.
    /// </summary>
    public class iFruitApps : Script
    {
        private bool _registered;

        // 1. An icon and nothing else. The mod gets told when it is pressed
        //    and does whatever it likes - here, a notification.
        private PhoneApp _panicButton;

        // 2. A real app: an icon that opens a list drawn on the phone.
        private PhoneApp _bank;
        private PhoneMenuItem _balanceRow;

        private int _balance = 1250000;

        public iFruitApps()
        {
            Tick += OnTick;

            // Never leave a row or a rewritten label behind on unload.
            Aborted += (s, e) => appHome.Shutdown();
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!_registered)
            {
                Register();
                _registered = true;
            }

            // Required every frame, like appContacts.Update().
            appHome.Update();

            HandlePanicButton();
            HandleBank();
        }

        private void Register()
        {
            // Nothing works on a game version whose globals database has no
            // app-table indices, so check before registering.
            if (!appHome.Supported)
            {
                GTA.UI.Screen.ShowSubtitle("iFruit: phone apps are not supported on this game version.");
                return;
            }

            // --- Variant 1: icon only -------------------------------------
            _panicButton = appHome.RegisterIcon("Panic", PhoneIcon.Sniper);

            // --- Variant 2: a real app ------------------------------------
            _bank = appHome.RegisterApp("Maze Bank", PhoneIcon.Save);
            if (_bank == null)
                return;

            _balanceRow = _bank.Menu.AddItem(BalanceText(), PhoneIcon.Bawsaq);
            _bank.Menu.AddItem("Withdraw $10,000", PhoneIcon.Attachment);
            _bank.Menu.AddItem("Statement", PhoneIcon.Checklist);
            _bank.Menu.AddItem("Find a branch", PhoneIcon.Location);
        }

        // Variant 1: the press is the whole API. The phone goes back to the
        // home screen by itself, so the mod is free to do anything here.
        private void HandlePanicButton()
        {
            if (_panicButton == null || !_panicButton.JustOpened())
                return;

            GTA.UI.Screen.ShowSubtitle("~r~Panic button pressed!");
        }

        // Variant 2: the framework draws the list, moves the highlight and
        // handles Back. The mod only answers the selection.
        private void HandleBank()
        {
            if (_bank == null)
                return;

            int row;
            if (!_bank.Menu.JustSelected(out row))
                return;

            switch (row)
            {
                case 0:
                    GTA.UI.Screen.ShowSubtitle("Balance: ~g~$" + _balance.ToString("N0"));
                    break;

                case 1:
                    if (_balance >= 10000)
                    {
                        _balance -= 10000;
                        Game.Player.Money += 10000;

                        // The row's text is changed in place, so the menu has
                        // to be told to repaint.
                        _balanceRow.Text = BalanceText();
                        _bank.Menu.Refresh();
                    }
                    else
                    {
                        GTA.UI.Screen.ShowSubtitle("~r~Insufficient funds.");
                    }
                    break;

                case 2:
                    GTA.UI.Screen.ShowSubtitle("No recent transactions.");
                    break;

                case 3:
                    GTA.UI.Screen.ShowSubtitle("Nearest branch: Alta Street.");

                    // Close the app from the mod's side, the way an app that
                    // finished its job would.
                    _bank.RequestClose();
                    break;
            }
        }

        private string BalanceText()
        {
            return "Balance: $" + _balance.ToString("N0");
        }
    }
}
