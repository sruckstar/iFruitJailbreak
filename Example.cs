using GTA;
using GTA.Native;
using System;
using System.Windows.Forms;
using iFruitJailbreak;

namespace iFruitAddon
{
    public class iFruitSMS : Script
    {

        private bool _done = false;
        private int _callEndTime = 0;
        private int _slot = -1;
        private int _slot2 = -1;
        private int _slot3 = -1;
        private int _slot4 = -1;

        public iFruitSMS()
        {
            KeyDown += OnKeyDown;
            Tick += OnTick;
        }

        //Add new contacts
        private void OnTick(object sender, EventArgs e)
        {
            //It's best to add all contacts to OnTick
            //once the player has definitely finished loading
            if (!_done)
            {
                //Create a new contact. Give it a name and select an icon.
                //Note: the name is limited to 15 characters (TEXT_LABEL_15).
                _slot = appContacts.AddContact("Custom Contact", ContactIcon.SocialClub);

                //Preventing the contact from being created again in the next frame
                _done = true;
            }

            //Update the contacts app every frame.
            //This is required to make the contact appear in the phone.
            appContacts.Update();

            //Check to see if the player called
            if (_slot != -1 && appContacts.JustConnected(_slot))
            {
                //Set the call duration to 5sec.
                //You don't have to do this: in that case,
                //the call will remain active until the player hangs up.
                _callEndTime = Game.GameTime + 5000;
                GTA.UI.Screen.ShowSubtitle("Connection established!");
            }

            //check to make sure the player is still on the call and hasn't hung up
            if (_slot != -1 && appContacts.IsInCall(_slot))
            {
                if (Game.GameTime > _callEndTime)
                {
                    //Force the call to end
                    appContacts.EndCall();
                    GTA.UI.Screen.ShowSubtitle("The call has ended.");
                }
            }
        }

        //send text messages and emails
        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.X)
            {
                string text = "iFruit Jailbreak by andre500~n~~n~A C# library for GTA V that injects SMS messages and emails directly into the player's in-game cellphone!";
                appTextMessage.Send(text, 31);

                appMail.SendStrID(33, 33, 32);
            }
        }
    }
}
