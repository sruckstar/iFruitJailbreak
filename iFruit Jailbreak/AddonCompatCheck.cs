using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using GTA;
using GTA.Native;

// The iFruitAddon2 compatibility layer ships as its own iFruitAddon2.dll and
// needs the phone globals this library already resolves per game version.
[assembly: InternalsVisibleTo("iFruitAddon2")]

namespace iFruitJailbreak
{
    /// <summary>
    /// Warns once when the ORIGINAL iFruitAddon2.dll is loaded instead of the
    /// compatibility layer shipped with iFruit Jailbreak. SHVDN loads every
    /// DLL under scripts/ and resolves references by file name, so another
    /// mod's installer putting the original back (or a second copy in some
    /// subfolder) silently takes iFruitAddon2 mods off our phone.
    /// </summary>
    internal static class AddonCompatCheck
    {
        /// <summary>
        /// Key of the <see cref="AssemblyMetadataAttribute"/> that marks the
        /// compatibility layer. The original never carries it.
        /// </summary>
        internal const string ShimMarkerKey = "iFruitJailbreak.iFruitAddon2Shim";

        private static bool _done;

        internal static void Poll()
        {
            if (_done)
                return;

            try
            {
                // A feed post made during the loading screen is lost.
                if (Game.IsLoading || !GTA.UI.Screen.IsFadedIn)
                    return;

                _done = true;

                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (!string.Equals(asm.GetName().Name, "iFruitAddon2", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (IsShim(asm))
                        continue;

                    Notify("iFruit Jailbreak: the original iFruitAddon2.dll is installed (" + DisplayPath(asm) +
                           "). Mods made for iFruitAddon2 will not use the iFruit Jailbreak phone. " +
                           "Replace it with iFruitAddon2.dll from the iFruit Jailbreak package.");
                    return;
                }
            }
            catch
            {
                // A diagnostic must never take down the script that called it.
                _done = true;
            }
        }

        private static bool IsShim(Assembly asm)
        {
            foreach (CustomAttributeData attr in asm.GetCustomAttributesData())
            {
                if (attr.AttributeType.FullName != typeof(AssemblyMetadataAttribute).FullName)
                    continue;

                if (attr.ConstructorArguments.Count > 0 &&
                    ShimMarkerKey.Equals(attr.ConstructorArguments[0].Value as string))
                    return true;
            }
            return false;
        }

        private static string DisplayPath(Assembly asm)
        {
            string path;
            try { path = asm.Location; }
            catch { return "iFruitAddon2.dll"; }

            if (string.IsNullOrEmpty(path))
                return "iFruitAddon2.dll";

            string gameDir = Directory.GetCurrentDirectory().TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            return path.StartsWith(gameDir, StringComparison.OrdinalIgnoreCase)
                ? path.Substring(gameDir.Length)
                : path;
        }

        internal static void Notify(string text)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_THEFEED_POST, "STRING");

            // One text component holds at most 99 characters.
            for (int i = 0; i < text.Length; i += 99)
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,
                    text.Substring(i, Math.Min(99, text.Length - i)));

            Function.Call(Hash.END_TEXT_COMMAND_THEFEED_POST_TICKER, false, true);
        }
    }
}
