using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using iFruitAddon2.Runtime;

namespace iFruitAddon2
{
    /// <summary>
    /// The "custom phone" of iFruitAddon2, reduced to what iFruit Jailbreak
    /// needs from it: a holder of contacts that it syncs into the game's own
    /// phone book on every <see cref="Update"/>.
    /// </summary>
    /// <remarks>
    /// Wallpaper, soft-key icons/colours and the header are accepted and
    /// ignored: the player keeps the phone they have.
    /// </remarks>
    public class CustomiFruit
    {
        private static CustomiFruit _instance;

        private iFruitContactCollection _contacts;
        private iFruitContactCollection _syncedContacts;
        private int _closeAtGameTime = -1;
        private int _lastUpdateGameTime;

        public Color LeftButtonColor { get; set; } = Color.Empty;
        public Color CenterButtonColor { get; set; } = Color.Empty;
        public Color RightButtonColor { get; set; } = Color.Empty;
        public SoftKeyIcon LeftButtonIcon { get; set; } = SoftKeyIcon.Blank;
        public SoftKeyIcon CenterButtonIcon { get; set; } = SoftKeyIcon.Blank;
        public SoftKeyIcon RightButtonIcon { get; set; } = SoftKeyIcon.Blank;

        public iFruitContactCollection Contacts
        {
            get { return _contacts; }
            set { _contacts = value; }
        }

        public CustomiFruit() : this(new iFruitContactCollection())
        {
        }

        public CustomiFruit(iFruitContactCollection contacts)
        {
            _instance = this;
            _contacts = contacts;
        }

        /// <summary>
        /// Public in iFruitAddon2 2.x: the most recently created phone.
        /// </summary>
        public static CustomiFruit GetCurrentInstance()
        {
            return _instance;
        }

        /// <summary>
        /// The game phone's scaleform movie. Unlike the original this never
        /// waits: 0 while the phone movie is not loaded.
        /// </summary>
        public int Handle
        {
            get
            {
                if (ShimRuntime.Disabled)
                    return 0;

                try
                {
                    return Bridge.PhoneScaleformHandle();
                }
                catch (Exception ex)
                {
                    ShimRuntime.Fail(ex, "CustomiFruit.Handle");
                    return 0;
                }
            }
        }

        public void SetTextHeader(string text)
        {
        }

        public void SetSoftKeyIcon(int buttonID, SoftKeyIcon icon)
        {
        }

        public void SetSoftKeyColor(int buttonID, Color color)
        {
        }

        [Obsolete("Use SetWallpaper(PhoneImage) instead.")]
        public void SetWallpaper(Wallpaper wallpaper)
        {
        }

        [Obsolete("Use SetWallpaper(PhoneImage) instead.")]
        public void SetWallpaper(ContactIcon icon)
        {
        }

        public void SetWallpaper(PhoneImage phoneImage)
        {
        }

        public void SetWallpaper(string textureDict)
        {
        }

        /// <summary>
        /// Must be called every tick, as with the original: registers new
        /// contacts, removes dropped ones, and raises
        /// <see cref="iFruitContact.Answered"/>. A phone that stops calling it
        /// loses its contacts after <see cref="ShimRuntime.LeaseMs"/>.
        /// </summary>
        public void Update()
        {
            if (ShimRuntime.Disabled)
                return;

            List<iFruitContact> answered = null;

            try
            {
                int now = Game.GameTime;
                ShimRuntime.Track(this);
                _lastUpdateGameTime = now;

                if (_syncedContacts != null && _syncedContacts != _contacts)
                    _syncedContacts.ReleaseAll("Contacts collection replaced");
                _syncedContacts = _contacts;

                if (_contacts != null)
                    _contacts.Sync(now);

                Bridge.UpdateContacts();

                if (_contacts != null)
                    answered = _contacts.CollectAnswered();

                if (_closeAtGameTime != -1 && now >= _closeAtGameTime)
                {
                    _closeAtGameTime = -1;
                    CloseNow();
                }
            }
            catch (Exception ex)
            {
                ShimRuntime.Fail(ex, "CustomiFruit.Update");
            }

            // The mod's own handlers: outside the guard, so an exception in
            // them surfaces in the mod exactly as it did with the original.
            if (answered != null)
            {
                for (int i = 0; i < answered.Count; i++)
                    answered[i].RaiseAnswered();
            }
        }

        /// <summary>
        /// Hangs up this phone's call, if one is running, and puts the phone
        /// away. With a timer, that happens in the first
        /// <see cref="Update"/> after <paramref name="timer"/> ms.
        /// </summary>
        public void Close(int timer = 0)
        {
            if (ShimRuntime.Disabled)
                return;

            if (timer > 0)
            {
                try
                {
                    _closeAtGameTime = Game.GameTime + timer;
                }
                catch (Exception ex)
                {
                    ShimRuntime.Fail(ex, "CustomiFruit.Close");
                }
                return;
            }

            _closeAtGameTime = -1;

            try
            {
                CloseNow();
            }
            catch (Exception ex)
            {
                ShimRuntime.Fail(ex, "CustomiFruit.Close");
            }
        }

        private void CloseNow()
        {
            // Only our own call is ours to end; a call to another mod's
            // contact, or a vanilla one, is left alone.
            if (_syncedContacts != null && _syncedContacts.OwnsSlot(Bridge.ActiveCallSlot()))
                Bridge.EndCall();
            else
                Bridge.PutPhoneAway();
        }

        // ------------------------------------------------------------------
        // Lease, driven by ShimRuntime
        // ------------------------------------------------------------------

        internal void ExpireLeaseIfStale(int now)
        {
            if (_syncedContacts == null || !_syncedContacts.HasRegistrations)
                return;

            // Game time restarts with a new session; never read that as a gap.
            if (now < _lastUpdateGameTime)
            {
                _lastUpdateGameTime = now;
                return;
            }

            if (now - _lastUpdateGameTime > ShimRuntime.LeaseMs)
                ReleaseContacts("the mod stopped calling Update()");
        }

        internal void ReleaseContacts(string reason)
        {
            if (_syncedContacts != null)
                _syncedContacts.ReleaseAll(reason);
        }
    }
}
