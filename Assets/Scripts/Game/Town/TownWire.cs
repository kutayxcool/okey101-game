using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>
    /// Ortak mahallenin hattı. Oyun masalarının bağlantısından (NetworkManager) ayrıdır: biri masadayken
    /// mahalle ötekiler için yürümeye devam eder. Kurucu dinler, arkadaşlar ona bağlanır.
    /// Önemli iletiler sırayla ve kayıpsız, konum ve ses çabuk ama güvencesiz gider.
    /// </summary>
    internal sealed class TownWire : IDisposable
    {
        internal const ushort DefaultPort = 7790;
        const int Chunk = 1000, Last = 1;

        sealed class Peer
        {
            public int Id;
            public NetworkConnection Line;
            public readonly Queue<byte[]> Out = new();
            public readonly List<byte> In = new();
        }

        NetworkDriver driver;
        NetworkPipeline sure;
        readonly List<Peer> peers = new();
        int next = 1;
        bool open;

        internal bool Host { get; private set; }
        internal bool Online { get; private set; }
        internal string Code { get; private set; }
        internal ushort Port { get; private set; }
        /// <summary>Kurucuda arkadaşın numarası (1, 2, …), arkadaşta 0: hat kuruldu.</summary>
        internal Action<int> Came;
        /// <summary>Hat koptu ya da kapandı.</summary>
        internal Action<int> Gone;
        internal Action<int, byte[]> Got;

        TownWire() { }

        // ---------- Açma ----------

        static NetworkSettings Settings()
        {
            var s = new NetworkSettings();
            // Semt kurulurken oyun bir iki saniye takılabilir: hat o sürede kopmuş sayılmasın.
            s.WithNetworkConfigParameters(connectTimeoutMS: 1000, maxConnectAttempts: 12, disconnectTimeoutMS: 20000, heartbeatTimeoutMS: 500);
            return s;
        }

        /// <summary>Mahalleyi açar: internette kodla, aynı ağda bağlantı noktasıyla.</summary>
        internal static async Task<TownWire> HostAsync(bool online, ushort port)
        {
            var w = new TownWire { Host = true, Online = online };
            var s = default(NetworkSettings);
            if (online)
            {
                var (data, code) = await RelayConnector.TownHostAsync();
                w.Code = code;
                s = Settings();
                s.WithRelayParameters(ref data);
            }
            else s = Settings();
            w.driver = NetworkDriver.Create(s);
            w.sure = w.driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            var at = NetworkEndpoint.AnyIpv4;
            // Aynı bilgisayarda iki mahalle açılabilsin diye dolu bağlantı noktası atlanır.
            for (int i = 0; i < 8; i++)
            {
                w.Port = online ? (ushort)0 : (ushort)(port + i);
                if (w.driver.Bind(at.WithPort(w.Port)) == 0) break;
            }
            if (!w.driver.Bound || w.driver.Listen() != 0)
            {
                w.driver.Dispose();
                throw new InvalidOperationException("Bağlantı noktası açılamadı.");
            }
            w.open = true;
            return w;
        }

        internal static async Task<TownWire> JoinAsync(string code, string address, ushort port)
        {
            var w = new TownWire { Online = code != null, Code = code, Port = port };
            NetworkEndpoint to;
            NetworkSettings s;
            if (code != null)
            {
                var data = await RelayConnector.TownJoinAsync(code);
                s = Settings();
                s.WithRelayParameters(ref data);
                to = data.Endpoint;
            }
            else
            {
                s = Settings();
                if (!NetworkEndpoint.TryParse(address, port, out to)) throw new InvalidOperationException("IPv4 adresini kontrol et.");
            }
            w.driver = NetworkDriver.Create(s);
            w.sure = w.driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            w.driver.Bind(NetworkEndpoint.AnyIpv4);
            w.peers.Add(new Peer { Id = 0, Line = w.driver.Connect(to) });
            w.open = true;
            return w;
        }

        /// <summary>Aynı ağdaki arkadaşın adresi; onun açtığı masaya bununla gidilir.</summary>
        internal string AddressOf(int peer)
        {
            var p = Find(peer);
            if (p == null || Online) return "";
            string at = driver.GetRemoteEndpoint(p.Line).ToString();
            int cut = at.LastIndexOf(':');
            return cut > 0 ? at.Substring(0, cut) : at;
        }

        Peer Find(int id) => peers.Find(p => p.Id == id);

        // ---------- Her kare ----------

        internal void Tick()
        {
            if (!open) return;
            driver.ScheduleUpdate().Complete();
            if (Host)
                for (var c = driver.Accept(); c.IsCreated; c = driver.Accept())
                {
                    var p = new Peer { Id = next++, Line = c };
                    peers.Add(p);
                    Came?.Invoke(p.Id);
                    if (!open) return;
                }
            NetworkEvent.Type what;
            while (open && (what = driver.PopEvent(out var line, out var reader, out var pipe)) != NetworkEvent.Type.Empty)
            {
                var p = peers.Find(x => x.Line == line);
                if (p == null) continue;
                if (what == NetworkEvent.Type.Connect) Came?.Invoke(p.Id);
                else if (what == NetworkEvent.Type.Disconnect) Lose(p);
                else if (what == NetworkEvent.Type.Data) Take(p, ref reader, pipe == sure);
            }
            if (!open) return;
            foreach (var p in peers) Flush(p);
        }

        void Take(Peer p, ref DataStreamReader reader, bool kept)
        {
            int n = reader.Length;
            if (n == 0) return;
            var buffer = new NativeArray<byte>(n, Allocator.Temp);
            reader.ReadBytes(buffer);
            var bytes = buffer.ToArray();
            buffer.Dispose();
            if (!kept) { Got?.Invoke(p.Id, bytes); return; }
            for (int i = 1; i < n; i++) p.In.Add(bytes[i]);
            if (p.In.Count > 4000000) { Close(p.Id); return; } // bozuk ya da kötü niyetli akış
            if ((bytes[0] & Last) == 0) return;
            var whole = p.In.ToArray();
            p.In.Clear();
            if (whole.Length > 0) Got?.Invoke(p.Id, whole);
        }

        // Pencere doluysa kalan parçalar sonraki kareye kalır; sıra bozulmaz.
        void Flush(Peer p)
        {
            while (p.Out.Count > 0 && driver.GetConnectionState(p.Line) == NetworkConnection.State.Connected)
            {
                if (!Write(p.Line, sure, p.Out.Peek())) return;
                p.Out.Dequeue();
            }
        }

        bool Write(NetworkConnection line, NetworkPipeline pipe, byte[] bytes)
        {
            if (driver.BeginSend(pipe, line, out var writer, bytes.Length) != 0) return false;
            var buffer = new NativeArray<byte>(bytes, Allocator.Temp);
            writer.WriteBytes(buffer);
            buffer.Dispose();
            return driver.EndSend(writer) >= 0;
        }

        internal void Send(int peer, byte[] message, bool quick = false)
        {
            var p = Find(peer);
            if (!open || p == null || message.Length == 0) return;
            if (quick)
            {
                if (driver.GetConnectionState(p.Line) == NetworkConnection.State.Connected) Write(p.Line, NetworkPipeline.Null, message);
                return;
            }
            for (int at = 0; at < message.Length; at += Chunk)
            {
                int n = Math.Min(Chunk, message.Length - at);
                var part = new byte[n + 1];
                part[0] = (byte)(at + n >= message.Length ? Last : 0);
                Buffer.BlockCopy(message, at, part, 1, n);
                p.Out.Enqueue(part);
            }
        }

        // ---------- Kapatma ----------

        void Lose(Peer p)
        {
            peers.Remove(p);
            Gone?.Invoke(p.Id);
        }

        /// <summary>Kurucu bir hattı kapatır (mahalle dolu, sürüm eski).</summary>
        internal void Close(int peer)
        {
            var p = Find(peer);
            if (!open || p == null) return;
            Flush(p);
            driver.ScheduleFlushSend(default).Complete();
            driver.Disconnect(p.Line);
            Lose(p);
        }

        public void Dispose()
        {
            if (!open) return;
            open = false;
            foreach (var p in peers) { Flush(p); driver.Disconnect(p.Line); }
            driver.ScheduleUpdate().Complete();
            peers.Clear();
            driver.Dispose();
        }
    }
}
