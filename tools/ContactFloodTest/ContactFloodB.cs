using System;
using System.Collections.Generic;
using GTA;
using iFruitJailbreak;

namespace iFruitContactFloodTest
{
    /// <summary>
    /// Load test for virtual contacts, part B: adds 100 contacts ("Bravo 001"
    /// .. "Bravo 100") once the game has loaded. Together with part A that is
    /// 200 contacts from two scripts sharing one appContacts, far past the
    /// ~55 char-sheet slots. Reports every connected call on screen.
    /// </summary>
    public class ContactFloodB : Script
    {
        private const string Prefix = "Bravo";
        private const string Icon = ContactIcon.Franklin;

        private readonly List<int> _contacts = new List<int>();
        private bool _added;

        public ContactFloodB()
        {
            Tick += OnTick;
            Aborted += (s, e) => { foreach (int c in _contacts) appContacts.RemoveContact(c); };
            Interval = 0;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!_added)
            {
                if (Game.IsLoading || !Game.Player.Character.Exists())
                    return;

                _added = true;
                int virtualCount = 0;
                string error = null;

                for (int i = 1; i <= 100; i++)
                {
                    try
                    {
                        int contact = appContacts.AddContact(Prefix + " " + i.ToString("D3"), Icon);
                        _contacts.Add(contact);
                        if (appContacts.IsVirtualContact(contact))
                            virtualCount++;
                    }
                    catch (Exception ex)
                    {
                        error = ex.Message;
                        break;
                    }
                }

                GTA.UI.Screen.ShowSubtitle(Prefix + ": " + _contacts.Count + " contacts, " +
                    (_contacts.Count - virtualCount) + " in slots, " + virtualCount + " virtual" +
                    (error != null ? "~n~~r~" + error : ""), 8000);
            }

            appContacts.Update();

            foreach (int contact in _contacts)
            {
                if (appContacts.JustConnected(contact))
                {
                    GTA.UI.Screen.ShowSubtitle("Connected: " + appContacts.GetContactName(contact) +
                        (appContacts.IsVirtualContact(contact) ? " (virtual)" : " (slot " + contact + ")"), 4000);
                }
            }
        }
    }
}
