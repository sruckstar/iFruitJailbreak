using System;
using System.Collections.Generic;
using GTA.Native;

namespace iFruitJailbreak
{
    /// <summary>
    /// Keeps non-resident icon texture dictionaries (DIA_*, HC_N_*, WEB_*)
    /// streamed in while at least one contact or dialer number uses them.
    /// CHAR_* dictionaries are resident and never need requesting.
    /// </summary>
    internal static class IconTextures
    {
        private static readonly Dictionary<string, int> _refs =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        internal static bool NeedsRequest(string icon)
        {
            return !string.IsNullOrEmpty(icon) &&
                   !icon.StartsWith("CHAR_", StringComparison.OrdinalIgnoreCase);
        }

        internal static void Request(string icon)
        {
            if (!NeedsRequest(icon))
                return;

            int count;
            _refs.TryGetValue(icon, out count);
            _refs[icon] = count + 1;
            if (count == 0)
                Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, icon, false);
        }

        internal static void Release(string icon)
        {
            if (!NeedsRequest(icon))
                return;

            int count;
            if (!_refs.TryGetValue(icon, out count))
                return;

            if (count <= 1)
            {
                _refs.Remove(icon);
                Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, icon);
            }
            else
            {
                _refs[icon] = count - 1;
            }
        }
    }
}
