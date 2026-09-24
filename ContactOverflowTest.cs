using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GTA;
using iFruitJailbreak;

namespace iFruitContactOverflowTest
{
    /// <summary>
    /// In-game test for virtual contacts: fills the char-sheet pool and keeps
    /// going, so the rest are drawn below the game's own contacts.
    ///
    /// F5  - add 20 contacts (the pool holds ~55, so press it three times)
    /// F6  - remove the newest contact
    /// F7  - status: how many real / virtual contacts are registered
    /// F8  - make the newest virtual contact ring the player
    /// F9  - toggle BUSY on the newest virtual contact
    /// </summary>
    public class ContactOverflowTest : Script
    {
        private readonly List<int> _contacts = new List<int>();
        private int _added;

        public ContactOverflowTest()
        {
            Tick += OnTick;
            KeyDown += OnKeyDown;
            Interval = 0;
        }

        private void OnTick(object sender, EventArgs e)
        {
            appContacts.Update();
            appIncomingCall.Update();

            foreach (int contact in _contacts)
            {
                if (appContacts.JustConnected(contact) || appIncomingCall.JustAnswered(contact))
                {
                    GTA.UI.Screen.ShowSubtitle("Connected: " + appContacts.GetContactName(contact) +
                        (appContacts.IsVirtualContact(contact) ? " (virtual)" : " (slot " + contact + ")"), 4000);
                }
            }
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.F5:
                    for (int i = 0; i < 20; i++)
                    {
                        _added++;
                        _contacts.Add(appContacts.AddContact("Test " + _added.ToString("D3"), ContactIcon.Default));
                    }
                    ShowStatus();
                    break;

                case Keys.F6:
                    if (_contacts.Count > 0)
                    {
                        int last = _contacts[_contacts.Count - 1];
                        _contacts.RemoveAt(_contacts.Count - 1);
                        appContacts.RemoveContact(last);
                    }
                    ShowStatus();
                    break;

                case Keys.F7:
                    ShowStatus();
                    break;

                case Keys.F8:
                    int caller = NewestVirtual();
                    if (caller < 0)
                        GTA.UI.Screen.ShowSubtitle("No virtual contact yet - press F5 until the pool is full", 3000);
                    else
                        GTA.UI.Screen.ShowSubtitle("StartCall(" + appContacts.GetContactName(caller) + ") = " +
                            appIncomingCall.StartCall(caller), 3000);
                    break;

                case Keys.F9:
                    int busy = NewestVirtual();
                    if (busy >= 0)
                    {
                        appContacts.SetBusy(busy, true);
                        GTA.UI.Screen.ShowSubtitle(appContacts.GetContactName(busy) + " is now BUSY", 3000);
                    }
                    break;
            }
        }

        private int NewestVirtual()
        {
            for (int i = _contacts.Count - 1; i >= 0; i--)
            {
                if (appContacts.IsVirtualContact(_contacts[i]))
                    return _contacts[i];
            }
            return -1;
        }

        private void ShowStatus()
        {
            int virtualCount = 0;
            foreach (int contact in _contacts)
            {
                if (appContacts.IsVirtualContact(contact))
                    virtualCount++;
            }

            GTA.UI.Screen.ShowSubtitle("Contacts: " + _contacts.Count + " (" + (_contacts.Count - virtualCount) +
                " in slots, " + virtualCount + " virtual)", 4000);
        }
    }
}
