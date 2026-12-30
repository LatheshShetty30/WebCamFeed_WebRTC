using System;
using System.Collections.Generic;
using System.Globalization;
using Unity.WebRTC;

namespace WebcamStream
{
    /// <summary>
    /// Delay of each stage from the WebRTC statistics, averaged over the time since the last
    /// call. Use one per connection, because the counters start again with each one.
    /// </summary>
    class StageStats
    {
        readonly Dictionary<string, double> previous = new Dictionary<string, double>();

        public string Sender(RTCStatsReport report)
        {
            var text = "";
            foreach (var stats in report.Stats.Values)
            {
                if (stats.Type != RTCStatsType.OutboundRtp) continue;
                text += Average(stats, "encode ms", "totalEncodeTime", "framesEncoded")
                    + Average(stats, "send queue ms", "totalPacketSendDelay", "packetsSent")
                    + Value(stats, "resolution", "frameWidth") + Value(stats, "x", "frameHeight")
                    + Value(stats, "encoder", "encoderImplementation")
                    + Value(stats, "limited by", "qualityLimitationReason");
            }
            return text;
        }

        public string Viewer(RTCStatsReport report)
        {
            var text = "";
            foreach (var stats in report.Stats.Values)
            {
                if (stats.Type == RTCStatsType.InboundRtp)
                {
                    text += Average(stats, "receive to decoded ms", "totalProcessingDelay", "framesDecoded")
                        + Average(stats, "jitter buffer ms", "jitterBufferDelay", "jitterBufferEmittedCount")
                        + Average(stats, "decode ms", "totalDecodeTime", "framesDecoded")
                        + Milliseconds(stats, "jitter ms", "jitter")
                        + Value(stats, "decoder", "decoderImplementation");
                }
                else if (stats.Type == RTCStatsType.CandidatePair && Get(stats, "nominated") is bool used && used)
                {
                    text += Milliseconds(stats, "network rtt ms", "currentRoundTripTime");
                }
            }
            return text;
        }

        static object Get(RTCStats stats, string name) =>
            stats.Dict.TryGetValue(name, out var value) ? value : null;

        static string Value(RTCStats stats, string label, string name)
        {
            var value = Get(stats, name);
            if (value == null) return "";
            return label == "x" ? "x" + value : $", {label}: {value}";
        }

        static string Format(string label, double seconds) =>
            string.Format(CultureInfo.InvariantCulture, ", {0}: {1:0.0}", label, seconds * 1000);

        static string Milliseconds(RTCStats stats, string label, string name)
        {
            var value = Get(stats, name);
            return value == null ? "" : Format(label, Convert.ToDouble(value));
        }

        // The statistics hold running totals, so divide what was added since the last call.
        string Average(RTCStats stats, string label, string total, string count)
        {
            var sum = Get(stats, total);
            var items = Get(stats, count);
            if (sum == null || items == null) return "";

            previous.TryGetValue(label + " sum", out var lastSum);
            previous.TryGetValue(label + " items", out var lastItems);
            var newSum = previous[label + " sum"] = Convert.ToDouble(sum);
            var newItems = previous[label + " items"] = Convert.ToDouble(items);
            return newItems > lastItems ? Format(label, (newSum - lastSum) / (newItems - lastItems)) : "";
        }
    }
}
