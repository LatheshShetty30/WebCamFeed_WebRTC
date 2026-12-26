using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace WebcamStream
{
    /// <summary>
    /// The viewer broadcasts a query and the sender replies directly to it. Doing it this
    /// way round means Android never has to receive broadcast packets (no multicast lock).
    /// </summary>
    static class Discovery
    {
        const string QueryPrefix = "WEBCAMSTREAM?1:";
        const string ReplyPrefix = "WEBCAMSTREAM!1:";

        public static UdpClient StartResponder(int discoveryPort, int signalingPort, string key)
        {
            var udp = new UdpClient(discoveryPort);
            Task.Run(async () =>
            {
                while (true)
                {
                    try
                    {
                        var request = await udp.ReceiveAsync();
                        var query = Encoding.ASCII.GetString(request.Buffer);
                        if (query.Length > 64 || !query.StartsWith(QueryPrefix)) continue;
                        var nonce = query.Substring(QueryPrefix.Length);
                        var reply = Encoding.ASCII.GetBytes(
                            ReplyPrefix + signalingPort + ":" + Proof(key, nonce, signalingPort));
                        await udp.SendAsync(reply, reply.Length, request.RemoteEndPoint);
                    }
                    catch (ObjectDisposedException) { return; }
                    catch (SocketException) { } // for example, the peer went away
                }
            });
            return udp;
        }

        /// <summary>Returns the first sender that answers, or null after the timeout.</summary>
        public static async Task<IPEndPoint> Find(int discoveryPort, string key, int timeoutMs)
        {
            using (var udp = new UdpClient(0))
            {
                udp.EnableBroadcast = true;
                var nonce = SignalConnection.NewNonce();
                var query = Encoding.ASCII.GetBytes(QueryPrefix + nonce);
                foreach (var target in Targets())
                {
                    try { udp.Send(query, query.Length, new IPEndPoint(target, discoveryPort)); }
                    catch (SocketException) { }
                }

                var timeout = Task.Delay(timeoutMs);
                while (true)
                {
                    try
                    {
                        var receive = udp.ReceiveAsync();
                        if (await Task.WhenAny(receive, timeout) == timeout) return null;
                        var response = await receive;
                        var text = Encoding.ASCII.GetString(response.Buffer);
                        if (!text.StartsWith(ReplyPrefix)) continue;
                        var parts = text.Substring(ReplyPrefix.Length).Split(':');
                        if (parts.Length == 2 && int.TryParse(parts[0], out var port) && port > 0 && port <= 65535
                            && parts[1] == Proof(key, nonce, port))
                            return new IPEndPoint(response.RemoteEndPoint.Address, port);
                    }
                    catch (SocketException) { }
                }
            }
        }

        static string Proof(string key, string nonce, int port)
        {
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key)))
                return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes("discovery\n" + nonce + "\n" + port)));
        }

        static IEnumerable<IPAddress> Targets()
        {
            // Loopback covers PCVR, where sender and viewer share one PC.
            var targets = new List<IPAddress> { IPAddress.Loopback, IPAddress.Broadcast };
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    foreach (var unicast in nic.GetIPProperties().UnicastAddresses)
                    {
                        if (unicast.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        var ip = unicast.Address.GetAddressBytes();
                        var mask = unicast.IPv4Mask?.GetAddressBytes();
                        if (mask == null || mask.Length != 4) continue;
                        for (var i = 0; i < 4; i++) ip[i] |= (byte)~mask[i];
                        targets.Add(new IPAddress(ip));
                    }
                }
            }
            catch (Exception e)
            {
                Debug.Log("[WebcamStream] Could not list network interfaces: " + e.Message);
            }
            return targets;
        }
    }
}
