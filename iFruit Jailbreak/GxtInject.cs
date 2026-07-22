using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using GTA;
using GTA.Native;

namespace iFruitJailbreak
{
    /// <summary>
    /// SPIKE - overwrites the in-memory text of an existing GXT label so a
    /// message can be sent through the label path instead of literal chunks,
    /// bypassing the 3 x 99-byte cap of <see cref="appTextMessage.Send"/>.
    ///
    /// GXT strings live packed back to back in one block, so a label can only
    /// be rewritten *within its original byte length* - writing past it would
    /// clobber the neighbouring entry. Hence the donor scan: it looks for
    /// labels whose vanilla text is already long enough to hold ours.
    /// </summary>
    public static class GxtInject
    {
        // _GET_LABEL_TEXT - returns a char* straight into the loaded GXT block.
        private const ulong GetLabelTextHash = 0x7B5280EBA9840C72;
        // DOES_TEXT_LABEL_EXIST
        private const ulong DoesTextLabelExistHash = 0xAC09CA973C564252;

        // Safety rail for the strlen walk over engine memory.
        private const int MaxProbeBytes = 16384;

        private const string LogFileName = "ifruit_gxt_spike.log";

        // label -> original bytes (including the terminating NUL), captured
        // before the first overwrite so the damage stays reversible.
        private static readonly Dictionary<string, byte[]> _originals
            = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        // SMS slot -> the donor label its body lives in. A donor stays claimed
        // for as long as the message is on screen, because the phone re-reads
        // the label every time it draws.
        private static readonly Dictionary<int, string> _slotDonors
            = new Dictionary<int, string>();

        // ------------------------------------------------------------------
        // Spike entry point
        // ------------------------------------------------------------------

        /// <summary>
        /// Finds a donor label long enough for <paramref name="text"/>, injects
        /// the text into it and sends an SMS that references it. Returns the
        /// slot ID, or -1 on failure. Everything it learns goes to the log.
        /// </summary>
        public static int SendLong(string text, int senderID, int recipientID = -1,
                                   string customSenderName = null)
        {
            text = text ?? "";
            int needed = Encoding.UTF8.GetByteCount(text) + 1;

            Log("--- SendLong: " + needed + " bytes needed ---");

            List<KeyValuePair<string, int>> donors = ScanDonors(needed);
            if (donors.Count == 0)
            {
                Log("no donor label found with capacity >= " + needed);
                return -1;
            }

            string donor = donors[0].Key;
            Log("donor " + donor + " (capacity " + donors[0].Value + ")");

            if (!Overwrite(donor, text))
            {
                Log("overwrite failed");
                return -1;
            }

            string readBack = Game.GetLocalizedString(donor) ?? "";
            Log("read back " + Encoding.UTF8.GetByteCount(readBack) + " bytes: "
                + Preview(readBack));

            int slot = appTextMessage.SendLabel(donor, senderID, recipientID,
                                                customSenderName);
            if (slot < 0)
            {
                Restore(donor);
                Log("no free SMS slot - donor released");
                return -1;
            }

            _slotDonors[slot] = donor;
            Log("sent to slot " + slot);
            return slot;
        }

        /// <summary>
        /// Hands the donor behind an SMS slot back to the pool and restores its
        /// vanilla text. Called when the slot is deleted or recycled.
        /// </summary>
        public static void ReleaseSlot(int slot)
        {
            if (!_slotDonors.TryGetValue(slot, out string donor))
                return;

            _slotDonors.Remove(slot);
            Restore(donor);
        }

        // ------------------------------------------------------------------
        // Label memory
        // ------------------------------------------------------------------

        /// <summary>
        /// True when <paramref name="candidate"/> is a GXT key the game can
        /// resolve, rather than message text that happens to look like one.
        ///
        /// The shape test matters as much as the existence test: label hashing
        /// is case-insensitive, so a bare word like "ok" would resolve against
        /// a label named OK. Requiring upper case, no spaces and no
        /// punctuation keeps ordinary prose out.
        /// </summary>
        public static bool IsValidLabel(string candidate)
        {
            if (string.IsNullOrEmpty(candidate) || candidate.Length < 3
                || candidate.Length > 64)
                return false;

            if (candidate[0] < 'A' || candidate[0] > 'Z')
                return false;

            foreach (char c in candidate)
            {
                bool allowed = (c >= 'A' && c <= 'Z')
                            || (c >= '0' && c <= '9')
                            || c == '_';
                if (!allowed)
                    return false;
            }

            return Function.Call<bool>((Hash)DoesTextLabelExistHash, candidate);
        }

        /// <summary>Pointer to a label's string, or <c>IntPtr.Zero</c>.</summary>
        public static IntPtr Resolve(string label)
        {
            if (string.IsNullOrEmpty(label))
                return IntPtr.Zero;
            if (!Function.Call<bool>((Hash)DoesTextLabelExistHash, label))
                return IntPtr.Zero;

            return Function.Call<IntPtr>((Hash)GetLabelTextHash, label);
        }

        /// <summary>
        /// How many bytes a label can hold, NUL included. Reports the
        /// *original* length for labels already overwritten. -1 if missing.
        /// </summary>
        public static int Capacity(string label)
        {
            if (_originals.TryGetValue(label, out byte[] original))
                return original.Length;

            IntPtr addr = Resolve(label);
            if (addr == IntPtr.Zero)
                return -1;

            return StringLength(addr) + 1;
        }

        /// <summary>
        /// Replaces a label's text in place. Fails rather than truncating when
        /// the text does not fit - overrunning would corrupt the next entry.
        /// </summary>
        public static bool Overwrite(string label, string text)
        {
            IntPtr addr = Resolve(label);
            if (addr == IntPtr.Zero)
                return false;

            if (!_originals.TryGetValue(label, out byte[] original))
            {
                int length = StringLength(addr);
                original = new byte[length + 1];
                Marshal.Copy(addr, original, 0, original.Length);
                _originals[label] = original;
            }

            byte[] bytes = Encoding.UTF8.GetBytes((text ?? "") + "\0");
            if (bytes.Length > original.Length)
                return false;

            Marshal.Copy(bytes, 0, addr, bytes.Length);
            return true;
        }

        /// <summary>Puts a label's vanilla text back.</summary>
        public static void Restore(string label)
        {
            if (!_originals.TryGetValue(label, out byte[] original))
                return;

            IntPtr addr = Resolve(label);
            if (addr != IntPtr.Zero)
                Marshal.Copy(original, 0, addr, original.Length);

            _originals.Remove(label);
        }

        /// <summary>Puts every label this session touched back. Call on unload.</summary>
        public static void RestoreAll()
        {
            foreach (string label in new List<string>(_originals.Keys))
                Restore(label);

            _slotDonors.Clear();
        }

        // ------------------------------------------------------------------
        // Donor scan
        // ------------------------------------------------------------------

        /// <summary>
        /// Free donors that can hold <paramref name="minBytes"/>, smallest
        /// first - best fit, so a short message does not burn the one donor a
        /// long message would have needed. Donors held by a live message are
        /// skipped.
        /// </summary>
        public static List<KeyValuePair<string, int>> ScanDonors(
            int minBytes, IEnumerable<string> candidates = null)
        {
            var found = new List<KeyValuePair<string, int>>();

            foreach (string label in candidates ?? DefaultCandidates())
            {
                if (_originals.ContainsKey(label))
                    continue;

                int capacity = Capacity(label);
                if (capacity >= minBytes)
                    found.Add(new KeyValuePair<string, int>(label, capacity));
            }

            found.Sort((a, b) => a.Value.CompareTo(b.Value));
            return found;
        }

        /// <summary>
        /// Logs the longest labels found, so the real donor pool can be picked
        /// by hand once we know what the game actually ships.
        /// </summary>
        public static void LogLongestLabels(int top = 40)
        {
            List<KeyValuePair<string, int>> all = ScanDonors(1);
            all.Sort((a, b) => b.Value.CompareTo(a.Value));

            Log("--- longest labels (" + all.Count + " probed hits) ---");
            for (int i = 0; i < Math.Min(top, all.Count); i++)
            {
                string label = all[i].Key;
                Log(all[i].Value.ToString().PadLeft(6) + "  " + label.PadRight(16)
                    + "  " + Preview(Game.GetLocalizedString(label) ?? ""));
            }
        }

        /// <summary>
        /// Donor pool: long labels that only GTA Online ever renders, so
        /// rewriting them cannot disturb single player.
        ///
        /// All of them live in <c>core/global</c> - the always-resident text
        /// block - rather than in a per-script file that needs
        /// REQUEST_ADDITIONAL_TEXT, and all of them shipped years ago, so they
        /// resolve on old game versions too. Capacities run 390-673 bytes;
        /// that is the hard ceiling for a single injected message.
        ///
        /// Deliberately excluded: vehicle website copy (LGM_/SSS_/CANDC_/LSC_/
        /// ELT_) - mods that add Online vehicles to single player make those
        /// descriptions visible again. Also excluded: EMSTR_ (story emails),
        /// VEUI_ (Rockstar Editor, works in SP) and website bodies like MDW_/
        /// DYN_ (browsable in SP).
        /// </summary>
        public static readonly string[] DonorLabels =
        {
            // Casino game rules
            "ROUL_RULE_2", "ROUL_RULE_1", "TCP_RULE_3",
            // GTA Online pause-menu panels
            "PM_INF_PLLB00", "PM_INF_CTRB_KO", "PM_INF_CTRB_SU", "PM_INF_CTRB_N",
            "PM_INF_CTRB", "PM_SCR_CARBODY", "PM_SOC_PLY", "PM_INF_PLLB3",
            "PM_INF_WEPB", "PM_SOC_CRW", "PM_INF_PLLB", "PM_INF_AVJB",
            "PM_INF_CRWB",
            // Freemode / nightclub help
            "FMSPR_HLP_28", "DANCE_S_K", "DANCE_S",
            // Dynasty8 Online property descriptions
            "MP_FHAN_1", "MP_PROP_79DES", "MP_HOCW_1", "MP_HH_1", "MP_PROP_92DES",
            "MP_HDEN_1", "MP_PROP_87DES", "MP_PROP_89DES", "MP_SOTW_1",
            "MP_PROP_81DES", "MP_PROP_90DES",
        };

        private static IEnumerable<string> DefaultCandidates()
        {
            return DonorLabels;
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static int StringLength(IntPtr addr)
        {
            int length = 0;
            while (length < MaxProbeBytes && Marshal.ReadByte(addr, length) != 0)
                length++;
            return length;
        }

        private static string Preview(string text)
        {
            text = text.Replace("\n", " ").Replace("\r", " ");
            return text.Length <= 60 ? text : text.Substring(0, 60) + "...";
        }

        private static void Log(string line)
        {
            try
            {
                File.AppendAllText(
                    Path.Combine(GlobalsDatabase.ScriptsDirectory(), LogFileName),
                    DateTime.Now.ToString("HH:mm:ss") + "  " + line + Environment.NewLine);
            }
            catch { /* logging must never take the script down */ }
        }
    }
}
