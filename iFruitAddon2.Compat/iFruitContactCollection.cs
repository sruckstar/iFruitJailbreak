using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using iFruitAddon2.Runtime;

namespace iFruitAddon2
{
    /// <summary>
    /// The contacts of one <see cref="CustomiFruit"/>.
    /// </summary>
    /// <remarks>
    /// It IS a List, as in the original, so Add/Remove/Clear are the base
    /// class's non-virtual methods and cannot be intercepted. Instead every
    /// Update diffs the list against what is registered: new entries are
    /// added to the phone book, missing ones removed - one frame late.
    /// </remarks>
    public class iFruitContactCollection : List<iFruitContact>
    {
        /// <summary>
        /// Public in iFruitAddon2 2.0.0 - 3.0.2, where it counted scaleform
        /// rows. Kept for binary compatibility only; nothing reads it.
        /// </summary>
        public static int _currentIndex = 40;

        private readonly List<iFruitContact> _registered = new List<iFruitContact>();
        private int _stamp;

        public iFruitContactCollection()
        {
        }

        /// <summary>
        /// Draws the call screen. Works as in the original, on the game's
        /// phone - pass <see cref="CustomiFruit.Handle"/>.
        /// </summary>
        /// <param name="statusText">CELL_211 = "DIALING..." / CELL_219 = "CONNECTED"</param>
        public static void DisplayCallUI(int handle, string contactName, string statusText = "CELL_211", string picName = "CELL_300")
        {
            if (handle == 0 || ShimRuntime.Disabled)
                return;

            try
            {
                string dialText = Game.GetLocalizedString(statusText);

                Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, handle, "SET_DATA_SLOT");
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 3);

                Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PHONE_NUMBER, contactName ?? "", -1);
                Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);

                Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "CELL_2000");
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, picName ?? "");
                Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);

                Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PHONE_NUMBER, dialText ?? "", -1);
                Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);

                Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

                Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, handle, "DISPLAY_VIEW");
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
                Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
            }
            catch (Exception ex)
            {
                ShimRuntime.Fail(ex, "DisplayCallUI");
            }
        }

        // ------------------------------------------------------------------
        // Driven by CustomiFruit.Update
        // ------------------------------------------------------------------

        internal void Sync(int now)
        {
            _stamp++;

            for (int i = 0; i < Count; i++)
            {
                iFruitContact contact = this[i];
                if (contact == null)
                    continue;

                contact.SeenStamp = _stamp;

                // The same contact object in two collections belongs to the
                // one that registered it first.
                if (contact.Owner != null && contact.Owner != this)
                    continue;

                contact.Sync(this, now);

                if (contact.Owner == this && !_registered.Contains(contact))
                    _registered.Add(contact);
            }

            for (int i = _registered.Count - 1; i >= 0; i--)
            {
                iFruitContact contact = _registered[i];

                if (contact.Owner != this)
                {
                    _registered.RemoveAt(i);
                }
                else if (contact.SeenStamp != _stamp)
                {
                    contact.Unregister("removed from the collection");
                    _registered.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Contacts that picked up since the last call. Collected rather than
        /// raised here: the handlers are the mod's code and run outside the
        /// layer's exception guard, exactly as in the original.
        /// </summary>
        internal List<iFruitContact> CollectAnswered()
        {
            List<iFruitContact> answered = null;

            for (int i = 0; i < _registered.Count; i++)
            {
                if (_registered[i].PollAnswered())
                {
                    if (answered == null)
                        answered = new List<iFruitContact>();
                    answered.Add(_registered[i]);
                }
            }

            return answered;
        }

        internal bool OwnsSlot(int slot)
        {
            if (slot < 0)
                return false;

            for (int i = 0; i < _registered.Count; i++)
            {
                if (_registered[i].Slot == slot)
                    return true;
            }
            return false;
        }

        internal bool HasRegistrations
        {
            get { return _registered.Count > 0; }
        }

        internal void ReleaseAll(string reason)
        {
            for (int i = 0; i < _registered.Count; i++)
                _registered[i].Unregister(reason);

            _registered.Clear();
        }
    }
}
