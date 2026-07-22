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

        public iFruitSMS()
        {
            KeyDown += OnKeyDown;
            Tick += OnTick;

            //SPIKE: never leave a rewritten GXT label behind.
            Aborted += (s, e) => GxtInject.RestoreAll();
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
                appTextMessage.Send(text, MessageSender.Martin);

                appMail.SendStrID(33, 33, MailSender.EpsilonStore);
            }

            //SPIKE: dump the longest GXT labels to scripts/ifruit_gxt_spike.log
            //so we can see what donor capacity the game actually ships.
            if (e.KeyCode == Keys.K)
            {
                GxtInject.LogLongestLabels();
                GTA.UI.Screen.ShowSubtitle("GXT scan written to ifruit_gxt_spike.log");
            }

            //Send an existing GXT key instead of literal text: the game
            //renders the label itself, so the 297-byte cap does not apply.
            //Send() never does this on its own - a message that happens to
            //look like a key must stay literal - so ask for it explicitly.
            if (e.KeyCode == Keys.J)
            {
                appTextMessage.SendLabel("DLYBTTXTMAR1", MessageSender.Maude);
            }

            //SPIKE: send a message far longer than the 297-byte chunk limit
            //by injecting it into a donor label.
            if (e.KeyCode == Keys.L)
            {
                string longText = "So, you are a \"bail enforcement agent\" now. Very good. "
                    + "I have a long list of \"fugitives\" I need some help with. I will send "
                    + "you a target, if you can \"capture\" them I will pay a good rate. Just "
                    + "make sure you capture them fatally. And don't take their body to the "
                    + "authorities. If you help me to send just the right message by "
                    + "\"capturing\" them using my preferred weapon I will give you a bonus. "
                    + "Interested? Good. I will be in touch.";

                int slot = GxtInject.SendLong(longText, MessageSender.Martin);
                GTA.UI.Screen.ShowSubtitle(slot >= 0
                    ? "Long SMS sent to slot " + slot
                    : "Long SMS failed - see ifruit_gxt_spike.log");
            }
        }
    }
}
