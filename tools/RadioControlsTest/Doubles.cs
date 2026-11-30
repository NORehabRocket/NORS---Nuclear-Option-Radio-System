using NORS.Common;

namespace NORS.Plugin
{
    internal enum CursorFlags { Chat }
    internal static class CursorManager
    {
        public static bool Chat;
        public static bool GetFlag(CursorFlags flag) => Chat;
    }

    namespace UI
    {
        internal class RadioPanel { public bool TextFieldFocused; }
    }

    internal class Entry<T> { public T Value { get; set; } }
    // LoadFromConfig is linked with RadioSet; these cases build their own radio stacks.
#pragma warning disable CS0649
    internal static class NorsConfig
    {
        public static Entry<float> Radio1Freq, Radio2Freq, Radio3Freq, Radio4Freq, Radio5Freq, Radio6Freq;
        public static Entry<Modulation> Radio1Mod, Radio2Mod, Radio3Mod, Radio4Mod, Radio5Mod, Radio6Mod;
        public static Entry<string> Radio1Crypto, Radio2Crypto, Radio3Crypto, Radio4Crypto, Radio5Crypto, Radio6Crypto;
        public static Entry<bool> FactionSecureByDefault;
    }
#pragma warning restore CS0649
}
