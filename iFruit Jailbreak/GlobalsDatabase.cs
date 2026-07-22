using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using GTA.Native;

namespace iFruitJailbreak
{
    /// <summary>
    /// Thrown when the running GTA version has no matching section in the
    /// global-index database. Fatal: it aborts type initialization of
    /// <see cref="GtaMemory"/> and therefore stops the consuming script.
    /// </summary>
    internal sealed class GlobalsVersionException : Exception
    {
        internal GlobalsVersionException(string message) : base(message) { }
    }

    /// <summary>
    /// Resolves the global-variable indices for the current GTA version.
    ///
    /// On first use the mod reads the GTA Online content version
    /// (GET_ONLINE_VERSION), downloads <c>ifruit_globals.ini</c> from GitHub
    /// and picks the matching section. The result is cached next to the DLL
    /// in <c>scripts/ifruit_globals</c> together with the game version, so it
    /// is not fetched again unless the version changes or the cache is lost.
    ///
    /// If the detected version has no section on GitHub a
    /// <see cref="GlobalsVersionException"/> is thrown.
    /// </summary>
    internal sealed class GlobalsDatabase
    {
        // Raw file on the default (main) branch of the repository.
        private const string RepoRawUrl =
            "https://raw.githubusercontent.com/sruckstar/iFruitJailbreak/main/ifruit_globals.ini";

        // Cache file, written to the scripts folder next to this DLL.
        private const string CacheFileName = "ifruit_globals";

        // Bumped whenever the mod starts requiring a key that older caches
        // lack (e.g. CharSheetScanCount). A cache with a different schema is
        // discarded and the database is downloaded again.
        private const int CacheSchema = 2;

        private readonly Dictionary<string, int> _values;

        /// <summary>The GTA Online version this database was resolved for.</summary>
        internal string Version { get; }

        private GlobalsDatabase(string version, Dictionary<string, int> values)
        {
            Version = version;
            _values = values;
        }

        /// <summary>Returns the index for <paramref name="key"/>, or throws if absent.</summary>
        internal int Get(string key)
        {
            if (_values.TryGetValue(key, out int value))
                return value;

            throw new GlobalsVersionException(
                $"iFruit Jailbreak: global index '{key}' is missing for GTA version '{Version}'. " +
                $"Add it to '{CacheFileName}.ini' on GitHub.");
        }

        // ------------------------------------------------------------------
        // Loading
        // ------------------------------------------------------------------

        internal static GlobalsDatabase Load()
        {
            string detected = GetOnlineVersion();
            string cachePath = Path.Combine(ScriptsDirectory(), CacheFileName);

            // Reuse the cache while the game version is unchanged.
            GlobalsDatabase cached = TryLoadCache(cachePath, detected);
            if (cached != null)
                return cached;

            // Cache missing or version changed -> fetch the fresh database.
            Dictionary<string, Dictionary<string, int>> sections = ParseSections(Download());

            string resolved = ResolveSection(sections, detected);
            if (resolved == null)
            {
                throw new GlobalsVersionException(
                    $"iFruit Jailbreak: GTA version '{detected}' is not supported. " +
                    $"No matching section exists in '{CacheFileName}.ini' on GitHub - " +
                    "add one for this version and try again.");
            }

            var db = new GlobalsDatabase(resolved, sections[resolved]);
            TrySaveCache(cachePath, detected, db);
            return db;
        }

        // ------------------------------------------------------------------
        // Version detection
        // ------------------------------------------------------------------

        // GET_ONLINE_VERSION, hash 0xFCA9373EF340AC0A. Returns "" when unknown.
        private static string GetOnlineVersion()
        {
            try
            {
                string online = Function.Call<string>((Hash)0xFCA9373EF340AC0A);
                return online ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        // Picks the section for the detected version. When the version is
        // unknown (empty), falls back to the newest section in the database.
        private static string ResolveSection(
            Dictionary<string, Dictionary<string, int>> sections, string detected)
        {
            if (!string.IsNullOrEmpty(detected) && sections.ContainsKey(detected))
                return detected;

            if (!string.IsNullOrEmpty(detected))
                return null; // concrete but unsupported version

            // Unknown version -> use the highest one we have.
            string newest = null;
            int newestRank = int.MinValue;
            foreach (string name in sections.Keys)
            {
                int rank = VersionRank(name);
                if (rank > newestRank)
                {
                    newestRank = rank;
                    newest = name;
                }
            }
            return newest;
        }

        // "1.73" -> 1073, "1.100" -> 1100.
        private static int VersionRank(string version)
        {
            if (string.IsNullOrEmpty(version))
                return int.MinValue;

            string[] parts = version.Split('.');
            int major = 0, minor = 0;
            if (parts.Length > 0) int.TryParse(parts[0], out major);
            if (parts.Length > 1) int.TryParse(parts[1], out minor);
            return major * 1000 + minor;
        }

        // ------------------------------------------------------------------
        // Download
        // ------------------------------------------------------------------

        private static string Download()
        {
            try
            {
                // GitHub requires TLS 1.2; .NET Framework may still default lower.
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

                using (var client = new WebClient())
                {
                    client.Encoding = Encoding.UTF8;
                    client.Headers[HttpRequestHeader.UserAgent] = "iFruitJailbreak";
                    return client.DownloadString(RepoRawUrl);
                }
            }
            catch (Exception ex)
            {
                throw new GlobalsVersionException(
                    "iFruit Jailbreak: failed to download the global-index database from GitHub " +
                    $"({RepoRawUrl}). {ex.Message}");
            }
        }

        // ------------------------------------------------------------------
        // Parsing
        // ------------------------------------------------------------------

        // Parses the sectioned INI database: [version] followed by key=value.
        private static Dictionary<string, Dictionary<string, int>> ParseSections(string text)
        {
            var sections = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> current = null;

            foreach (string raw in SplitLines(text))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == ';' || line[0] == '#')
                    continue;

                if (line[0] == '[' && line[line.Length - 1] == ']')
                {
                    string name = line.Substring(1, line.Length - 2).Trim();
                    current = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    sections[name] = current;
                    continue;
                }

                if (current == null)
                    continue; // key outside any section

                if (TryParseKeyValue(line, out string key, out int value))
                    current[key] = value;
            }

            return sections;
        }

        private static bool TryParseKeyValue(string line, out string key, out int value)
        {
            key = null;
            value = 0;

            int eq = line.IndexOf('=');
            if (eq <= 0)
                return false;

            key = line.Substring(0, eq).Trim();
            string rhs = line.Substring(eq + 1).Trim();
            return key.Length > 0 &&
                   int.TryParse(rhs, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static IEnumerable<string> SplitLines(string text)
        {
            return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }

        // ------------------------------------------------------------------
        // Cache
        // ------------------------------------------------------------------

        // Cache layout (flat): a "version=" line with the detected game version,
        // followed by the resolved key=value indices.
        private static GlobalsDatabase TryLoadCache(string cachePath, string detected)
        {
            try
            {
                if (!File.Exists(cachePath))
                    return null;

                string cachedVersion = null;
                int cachedSchema = 0;
                var values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                foreach (string raw in File.ReadAllLines(cachePath))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == ';' || line[0] == '#')
                        continue;

                    if (!TryParseString(line, out string key, out string rhs))
                        continue;

                    if (key.Equals("version", StringComparison.OrdinalIgnoreCase))
                        cachedVersion = rhs;
                    else if (key.Equals("dbschema", StringComparison.OrdinalIgnoreCase))
                        int.TryParse(rhs, NumberStyles.Integer, CultureInfo.InvariantCulture, out cachedSchema);
                    else if (int.TryParse(rhs, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
                        values[key] = v;
                }

                // Only reuse the cache when it was built for the current version
                // by a build of the mod that required the same set of keys.
                if (cachedVersion == null || !VersionsEqual(cachedVersion, detected) ||
                    cachedSchema != CacheSchema || values.Count == 0)
                    return null;

                return new GlobalsDatabase(cachedVersion, values);
            }
            catch
            {
                return null; // unreadable cache -> refetch
            }
        }

        private static void TrySaveCache(string cachePath, string detected, GlobalsDatabase db)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("; iFruit Jailbreak cached global indices - auto-generated, do not edit.");
                sb.AppendLine("; Delete this file to force a fresh download.");
                sb.AppendLine("version=" + detected);
                sb.AppendLine("dbschema=" + CacheSchema.ToString(CultureInfo.InvariantCulture));
                foreach (KeyValuePair<string, int> kv in db._values)
                    sb.AppendLine(kv.Key + "=" + kv.Value.ToString(CultureInfo.InvariantCulture));

                File.WriteAllText(cachePath, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // A missing cache only costs a re-download next time; never fatal.
            }
        }

        private static bool TryParseString(string line, out string key, out string value)
        {
            key = null;
            value = null;
            int eq = line.IndexOf('=');
            if (eq < 0)
                return false;
            key = line.Substring(0, eq).Trim();
            value = line.Substring(eq + 1).Trim();
            return key.Length > 0;
        }

        // Treats empty/"unknown" as equal so the fallback-to-newest cache reuses.
        private static bool VersionsEqual(string a, string b)
        {
            return string.Equals(a ?? string.Empty, b ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------------
        // Paths
        // ------------------------------------------------------------------

        // Resolves the scripts folder where the cache is written.
        //
        // Under ScriptHookVDotNet v3 the script AppDomain's base directory is
        // the scripts folder itself (ApplicationBase), and script assemblies
        // are shadow-copied / loaded from a byte buffer - which leaves
        // Assembly.Location empty or pointing at a Temp shadow-copy path, never
        // the real scripts folder. So prefer the AppDomain base directory and
        // only fall back to the assembly path when it is actually usable.
        internal static string ScriptsDirectory()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (!string.IsNullOrEmpty(baseDir))
                    return baseDir;
            }
            catch { /* fall through to the assembly location */ }

            try
            {
                string location = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(location))
                    return Path.GetDirectoryName(location);
            }
            catch { /* fall through to the current directory */ }

            return ".";
        }
    }
}
