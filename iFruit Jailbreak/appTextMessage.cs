using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using GTA;
using GTA.Native;

namespace iFruitJailbreak
{
    public static class appTextMessage
    {
        private static readonly Dictionary<int, List<string>> _slotTextures
            = new Dictionary<int, List<string>>();

        /// <summary>
        /// Sends <paramref name="message"/> as literal text, capped at 297
        /// bytes (3 chunks x 99). To send a GXT key and let the game render
        /// the label itself, with no cap, use <see cref="SendLabel"/>.
        /// </summary>
        /// <remarks>
        /// This exact signature is kept so scripts compiled against older
        /// releases keep binding - do not fold it into the overload below by
        /// giving <c>allowGxtLabel</c> a default value, that removes the
        /// 4-argument method from the assembly and breaks them at runtime.
        /// It also has to keep sending literally: auto-detecting labels here
        /// would silently reroute an existing script whose message happens to
        /// look like a key ("WASTED", "ATM") to completely different text.
        /// </remarks>
        public static int Send(string message, int senderID, int recipientID = -1,
                               string customSenderName = null)
        {
            return Send(message, senderID, recipientID, customSenderName, false);
        }

        /// <summary>
        /// Same as <see cref="Send(string,int,int,string)"/>, but with
        /// <paramref name="allowGxtLabel"/> set the message is sent through
        /// <see cref="SendLabel"/> when it is a resolvable GXT key - see
        /// <see cref="GxtInject.IsValidLabel"/> for what counts as one.
        /// </summary>
        public static int Send(string message, int senderID, int recipientID,
                               string customSenderName, bool allowGxtLabel)
        {
            if (allowGxtLabel && GxtInject.IsValidLabel(message))
                return SendLabel(message, senderID, recipientID, customSenderName);

            List<string> chunks = SplitMessage(message, GtaMemory.ChunkMaxBytes);
            if (chunks.Count > GtaMemory.MaxChunks)
                chunks = chunks.GetRange(0, GtaMemory.MaxChunks);

            return Emit("CELL_EMAIL_BCON", chunks, message, senderID, recipientID,
                        customSenderName);
        }

        // Sends a message whose whole body comes from a GXT label instead of
        // literal chunks - the path the game itself uses for its long texts.
        // No 99-byte / 3-chunk cap applies here.
        public static int SendLabel(string gxtLabel, int senderID, int recipientID = -1,
                                    string customSenderName = null)
        {
            if (string.IsNullOrEmpty(gxtLabel))
                return -1;

            // Scan the resolved text, not the key, so img:// dictionaries
            // embedded in the GXT entry still get requested.
            return Emit(gxtLabel, new List<string>(),
                        Game.GetLocalizedString(gxtLabel) ?? "",
                        senderID, recipientID, customSenderName);
        }

        // Writes one message into a free slot. `label` goes into f_0; `chunks`
        // are the literal substrings it consumes (empty for a pure-label message).
        // `textureSource` is the text scanned for img:// texture dictionaries.
        private static int Emit(string label, List<string> chunks, string textureSource,
                                int senderID, int recipientID, string customSenderName)
        {
            int freeSlot = FindFreeSlot();
            if (freeSlot == -1)
                return -1;

            int targetSlot = GtaMemory.ArrayBase + freeSlot * GtaMemory.SlotSize;
            int phoneOwner = recipientID >= 0
                ? recipientID
                : GlobalVariable.Get(GtaMemory.PhoneOwnerIndex).Read<int>();
            if (phoneOwner < 0 || phoneOwner > 2)
                phoneOwner = 0;

            ClearSlot(freeSlot);

            WriteString(targetSlot + 0, label, GtaMemory.ChunkFieldCapacity);

            GlobalVariable.Get(targetSlot + 32).Write<int>(chunks.Count > 0 ? 1 : 0);

            WriteString(targetSlot + 33, chunks.Count > 0 ? chunks[0] : "NULL",
                        GtaMemory.ChunkFieldCapacity);

            int additionalStrings = Math.Max(0, chunks.Count - 1);
            GlobalVariable.Get(targetSlot + 66).Write<int>(additionalStrings);
            WriteString(targetSlot + 67, chunks.Count > 1 ? chunks[1] : "NULL",
                        GtaMemory.ChunkFieldCapacity);
            WriteString(targetSlot + 83, chunks.Count > 2 ? chunks[2] : "NULL",
                        GtaMemory.ChunkFieldCapacity);

            GlobalVariable.Get(targetSlot + 17).Write<int>(senderID);

            if (senderID == GtaMemory.NoCharacterSenderId)
            {
                string name = customSenderName ?? "";
                WriteString(targetSlot + 50, name, GtaMemory.ChunkFieldCapacity);
                WriteString(GtaMemory.CustomSenderNameGlobal, name, 64);
            }

            GlobalVariable.Get(GtaMemory.PedHeadshotArray + 1 + freeSlot).Write<int>(0);

            DateTime t = World.CurrentDate;
            GlobalVariable.Get(targetSlot + 18).Write<int>(t.Second);
            GlobalVariable.Get(targetSlot + 19).Write<int>(t.Minute);
            GlobalVariable.Get(targetSlot + 20).Write<int>(t.Hour);
            GlobalVariable.Get(targetSlot + 21).Write<int>(t.Day);
            GlobalVariable.Get(targetSlot + 22).Write<int>(t.Month);
            GlobalVariable.Get(targetSlot + 23).Write<int>(t.Year);

            GlobalVariable.Get(targetSlot + 24).Write<int>(GtaMemory.TxtMsgStateActive);
            GlobalVariable.Get(targetSlot + 99 + 1 + phoneOwner).Write<int>(1);

            RequestMessageTextures(freeSlot, textureSource ?? "");

            GlobalVariable.Get(GtaMemory.TxtMsgFreeIndexGlobal).Write<int>(freeSlot);
            GlobalVariable.Get(GtaMemory.TxtMsgHeadshotIdGlobal).Write<int>(0);
            GlobalVariable.Get(GtaMemory.LastTxtMsgSenderGlobal).Write<int>(senderID);

            int flags = GlobalVariable.Get(GtaMemory.CellphoneFlagsGlobal).Read<int>();
            flags |= (1 << GtaMemory.NewTxtMsgFeedBit) | (1 << GtaMemory.NewTxtMsgDrainBit);
            GlobalVariable.Get(GtaMemory.CellphoneFlagsGlobal).Write<int>(flags);

            Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Text_Arrive_Tone",
                          GetSoundSet(), true);

            return freeSlot;
        }

        public static bool Delete(int slotId)
        {
            if (!IsPoolSlot(slotId))
                return false;

            int targetSlot = GtaMemory.ArrayBase + slotId * GtaMemory.SlotSize;
            if (GlobalVariable.Get(targetSlot + 24).Read<int>() == GtaMemory.TxtMsgStateFree)
                return false;

            GlobalVariable.Get(targetSlot + 24).Write<int>(GtaMemory.TxtMsgStateFree);
            for (int r = 0; r <= 2; r++)
                GlobalVariable.Get(targetSlot + 99 + 1 + r).Write<int>(0);

            ReleaseMessageTextures(slotId);
            GxtInject.ReleaseSlot(slotId);
            return true;
        }

        public static void ReleaseAllTextures()
        {
            foreach (var pair in _slotTextures)
                foreach (string txd in pair.Value)
                    Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, txd);
            _slotTextures.Clear();
        }

        private static void GetPoolRange(out int start, out int end)
        {
            bool director = GlobalVariable.Get(GtaMemory.DirectorModeGlobal).Read<int>() != 0;
            start = director ? GtaMemory.TextMsgDirectorPoolStart : GtaMemory.TextMsgPoolStart;
            end = director ? GtaMemory.TextMsgDirectorPoolEnd : GtaMemory.TextMsgPoolEnd;
        }

        private static bool IsPoolSlot(int slot)
        {
            return (slot >= GtaMemory.TextMsgPoolStart && slot <= GtaMemory.TextMsgPoolEnd)
                || (slot >= GtaMemory.TextMsgDirectorPoolStart && slot <= GtaMemory.TextMsgDirectorPoolEnd);
        }

        private static int FindFreeSlot()
        {
            GetPoolRange(out int start, out int end);

            for (int i = start; i <= end; i++)
            {
                if (ReadState(i) == GtaMemory.TxtMsgStateFree)
                    return i;
            }

            int oldest = -1;
            for (int i = start; i <= end; i++)
            {
                int state = ReadState(i);
                if (state != GtaMemory.TxtMsgStateFree && state != GtaMemory.TxtMsgStateActive)
                    continue;
                if (oldest == -1 || CompareTimestamps(i, oldest) < 0)
                    oldest = i;
            }

            if (oldest != -1)
            {
                int slotBase = GtaMemory.ArrayBase + oldest * GtaMemory.SlotSize;
                for (int r = 0; r <= 2; r++)
                    GlobalVariable.Get(slotBase + 99 + 1 + r).Write<int>(0);
                ReleaseMessageTextures(oldest);
                GxtInject.ReleaseSlot(oldest);
            }
            return oldest;
        }

        private static int ReadState(int slot)
        {
            return GlobalVariable.Get(GtaMemory.ArrayBase + slot * GtaMemory.SlotSize + 24)
                                 .Read<int>();
        }

        private static int CompareTimestamps(int a, int b)
        {
            int baseA = GtaMemory.ArrayBase + a * GtaMemory.SlotSize;
            int baseB = GtaMemory.ArrayBase + b * GtaMemory.SlotSize;

            int yearA = GlobalVariable.Get(baseA + 23).Read<int>();
            int yearB = GlobalVariable.Get(baseB + 23).Read<int>();
            if (yearA != yearB) return yearA - yearB;

            int monthA = GlobalVariable.Get(baseA + 22).Read<int>();
            int monthB = GlobalVariable.Get(baseB + 22).Read<int>();
            if (monthA != monthB) return monthA - monthB;

            long secA = GlobalVariable.Get(baseA + 18).Read<int>()
                      + GlobalVariable.Get(baseA + 19).Read<int>() * 60L
                      + GlobalVariable.Get(baseA + 20).Read<int>() * 3600L
                      + GlobalVariable.Get(baseA + 21).Read<int>() * 86400L;
            long secB = GlobalVariable.Get(baseB + 18).Read<int>()
                      + GlobalVariable.Get(baseB + 19).Read<int>() * 60L
                      + GlobalVariable.Get(baseB + 20).Read<int>() * 3600L
                      + GlobalVariable.Get(baseB + 21).Read<int>() * 86400L;
            return secA.CompareTo(secB);
        }

        private static void ClearSlot(int slot)
        {
            int slotBase = GtaMemory.ArrayBase + slot * GtaMemory.SlotSize;
            for (int f = 25; f <= 31; f++)
                GlobalVariable.Get(slotBase + f).Write<int>(0);
            GlobalVariable.Get(slotBase + 49).Write<int>(0);         
            WriteString(slotBase + 50, "NULL", GtaMemory.ChunkFieldCapacity); 
            for (int r = 0; r <= 2; r++)
                GlobalVariable.Get(slotBase + 99 + 1 + r).Write<int>(0);
        }

        private static void RequestMessageTextures(int slot, string message)
        {
            var txds = ExtractTextureDicts(message);
            if (txds.Count == 0)
                return;

            foreach (string txd in txds)
                Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, txd, false);

            _slotTextures[slot] = txds;
        }

        private static void ReleaseMessageTextures(int slot)
        {
            if (!_slotTextures.TryGetValue(slot, out var txds))
                return;
            foreach (string txd in txds)
                Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, txd);
            _slotTextures.Remove(slot);
        }

        private static List<string> ExtractTextureDicts(string message)
        {
            var result = new List<string>();
            const string proto = "img://";
            int pos = 0;
            while ((pos = message.IndexOf(proto, pos, StringComparison.OrdinalIgnoreCase)) != -1)
            {
                pos += proto.Length;
                int end = pos;
                while (end < message.Length && message[end] != '/'
                       && message[end] != '\'' && message[end] != '"')
                    end++;
                if (end > pos)
                {
                    string txd = message.Substring(pos, end - pos);
                    if (!result.Contains(txd))
                        result.Add(txd);
                }
                pos = end;
            }
            return result;
        }

        private static string GetSoundSet()
        {
            if (GlobalVariable.Get(GtaMemory.PrologueGlobal).Read<int>() != 0)
                return "Phone_SoundSet_Prologue";

            switch (GlobalVariable.Get(GtaMemory.PhoneOwnerIndex).Read<int>())
            {
                case 0: return "Phone_SoundSet_Michael";
                case 1: return "Phone_SoundSet_Franklin";
                case 2: return "Phone_SoundSet_Trevor";
                default: return "Phone_SoundSet_Default";
            }
        }

        private static List<string> SplitMessage(string text, int maxBytes)
        {
            var chunks = new List<string>();
            var current = new StringBuilder();
            int currentBytes = 0;

            foreach (string atom in Tokenize(text))
            {
                int atomBytes = Encoding.UTF8.GetByteCount(atom);

                if (atomBytes > maxBytes)
                {
                    foreach (char c in atom)
                        AppendChar(chunks, current, ref currentBytes, c, maxBytes);
                    continue;
                }

                if (currentBytes + atomBytes > maxBytes)
                {
                    chunks.Add(current.ToString());
                    current.Clear();
                    currentBytes = 0;
                }

                current.Append(atom);
                currentBytes += atomBytes;
            }

            if (current.Length > 0)
                chunks.Add(current.ToString());

            return chunks;
        }

        private static void AppendChar(List<string> chunks, StringBuilder current,
                                       ref int currentBytes, char c, int maxBytes)
        {
            int b = Encoding.UTF8.GetByteCount(c.ToString());
            if (currentBytes + b > maxBytes)
            {
                chunks.Add(current.ToString());
                current.Clear();
                currentBytes = 0;
            }
            current.Append(c);
            currentBytes += b;
        }

        private static IEnumerable<string> Tokenize(string text)
        {
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '<' || c == '~')
                {
                    char close = c == '<' ? '>' : '~';
                    int end = text.IndexOf(close, i + 1);
                    if (end != -1)
                    {
                        yield return text.Substring(i, end - i + 1);
                        i = end + 1;
                        continue;
                    }
                }
                yield return c.ToString();
                i++;
            }
        }

        private static void WriteString(int globalIndex, string text, int maxSize)
        {
            IntPtr addr = GlobalVariable.Get(globalIndex).MemoryAddress;
            byte[] bytes = Encoding.UTF8.GetBytes(text + "\0");
            int length = Math.Min(bytes.Length, maxSize);
            Marshal.Copy(bytes, 0, addr, length);
            Marshal.WriteByte(addr, length - 1, 0x00);
        }
    }
}
