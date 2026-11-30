using System;
using NORS.Common;
using NORS.Plugin;
using NORS.Plugin.Comms;
using NORS.Plugin.UI;

internal static class Program
{
    private static int _checks;
    private static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        _checks++;
    }

    private static void Main()
    {
        const int freq = 251000;
        var stack = new RadioSet();
        var first = new Radio { FreqKHz = freq, Mod = Modulation.AM };
        var keyed = new Radio { FreqKHz = freq, Mod = Modulation.FM, Secure = false };
        var other = new Radio { FreqKHz = freq, Mod = Modulation.FM };
        keyed.SetCrypto("tower");
        other.SetCrypto("flight");
        stack.Radios.AddRange(new[] { first, keyed, other });
        Radio Pick(byte id) => stack.FindReceiver(freq, Modulation.FM, id);

        Check(Pick(0) == keyed, "clear RX ignores local passcode");
        Check(Pick(1) == keyed, "faction RX ignores local passcode and Secure");
        Check(Pick(other.KeyId) == other, "prefer matching modulation and key together");
        keyed.SetCrypto(other.Crypto);
        Check(Pick(other.KeyId) == keyed, "duplicate matches select the first");
        keyed.Rx = false;
        Check(Pick(other.KeyId) == other, "ignore RX off");
        keyed.Rx = true;
        keyed.Mod = Modulation.Disabled;
        Check(Pick(other.KeyId) == other, "ignore disabled");
        keyed.Mod = Modulation.FM;
        keyed.FreqKHz++;
        Check(Pick(other.KeyId) == other, "ignore different frequency");
        other.Rx = false;
        Check(Pick(other.KeyId) == first, "no full match retains first tuned radio for feedback");
        Check(Pick(0) == first, "wrong modulation still reaches legacy garble path");
        first.Rx = false;
        Check(Pick(0) == null, "no monitored receiver");

        var panel = new RadioPanel { TextFieldFocused = true };
        Check(GameInput.RadioKeysBlocked(panel), "typing blocks radio keys");
        panel.TextFieldFocused = false;
        Check(!GameInput.RadioKeysBlocked(panel), "focus loss restores radio keys");
        CursorManager.Chat = true;
        Check(GameInput.RadioKeysBlocked(panel), "game chat still blocks");
        CursorManager.Chat = false;
        Check(!GameInput.RadioKeysBlocked(null), "no panel or chat does not block");
        Console.WriteLine("PASS: " + _checks + " radio control checks");
    }
}
