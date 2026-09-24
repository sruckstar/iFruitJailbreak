using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GTA;
using GTA.Native;

namespace iFruitAddon2.Runtime
{
    /// <summary>
    /// Shared state of the compatibility layer: the kill switch, the list of
    /// live phones, and the lease that retires contacts of mods that stopped
    /// calling <see cref="CustomiFruit.Update"/>.
    /// </summary>
    internal static class ShimRuntime
    {
        /// <summary>
        /// How long a phone may go without <see cref="CustomiFruit.Update"/>
        /// before its contacts leave the phone book. The original only drew a
        /// contact in frames where the mod called Update, so this is the same
        /// contract, just with a grace period. Game time: it stops in the
        /// pause menu along with the mods' ticks.
        /// </summary>
        internal const int LeaseMs = 3000;

        private static readonly List<CustomiFruit> _phones = new List<CustomiFruit>();
        private static string _pendingNotice;
        private static bool _diagnosticsWritten;

        /// <summary>
        /// Set once iFruit Jailbreak turns out to be unusable (missing file,
        /// unsupported game version). From then on every entry point is a
        /// no-op, so the mods that use iFruitAddon2 keep running without
        /// their contacts instead of crashing.
        /// </summary>
        internal static bool Disabled { get; private set; }

        internal static void Track(CustomiFruit phone)
        {
            if (!_phones.Contains(phone))
                _phones.Add(phone);
        }

        internal static void Fail(Exception ex, string where)
        {
            if (IsFatal(ex))
            {
                Disable(DescribeFatal(ex), ex);
                return;
            }

            ShimLog.Once(where + "|" + ex.GetType().FullName + "|" + ex.Message,
                "ERROR in " + where + ": " + ex);
        }

        private static bool IsFatal(Exception ex)
        {
            return ex is FileNotFoundException
                || ex is FileLoadException
                || ex is BadImageFormatException
                || ex is TypeInitializationException
                || ex is TypeLoadException
                || ex is MissingMemberException;
        }

        private static string DescribeFatal(Exception ex)
        {
            var missing = ex as FileNotFoundException;
            if (missing != null && (missing.FileName ?? "").IndexOf("iFruit Jailbreak", StringComparison.OrdinalIgnoreCase) >= 0)
                return "iFruit Jailbreak.dll was not found next to iFruitAddon2.dll";

            if (ex is TypeInitializationException && ex.InnerException != null &&
                ex.InnerException.GetType().Name == "GlobalsVersionException")
                return "this game version is not supported by iFruit Jailbreak";

            if (ex is MissingMemberException || ex is TypeLoadException)
                return "iFruit Jailbreak.dll is older than this iFruitAddon2.dll";

            return ex.GetType().Name;
        }

        private static void Disable(string reason, Exception ex)
        {
            if (Disabled)
                return;

            Disabled = true;
            ShimLog.Write("DISABLED: " + reason + ". Mods made for iFruitAddon2 keep running, but their contacts will not appear.");
            ShimLog.Write("  cause: " + ex);

            _pendingNotice = "iFruitAddon2 compatibility is off: " + reason + ". Details: scripts\\iFruitAddon2.Jailbreak.log";
        }

        // ------------------------------------------------------------------
        // Driven by ShimScript every frame
        // ------------------------------------------------------------------

        internal static void Tick()
        {
            if (!_diagnosticsWritten)
            {
                _diagnosticsWritten = true;
                WriteDiagnostics();
            }

            if (Game.IsLoading || !GTA.UI.Screen.IsFadedIn)
                return;

            if (_pendingNotice != null)
            {
                Notify(_pendingNotice);
                _pendingNotice = null;
            }

            if (Disabled)
                return;

            try
            {
                Bridge.PollCompatCheck();

                int now = Game.GameTime;
                for (int i = 0; i < _phones.Count; i++)
                    _phones[i].ExpireLeaseIfStale(now);
            }
            catch (Exception ex)
            {
                Fail(ex, "lease check");
            }
        }

        /// <summary>
        /// Scripts are being unloaded (reload key, game exit): hand every slot
        /// back so no contact outlives the mod that made it.
        /// </summary>
        internal static void ReleaseAll()
        {
            if (Disabled)
                return;

            try
            {
                for (int i = 0; i < _phones.Count; i++)
                    _phones[i].ReleaseContacts("scripts unloading");
            }
            catch (Exception ex)
            {
                Fail(ex, "release on abort");
            }
        }

        private static void WriteDiagnostics()
        {
            try
            {
                Assembly self = typeof(ShimRuntime).Assembly;
                ShimLog.Write("iFruitAddon2 compatibility layer " + self.GetName().Version + " for iFruit Jailbreak - " + self.Location);

                bool jailbreakLoaded = false;
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    AssemblyName name = asm.GetName();

                    if (name.Name == "iFruit Jailbreak")
                    {
                        jailbreakLoaded = true;
                        ShimLog.Write("iFruit Jailbreak " + name.Version + " - " + SafeLocation(asm));
                    }
                    else if (name.Name == "iFruitAddon2" && asm != self)
                    {
                        ShimLog.Write("WARNING: a second iFruitAddon2.dll is loaded too (" + name.Version + ") - " +
                                      SafeLocation(asm) + ". Delete it; mods may bind to it instead of this one.");
                    }

                    foreach (AssemblyName reference in SafeReferences(asm))
                    {
                        if (reference.Name == "iFruitAddon2")
                            ShimLog.Write("mod using iFruitAddon2: " + name.Name + " (built against " + reference.Version + ")");
                    }
                }

                if (!jailbreakLoaded)
                    ShimLog.Write("iFruit Jailbreak.dll is not loaded yet (it loads on first use).");
            }
            catch (Exception ex)
            {
                ShimLog.Write("diagnostics failed: " + ex.Message);
            }
        }

        private static string SafeLocation(Assembly asm)
        {
            try { return asm.Location; }
            catch { return "?"; }
        }

        private static AssemblyName[] SafeReferences(Assembly asm)
        {
            try { return asm.GetReferencedAssemblies(); }
            catch { return new AssemblyName[0]; }
        }

        private static void Notify(string text)
        {
            try
            {
                Function.Call(Hash.BEGIN_TEXT_COMMAND_THEFEED_POST, "STRING");
                for (int i = 0; i < text.Length; i += 99)
                    Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,
                        text.Substring(i, Math.Min(99, text.Length - i)));
                Function.Call(Hash.END_TEXT_COMMAND_THEFEED_POST_TICKER, false, true);
            }
            catch
            {
            }
        }
    }

    /// <summary>
    /// The one script this assembly contributes: it drives the lease check
    /// and the startup diagnostics even when no mod is calling Update.
    /// Deliberately not named like upstream's internal iFruitAddon2 script.
    /// </summary>
    internal sealed class ShimScript : Script
    {
        public ShimScript()
        {
            Tick += (sender, e) => ShimRuntime.Tick();
            Aborted += (sender, e) => ShimRuntime.ReleaseAll();
        }
    }
}
