using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace WebcamStream
{
    /// <summary>
    /// Optional latency measurement. The sender draws its clock into each frame as a row of
    /// black and white blocks, and the viewer reads it from the decoded picture. The result
    /// covers encoding, network and decoding, not camera capture or the display.
    /// Turn on in the settings, or start both apps with -measureLatency.
    /// </summary>
    public class LatencyProbe
    {
        const int Bits = 32; // 24 bits of milliseconds and an 8 bit checksum
        const int Range = 1 << 24;

        readonly Color32[] blocks = new Color32[Bits];
        readonly List<int> samples = new List<int>();
        Texture2D stamp;
        RenderTexture strip;
        bool reading;
        int lastValue = -1;
        long clockOffset; // sender clock minus this clock
        long bestRoundTrip = long.MaxValue;

        internal static bool Forced; // set by the latency test scene
        internal static string LastReport;

        public static bool Enabled(WebcamStreamSettings settings) =>
            Forced || settings.measureLatency || Environment.GetCommandLineArgs().Contains("-measureLatency");

        static long Now => Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;

        static int Checksum(int value) => (value ^ value >> 8 ^ value >> 16 ^ 0x5A) & 0xFF;

        // Sender: draw the current time across the top of the frame.
        public void Stamp(RenderTexture frame)
        {
            if (stamp == null)
                stamp = new Texture2D(Bits, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };

            var value = (int)(Now % Range);
            var word = (uint)value << 8 | (uint)Checksum(value);
            for (var i = 0; i < Bits; i++)
                blocks[i] = (word >> (Bits - 1 - i) & 1) != 0 ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
            stamp.SetPixels32(blocks);
            stamp.Apply();

            var previous = RenderTexture.active;
            RenderTexture.active = frame;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, frame.width, frame.height, 0);
            Graphics.DrawTexture(new Rect(0, 0, frame.width, frame.width / Bits), stamp);
            GL.PopMatrix();
            RenderTexture.active = previous;
        }

        // Clock sync: the viewer pings, the sender answers with its own clock.
        public static SignalMessage Ping() =>
            new SignalMessage { type = "ping", data = Now.ToString(CultureInfo.InvariantCulture) };

        public static SignalMessage Pong(SignalMessage ping) =>
            new SignalMessage { type = "pong", data = ping.data, mid = Now.ToString(CultureInfo.InvariantCulture) };

        public void OnPong(SignalMessage pong)
        {
            if (!long.TryParse(pong.data, out var sent) || !long.TryParse(pong.mid, out var remote)) return;
            var now = Now;
            // The fastest exchange gives the most accurate offset.
            if (now - sent >= bestRoundTrip) return;
            bestRoundTrip = now - sent;
            clockOffset = remote - (sent + now) / 2;
        }

        // Viewer: call every frame with the decoded picture.
        public void Read(Texture picture)
        {
            if (reading || picture == null || bestRoundTrip == long.MaxValue) return;
            if (strip == null) strip = new RenderTexture(Bits, 2, 0, RenderTextureFormat.ARGB32);

            // The picture may arrive upside down, so copy both its top and bottom rows of blocks.
            var half = picture.width / (float)Bits / 2 / picture.height;
            var previous = RenderTexture.active;
            RenderTexture.active = strip;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, Bits, 2, 0);
            Graphics.DrawTexture(new Rect(0, 0, Bits, 1), picture, new Rect(0, half, 1, 0), 0, 0, 0, 0);
            Graphics.DrawTexture(new Rect(0, 1, Bits, 1), picture, new Rect(0, 1 - half, 1, 0), 0, 0, 0, 0);
            GL.PopMatrix();
            RenderTexture.active = previous;

            var seen = Now + clockOffset; // taken now, so the readback delay is not counted
            reading = true;
            AsyncGPUReadback.Request(strip, 0, TextureFormat.RGBA32, request =>
            {
                reading = false;
                if (request.hasError) return;
                var pixels = request.GetData<Color32>();
                if (!Decode(pixels, 0, out var value) && !Decode(pixels, Bits, out value)) return;
                if (value == lastValue) return; // only the first sight of a frame counts
                lastValue = value;
                var delay = (int)(((seen - value) % Range + Range) % Range);
                if (delay < 10000) samples.Add(delay);
            });
        }

        static bool Decode(Unity.Collections.NativeArray<Color32> pixels, int start, out int value)
        {
            uint word = 0;
            for (var i = 0; i < Bits; i++) word = word << 1 | (pixels[start + i].g > 127 ? 1u : 0u);
            value = (int)(word >> 8);
            return Checksum(value) == (word & 0xFF);
        }

        /// <summary>Summary of the samples since the last call, for the log.</summary>
        public string Report()
        {
            if (samples.Count == 0) return ", latency: no samples";
            samples.Sort();
            var text = $", latency ms median: {samples[samples.Count / 2]}, p95: {samples[(samples.Count - 1) * 95 / 100]}"
                + $", min: {samples[0]}, max: {samples[samples.Count - 1]}, samples: {samples.Count}"
                + $", clock sync round trip ms: {bestRoundTrip}";
            samples.Clear();
            LastReport = text.TrimStart(',', ' ');
            return text;
        }

        public void Release()
        {
            if (strip != null) strip.Release();
        }
    }
}
