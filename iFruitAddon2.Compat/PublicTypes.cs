// Public types of iFruitAddon2 (https://github.com/Bob74/iFruitAddon2, MIT
// License, Copyright (c) 2018 Bob74 - see LICENSE-iFruitAddon2.txt), kept
// signature-for-signature so mods compiled against any release from 2.0.0 to
// 3.1.1 bind to this assembly unchanged.

namespace iFruitAddon2
{
    /// <summary>
    /// Icons of the phone soft keys. Stored by <see cref="CustomiFruit"/> but
    /// not drawn: iFruit Jailbreak keeps the game's own phone as it is.
    /// </summary>
    public enum SoftKeyIcon
    {
        Blank = 1,
        Select = 2,
        Pages = 3,
        Back = 4,
        Call = 5,
        Hangup = 6,
        HangupHuman = 7,
        Week = 8,
        Keypad = 9,
        Open = 10,
        Reply = 11,
        Delete = 12,
        Yes = 13,
        No = 14,
        Sort = 15,
        Website = 16,
        Police = 17,
        Ambulance = 18,
        Fire = 19,
        Pages2 = 20
    }

    /// <summary>
    /// Raised when a contact picks up a call the player made to it.
    /// </summary>
    public delegate void ContactAnsweredEvent(iFruitContact contact);

    /// <summary>
    /// A texture dictionary shown by the phone (contact picture, wallpaper).
    /// </summary>
    /// <remarks>
    /// The original requested the dictionary right here, in the constructor.
    /// This one does not touch the game at all: mods build these in their own
    /// constructors, possibly before the game is loaded, and iFruit Jailbreak
    /// streams the dictionary in itself when the contact is registered.
    /// </remarks>
    public abstract class PhoneImage
    {
        internal string Name { get; set; }

        public PhoneImage(string name)
        {
            Name = name;
        }
    }

    /// <summary>
    /// Public in iFruitAddon2 2.0.0 - 3.0.0.
    /// </summary>
    public static class Helper
    {
        /// <summary>
        /// The original's bold trick: a texture name in lower case makes the
        /// phone draw the contact's name in bold.
        /// </summary>
        public static string SetBold(this string text, bool bold)
        {
            if (text == null)
                return null;

            return bold ? text.ToLowerInvariant() : text.ToUpperInvariant();
        }
    }
}
