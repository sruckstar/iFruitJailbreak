using System;
using System.Collections.Generic;
using System.IO;

namespace iFruitAddon2.Runtime
{
    /// <summary>
    /// scripts/iFruitAddon2.Jailbreak.log, restarted every time the scripts
    /// are (re)loaded. Logging never throws.
    /// </summary>
    internal static class ShimLog
    {
        private static string _path;
        private static bool _started;
        private static readonly HashSet<string> _onceKeys = new HashSet<string>();

        internal static void Write(string line)
        {
            try
            {
                if (_path == null)
                {
                    string dir = Path.GetDirectoryName(typeof(ShimLog).Assembly.Location);
                    _path = Path.Combine(string.IsNullOrEmpty(dir) ? "scripts" : dir, "iFruitAddon2.Jailbreak.log");
                }

                string text = DateTime.Now.ToString("HH:mm:ss.fff") + "  " + line + Environment.NewLine;

                if (_started)
                {
                    File.AppendAllText(_path, text);
                }
                else
                {
                    File.WriteAllText(_path, text);
                    _started = true;
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Writes <paramref name="line"/> only the first time
        /// <paramref name="key"/> is seen, so a per-frame failure does not
        /// flood the file.
        /// </summary>
        internal static void Once(string key, string line)
        {
            if (_onceKeys.Add(key))
                Write(line);
        }
    }
}
