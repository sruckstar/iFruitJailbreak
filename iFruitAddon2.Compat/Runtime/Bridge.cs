using System.Runtime.CompilerServices;
using GTA;
using GTA.Native;
using Jb = iFruitJailbreak;

namespace iFruitAddon2.Runtime
{
    /// <summary>
    /// Every call into iFruit Jailbreak goes through here, and nowhere else.
    /// </summary>
    /// <remarks>
    /// If "iFruit Jailbreak.dll" is missing, the FileNotFoundException is
    /// raised when the JIT compiles a method that mentions one of its types -
    /// that is, BEFORE the body of that method runs, so a try/catch inside the
    /// same method cannot see it. NoInlining keeps each of these a separate
    /// compilation, which moves the failure to the call site, where the
    /// caller's try/catch (ShimRuntime.Fail) does see it. The same goes for
    /// the TypeInitializationException GtaMemory throws on an unsupported
    /// game version.
    /// </remarks>
    internal static class Bridge
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int AddContact(string name, string icon)
        {
            return Jb.appContacts.AddContact(name, icon, true, -1, true);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void RemoveContact(int slot)
        {
            Jb.appContacts.RemoveContact(slot);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void SetCallBehaviour(int slot, int dialTimeoutMs, bool busy)
        {
            Jb.appContacts.SetDialTimeout(slot, dialTimeoutMs);
            Jb.appContacts.SetBusy(slot, busy);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void UpdateContacts()
        {
            Jb.appContacts.Update();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool JustConnected(int slot)
        {
            return Jb.appContacts.JustConnected(slot);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool IsInCall(int slot)
        {
            return Jb.appContacts.IsInCall(slot);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int ActiveCallSlot()
        {
            return Jb.appContacts.ActiveCallSlot;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void EndCall()
        {
            Jb.appContacts.EndCall();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int PhoneScaleformHandle()
        {
            return GlobalVariable.Get(Jb.GtaMemory.PhoneScaleformHandleGlobal).Read<int>();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int PhoneState()
        {
            return GlobalVariable.Get(Jb.GtaMemory.PhoneStateGlobal).Read<int>();
        }

        /// <summary>
        /// Puts the phone away unless it is in a call or dialing - those
        /// belong to whoever placed them, not to the mod asking to close.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void PutPhoneAway()
        {
            var state = GlobalVariable.Get(Jb.GtaMemory.PhoneStateGlobal);
            int current = state.Read<int>();

            if (current <= Jb.GtaMemory.PhoneStateHomeScreen ||
                current == Jb.GtaMemory.PhoneStateInCall ||
                current == Jb.GtaMemory.PhoneStateDialing)
                return;

            state.Write<int>(Jb.GtaMemory.PhoneStateHomeScreen);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void PollCompatCheck()
        {
            Jb.AddonCompatCheck.Poll();
        }
    }
}
