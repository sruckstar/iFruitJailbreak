using System;
using iFruitAddon2.Runtime;

namespace iFruitAddon2
{
    /// <summary>
    /// A contact of an iFruitAddon2 mod, carried into the game's own phone
    /// book as an iFruit Jailbreak contact.
    /// </summary>
    /// <remarks>
    /// Nothing is registered here: mods fill in Icon/Bold/Active/DialTimeout
    /// with an object initializer, i.e. AFTER the constructor. The contact
    /// reaches the phone book on the first <see cref="CustomiFruit.Update"/>
    /// of the phone whose collection holds it.
    /// </remarks>
    public class iFruitContact
    {
        private const string DefaultIcon = "CHAR_DEFAULT";
        private const int PoolFullRetryMs = 5000;

        public event ContactAnsweredEvent Answered;

        protected virtual void OnAnswered(iFruitContact sender)
        {
            Answered?.Invoke(this);
        }

        public string Name { get; set; } = "";

        /// <summary>
        /// The iFruit Jailbreak char-sheet slot holding this contact, once it
        /// is registered (the original used a scaleform row number from 40).
        /// </summary>
        public int Index { get; private set; } = 0;

        /// <summary>
        /// false = the contact is busy: a call rings for
        /// <see cref="DialTimeout"/> ms, then reports BUSY.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// How long the contact lets it ring before answering, in ms.
        /// 0 answers at once.
        /// </summary>
        public int DialTimeout { get; set; } = 0;

        public ContactIcon Icon { get; set; } = ContactIcon.Generic;

        /// <summary>
        /// Draw the name in bold (via the case of the icon's texture name).
        /// </summary>
        public bool Bold { get; set; } = false;

        public iFruitContact(string name)
        {
            Name = name;
        }

        /// <summary>
        /// Not supported yet: iFruit Jailbreak answers calls the player places
        /// from the phone book, it cannot start one on a mod's behalf. The
        /// original called this itself when the player picked the contact,
        /// which here happens without it.
        /// </summary>
        public void Call()
        {
            ShimLog.Once("Call()|" + Name,
                "Call() on contact '" + Name + "' ignored: placing a call from a mod is not supported yet. " +
                "The player can still call the contact from the phone book.");
        }

        /// <summary>
        /// Cancels a call to this contact that is still ringing or reporting
        /// busy. Like the original, it leaves a connected call alone - that
        /// is what <see cref="CustomiFruit.Close"/> is for.
        /// </summary>
        public void EndCall()
        {
            if (ShimRuntime.Disabled || _slot < 0)
                return;

            try
            {
                if (Bridge.ActiveCallSlot() == _slot && !Bridge.IsInCall(_slot))
                    Bridge.EndCall();
            }
            catch (Exception ex)
            {
                ShimRuntime.Fail(ex, "iFruitContact.EndCall");
            }
        }

        // ------------------------------------------------------------------
        // Registration, driven by iFruitContactCollection.Sync
        // ------------------------------------------------------------------

        private int _slot = -1;
        private string _registeredName;
        private string _registeredIcon;
        private string _rejected;          // name|icon that iFruit Jailbreak refused
        private int _retryAtGameTime;

        internal iFruitContactCollection Owner { get; private set; }
        internal int SeenStamp;

        internal int Slot
        {
            get { return _slot; }
        }

        internal void Sync(iFruitContactCollection owner, int now)
        {
            string name = Name ?? "";
            string icon = EffectiveIcon();

            // A renamed or re-iconed contact gets a fresh slot: the char sheet
            // is written once, at registration.
            if (_slot >= 0 && (name != _registeredName || icon != _registeredIcon))
                Unregister("name or icon changed");

            if (_slot < 0 && !TryRegister(owner, name, icon, now))
                return;

            // Cheap dictionary writes, so they simply follow the properties
            // every frame. The original only went busy on a call with a dial
            // timeout; with 0 it answered even when inactive.
            int dialMs = Math.Max(0, DialTimeout);
            Bridge.SetCallBehaviour(_slot, dialMs, !Active && dialMs > 0);
        }

        private string EffectiveIcon()
        {
            string icon = Icon?.Name;
            if (string.IsNullOrEmpty(icon))
                icon = DefaultIcon;

            return icon.SetBold(Bold);
        }

        private bool TryRegister(iFruitContactCollection owner, string name, string icon, int now)
        {
            if (now < _retryAtGameTime)
                return false;

            string key = name + "|" + icon;
            if (key == _rejected)
                return false;

            if (name.Length == 0)
            {
                _rejected = key;
                ShimLog.Write("contact with an empty name skipped (iFruit Jailbreak needs a name to list it)");
                return false;
            }

            try
            {
                _slot = Bridge.AddContact(name, icon);
            }
            catch (InvalidOperationException)
            {
                // Every slot of the pool is taken; one may free up later.
                _retryAtGameTime = now + PoolFullRetryMs;
                ShimLog.Once("pool full|" + name,
                    "contact '" + name + "' not added: the phone book has no free slot left (too many contacts from mods). Retrying every few seconds.");
                return false;
            }
            catch (ArgumentException ex)
            {
                _rejected = key;
                ShimLog.Write("contact '" + name + "' not added: " + ex.Message);
                return false;
            }

            Owner = owner;
            Index = _slot;
            _registeredName = name;
            _registeredIcon = icon;
            _rejected = null;
            ShimLog.Write("contact '" + name + "' (" + icon + ") -> slot " + _slot);
            return true;
        }

        internal void Unregister(string reason)
        {
            if (_slot < 0)
                return;

            int slot = _slot;
            _slot = -1;
            Owner = null;

            try
            {
                Bridge.RemoveContact(slot);
                ShimLog.Write("contact '" + _registeredName + "' removed from slot " + slot + " (" + reason + ")");
            }
            catch (Exception ex)
            {
                ShimRuntime.Fail(ex, "iFruitContact.Unregister");
            }
        }

        internal bool PollAnswered()
        {
            return _slot >= 0 && Bridge.JustConnected(_slot);
        }

        internal void RaiseAnswered()
        {
            OnAnswered(this);
        }
    }
}
