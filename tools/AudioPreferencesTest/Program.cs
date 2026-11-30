using System;
using System.Collections.Generic;
using System.IO;
using NORS.Common;
using NORS.Plugin;
using NORS.Plugin.Audio;
using UnityEngine;

internal static class Program
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static void Capture()
    {
        const int frame = NorsProtocol.FrameSamples;
        short expected = -32767;
        int frames = 0;
        var capture = new VoiceCapture();
        capture.OnFrame = (data, length, seq) =>
        {
            Check(seq == frames && length == RawCodec.WireBytes, "Unexpected frame sequence or size");
            for (int i = 0; i < length; i += 2)
                Check((short)(data[i] | data[i + 1] << 8) == expected, "Stale or mixed audio in frame");
            frames++;
        };

        NorsConfig.MicDevice.Value = "Headset";
        capture.SetActive(true);
        NorsConfig.MicDevice.Value = "usb";
        capture.SetActive(true);
        Microphone.Clip.Append(frame + frame / 2, -1f);
        capture.Tick(1f);
        Check(frames == 1 && capture.DeviceLabel.StartsWith("Headset@"), "Changed mic during transmission");

        capture.SetActive(false);
        Microphone.Clip.Append(frame, -1f);
        capture.SetActive(true);
        Check(capture.DeviceLabel.StartsWith("Desk USB@"), "Next press did not select requested mic");
        expected = 32767;
        Microphone.Clip.Append(frame / 2, 1f);
        capture.Tick(1f);
        Check(frames == 1, "Carried a partial frame across devices");
        Microphone.Clip.Append(frame, 1f);
        capture.Tick(1f);
        Check(frames == 2, "New mic did not produce audio");

        capture.SetActive(false);
        Microphone.Clip.Append(frame, 1f);
        capture.SetActive(true); // no idle Tick: discard both the partial frame and unkeyed samples
        expected = -32767;
        Microphone.Clip.Append(frame, -1f);
        capture.Tick(1f);
        Check(frames == 3, "Warm mic did not emit the first full keyed frame");
        capture.SetActive(false);
        NorsConfig.MicDevice.Value = "Desk USB";
        capture.SetActive(true);
        Check(string.Join(",", Microphone.Events) == "start:Headset,end:Headset,start:Desk USB",
              "Reopened mic for an unchanged or equivalent device");

        capture.SetActive(false);
        NorsConfig.MicDevice.Value = "";
        capture.SetActive(true);
        Check(capture.DeviceLabel.StartsWith("default@"), "Could not switch back to default");
        capture.Stop();
        Check(!capture.Capturing && Microphone.Clip == null, "Mission stop did not release microphone");
    }

    private static void Volumes(string path)
    {
        var v = new PlayerVolumes(path);
        v.Set(41, "Alpha", 0);
        Check(v.GetFor(0, "ALPHA") == 0 && v.Get("alpha") == 0, "Name-only slider missed saved mute");
        v.Set(0, "alpha", 0.5f);
        Check(Array.IndexOf(File.ReadAllLines(path), "41\t0.5\talpha") >= 0 && v.Count == 1,
              "Name-only edit did not update the unique ID row");
        v.SyncRoster(new List<RosterEntry> { new RosterEntry { SteamId = 41, Name = "Bravo" } });
        Check(v.Get("alpha") == 1 && v.Get("Bravo") == 0.5f, "Playback did not follow rename");
        v = new PlayerVolumes(path);
        v.Set(0, "BRAVO", 1f);
        v = new PlayerVolumes(path);
        Check(v.Count == 0 && v.GetFor(41, "Bravo") == 1 && v.Get("Bravo") == 1, "Reset did not persist");

        v.Set(41, "Twin", 0);
        v.SyncRoster(new List<RosterEntry> { new RosterEntry { SteamId = 72, Name = "TWIN" } });
        v.Set(0, "twin", 1);
        Check(v.GetFor(41, "Twin") == 0 && v.GetFor(72, "Twin") == 1, "Ignored roster name collision");
        v.Set(72, "TWIN", 0.25f);
        v = new PlayerVolumes(path);
        v.Set(0, "twin", 0.75f);
        Check(v.Get("Twin") == 0.75f && v.GetFor(0, "Twin") == 0.75f, "Name-only gain not applied");
        v.Set(0, "twin", 1);
        v = new PlayerVolumes(path);
        Check(v.Count == 2 && v.GetFor(41, "Twin") == 0 && v.GetFor(72, "Twin") == 0.25f,
              "Ambiguous name-only edit/reset changed an ID");
        Check(v.GetFor(0, "Twin") == 1 && v.Get("TWIN") == 1, "Ambiguous name selected an arbitrary ID");
        v.Set(72, "Twin", 1);
        Check(v.Get("Twin") == 0, "Clearing one saved ID hid the remaining unique ID");

        v.Set(0, "Relay", 0.25f);
        v = new PlayerVolumes(path);
        Check(v.Get("relay") == 0.25f, "Lost name-only preference on reload");
        v.Set(0, "Relay", 1);
        Check(new PlayerVolumes(path).Count == 1, "Name-only reset damaged saved preferences");
    }

    private static void AnonymousRoster(string path, ulong firstId)
    {
        var roster = new List<RosterEntry> {
            new RosterEntry { ClientId = 11, SteamId = firstId, Name = "Twin" },
            new RosterEntry { ClientId = 22, SteamId = 0, Name = "TWIN" }
        };
        var v = new PlayerVolumes(path);
        v.Set(41, "Twin", 0);
        var game = new List<RosterEntry> { roster[0] };
        v.SyncRoster(game); // last timer tick had only one pilot
        v.SetFromPanel(0, "TWIN", 1f, game, roster); // new callsign row clicked before next tick
        Check(new PlayerVolumes(path).GetFor(41, "Twin") == 0, "New panel row reset a different pilot's mute");
        Check(v.GetFor(0, "Twin") == 1, "Anonymous collision exposed saved mute; first ID " + firstId);
        v.Set(0, "Twin", 0.75f);
        v = new PlayerVolumes(path);
        roster.Reverse();
        v.SyncRoster(roster);
        Check(v.GetFor(41, "Twin") == 0 && v.GetFor(0, "Twin") == 0.75f && v.Get("Twin") == 0.75f,
              "Reloaded anonymous edit did not stay separate from ID 41");
        v.Set(0, "Twin", 1);
        v = new PlayerVolumes(path);
        v.SyncRoster(roster);
        Check(v.Count == 1 && v.GetFor(41, "Twin") == 0 && v.GetFor(0, "Twin") == 1,
              "Ambiguous reset did not preserve ID 41 on disk");

        roster.RemoveAt(1); // only the second (anonymous) participant remains
        v.SyncRoster(roster);
        Check(v.GetFor(0, "Twin") == 0, "Lone anonymous row did not resolve unique saved ID");
        v.Set(0, "Twin", 1);
        Check(new PlayerVolumes(path).Count == 0, "Unique name-only reset did not persist");
    }

    private static int Main()
    {
        string path = Path.GetTempFileName();
        int failures = 0;
        try
        {
            foreach (Action test in new Action[] { Capture, () => AnonymousRoster(path, 41),
                                                   () => AnonymousRoster(path, 0), () => Volumes(path) })
            {
                try { test(); }
                catch (Exception e) { Console.Error.WriteLine(e); failures++; }
            }
        }
        finally { File.Delete(path); }
        if (failures == 0) Console.WriteLine("PASS: microphone PTT transitions and persisted player volumes");
        return failures;
    }
}
