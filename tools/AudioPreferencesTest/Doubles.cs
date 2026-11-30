using System;
using System.Collections.Generic;

namespace NORS.Plugin
{
    internal static class NorsConfig
    {
        internal static class MicDevice { public static string Value; }
    }

    internal static class NorsPlugin
    {
        internal static class Log
        {
            public static void LogInfo(string message) { }
            public static void LogWarning(string message) { }
            public static void LogError(string message) { throw new Exception(message); }
        }
    }
}

namespace UnityEngine
{
    internal static class Time { public static float unscaledTime => 0f; }
    internal static class Mathf
    {
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int Clamp(int n, int min, int max) => Math.Max(min, Math.Min(max, n));
    }

    internal class AudioClip
    {
        private readonly float[] _data;
        public int frequency { get; }
        public int samples => _data.Length;
        public int Position { get; private set; }

        public AudioClip(int rate) { frequency = rate; _data = new float[rate]; }
        public void Append(int count, float sample)
        {
            for (int i = 0; i < count; i++)
            {
                _data[Position] = sample;
                Position = (Position + 1) % samples;
            }
        }
        public void GetData(float[] buffer, int offset) => Array.Copy(_data, offset, buffer, 0, buffer.Length);
    }

    internal static class Microphone
    {
        public static readonly string[] devices = { "Headset", "Desk USB" };
        public static readonly List<string> Events = new List<string>();
        private static string _device;
        public static AudioClip Clip { get; private set; }
        public static void GetDeviceCaps(string device, out int min, out int max) { min = max = 0; }
        public static AudioClip Start(string device, bool loop, int seconds, int rate)
        {
            if (Clip != null) throw new InvalidOperationException("Old microphone still open");
            Events.Add("start:" + device);
            _device = device;
            return Clip = new AudioClip(rate);
        }
        public static int GetPosition(string device)
        {
            if (device != _device || Clip == null) throw new InvalidOperationException("Wrong device");
            return Clip.Position;
        }
        public static void End(string device)
        {
            GetPosition(device);
            Events.Add("end:" + device);
            Clip = null;
        }
    }
}
