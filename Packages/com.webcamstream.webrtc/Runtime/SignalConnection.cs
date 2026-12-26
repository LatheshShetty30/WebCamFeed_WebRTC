using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEngine;

namespace WebcamStream
{
    [Serializable]
    public class SignalMessage
    {
        public string type;      // hello, join, offer, answer, ice
        public string nonce;     // hello and join only
        public string data;      // SDP or ICE candidate
        public string mid;
        public int mLine;
        public string mac;
    }

    /// <summary>
    /// Length-prefixed JSON over TCP. After the hello, every message carries an HMAC over
    /// both sides' nonces, the direction and a sequence number, so a peer without the
    /// pairing key cannot join, and messages (including SDP fingerprints) cannot be
    /// altered or replayed.
    /// </summary>
    public class SignalConnection : IDisposable
    {
        const int MaxMessageBytes = 64 * 1024;

        readonly TcpClient client;
        readonly NetworkStream stream;
        readonly byte[] key;
        readonly bool isSender;
        readonly ConcurrentQueue<SignalMessage> inbox = new ConcurrentQueue<SignalMessage>();
        readonly BlockingCollection<byte[]> outbox = new BlockingCollection<byte[]>();
        string senderNonce = "";
        string viewerNonce = "";
        int sendSequence;
        int receiveSequence;
        volatile bool closed;

        public bool Closed => closed;
        /// <summary>True once the peer has proven it holds the pairing key.</summary>
        public bool Authenticated { get; private set; }
        public DateTime CreatedUtc { get; } = DateTime.UtcNow;

        public SignalConnection(TcpClient client, string pairingKey, bool isSender)
        {
            this.client = client;
            this.isSender = isSender;
            key = Encoding.UTF8.GetBytes(pairingKey);
            client.NoDelay = true;
            client.SendTimeout = 5000;
            stream = client.GetStream();
            new Thread(ReadLoop) { IsBackground = true }.Start();
            new Thread(WriteLoop) { IsBackground = true }.Start();
        }

        public static string NewNonce()
        {
            var bytes = new byte[16];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

        public void SendHello()
        {
            senderNonce = NewNonce();
            Enqueue(new SignalMessage { type = "hello", nonce = senderNonce });
        }

        public void Send(SignalMessage message)
        {
            if (message.type == "join") viewerNonce = message.nonce = NewNonce();
            message.mac = Sign(message, isSender, sendSequence++);
            Enqueue(message);
        }

        /// <summary>Call from the main thread. Drops the connection on a bad message.</summary>
        public bool TryReceive(out SignalMessage message)
        {
            if (closed || !inbox.TryDequeue(out message))
            {
                message = null;
                return false;
            }

            // The viewer accepts exactly one unsigned hello; everything else must verify.
            if (!isSender && senderNonce.Length == 0)
            {
                if (message.type == "hello" && !string.IsNullOrEmpty(message.nonce))
                {
                    senderNonce = message.nonce;
                    return true;
                }
                Dispose();
                message = null;
                return false;
            }

            if (message.type == "join" && isSender && viewerNonce.Length == 0)
                viewerNonce = message.nonce ?? "";

            if (!FixedTimeEquals(message.mac, Sign(message, !isSender, receiveSequence++)))
            {
                Debug.LogWarning("[WebcamStream] Rejected a signaling message: pairing key mismatch or tampering.");
                Dispose();
                message = null;
                return false;
            }

            Authenticated = true;
            return true;
        }

        string Sign(SignalMessage m, bool fromSender, int sequence)
        {
            // Each field is length-prefixed so content cannot shift from one field to another.
            var text = new StringBuilder();
            foreach (var field in new[] { senderNonce, viewerNonce, fromSender ? "S" : "V",
                         sequence.ToString(), m.type, m.data, m.mid, m.mLine.ToString() })
                text.Append(field?.Length ?? 0).Append(':').Append(field);
            using (var hmac = new HMACSHA256(key))
                return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())));
        }

        static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || a.Length != b.Length) return false;
            var difference = 0;
            for (var i = 0; i < a.Length; i++) difference |= a[i] ^ b[i];
            return difference == 0;
        }

        void Enqueue(SignalMessage message)
        {
            if (closed) return;
            var body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(message));
            var frame = new byte[body.Length + 4];
            frame[0] = (byte)(body.Length >> 24);
            frame[1] = (byte)(body.Length >> 16);
            frame[2] = (byte)(body.Length >> 8);
            frame[3] = (byte)body.Length;
            Buffer.BlockCopy(body, 0, frame, 4, body.Length);
            try { outbox.Add(frame); }
            catch (InvalidOperationException) { }
        }

        void WriteLoop()
        {
            try
            {
                foreach (var frame in outbox.GetConsumingEnumerable())
                    stream.Write(frame, 0, frame.Length);
            }
            catch (Exception e) when (e is IOException || e is ObjectDisposedException) { }
            Dispose();
        }

        void ReadLoop()
        {
            try
            {
                var header = new byte[4];
                while (!closed)
                {
                    ReadExactly(header);
                    var length = header[0] << 24 | header[1] << 16 | header[2] << 8 | header[3];
                    if (length <= 0 || length > MaxMessageBytes) break;
                    var body = new byte[length];
                    ReadExactly(body);
                    if (inbox.Count >= 32) break;
                    var message = JsonUtility.FromJson<SignalMessage>(Encoding.UTF8.GetString(body));
                    if (message == null) break;
                    inbox.Enqueue(message);
                }
            }
            catch (Exception e) when (e is IOException || e is ObjectDisposedException || e is ArgumentException) { }
            Dispose();
        }

        void ReadExactly(byte[] buffer)
        {
            var offset = 0;
            while (offset < buffer.Length)
            {
                var read = stream.Read(buffer, offset, buffer.Length - offset);
                if (read <= 0) throw new IOException("Connection closed");
                offset += read;
            }
        }

        public void Dispose()
        {
            if (closed) return;
            closed = true;
            outbox.CompleteAdding();
            client.Close();
        }
    }
}
