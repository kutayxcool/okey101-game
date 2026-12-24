using System;
using System.Linq;
using System.Threading.Tasks;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

namespace Okey.Game
{
    /// <summary>
    /// Internet play via Unity Relay ("Masa Kodu"). Only prepares the existing UnityTransport with Relay data;
    /// the LAN direct-IP path and the host-authoritative Session/Match flow stay untouched.
    /// </summary>
    public static class RelayConnector
    {
        public const int MaxRemotePlayers = 3; // 4 seats including host
        internal const string BadCode = "Geçersiz masa kodu";
        const string Protocol = "dtls";

        public static string NormalizeCode(string code) =>
            new string((code ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();

        public static bool LooksLikeCode(string code) =>
            code.Length >= 6 && code.Length <= 12 && code.All(char.IsLetterOrDigit);

        public static async Task EnsureSignedInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        /// <summary>Creates a Relay allocation for 3 remote clients and returns the join code.</summary>
        public static async Task<string> HostAsync(UnityTransport transport)
        {
            await EnsureSignedInAsync();
            var alloc = await RelayService.Instance.CreateAllocationAsync(MaxRemotePlayers);
            string code = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);
            var ep = Endpoint(alloc.ServerEndpoints);
            transport.SetRelayServerData(ep.Host, (ushort)ep.Port, alloc.AllocationIdBytes, alloc.Key,
                alloc.ConnectionData, null, true);
            return NormalizeCode(code);
        }

        public static async Task JoinAsync(UnityTransport transport, string code)
        {
            await EnsureSignedInAsync();
            var alloc = await RelayService.Instance.JoinAllocationAsync(code);
            var ep = Endpoint(alloc.ServerEndpoints);
            transport.SetRelayServerData(ep.Host, (ushort)ep.Port, alloc.AllocationIdBytes, alloc.Key,
                alloc.ConnectionData, alloc.HostConnectionData, true);
        }

        // Ortak mahalle masalardan ayrı bir hat kullanır (TownWire); kendi relay odası vardır.
        internal static async Task<(RelayServerData data, string code)> TownHostAsync()
        {
            await EnsureSignedInAsync();
            var alloc = await RelayService.Instance.CreateAllocationAsync(MaxRemotePlayers);
            string code = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);
            var ep = Endpoint(alloc.ServerEndpoints);
            return (new RelayServerData(ep.Host, (ushort)ep.Port, alloc.AllocationIdBytes, alloc.ConnectionData, alloc.ConnectionData, alloc.Key, true), NormalizeCode(code));
        }

        internal static async Task<RelayServerData> TownJoinAsync(string code)
        {
            await EnsureSignedInAsync();
            var alloc = await RelayService.Instance.JoinAllocationAsync(code);
            var ep = Endpoint(alloc.ServerEndpoints);
            return new RelayServerData(ep.Host, (ushort)ep.Port, alloc.AllocationIdBytes, alloc.ConnectionData, alloc.HostConnectionData, alloc.Key, true);
        }

        static RelayServerEndpoint Endpoint(System.Collections.Generic.List<RelayServerEndpoint> endpoints) =>
            endpoints?.FirstOrDefault(e => e.ConnectionType == Protocol)
            ?? throw new InvalidOperationException("Relay DTLS uç noktası bulunamadı.");

        /// <summary>Maps UGS/Relay exceptions to clear Turkish messages.</summary>
        public static string Describe(Exception e)
        {
            e = e is AggregateException agg && agg.InnerException != null ? agg.InnerException : e;
            if (e is RelayServiceException relay)
            {
                string reason = relay.Reason.ToString();
                if (reason.Contains("JoinCode") || reason.Contains("NotFound") || reason.Contains("InvalidRequest"))
                    return BadCode;
                if (reason.Contains("Full") || reason.Contains("Capacity"))
                    return "Masa dolu";
                if (reason.Contains("Network") || reason.Contains("Transport"))
                    return "İnternet bağlantısı yok veya sunucuya ulaşılamıyor.";
                return "Relay hatası: " + reason;
            }
            if (e is AuthenticationException || e is RequestFailedException || e is ServicesInitializationException)
                return "Çevrim içi servislere bağlanılamadı. İnternet bağlantınızı kontrol edin.";
            return "Bağlantı kurulamadı: " + e.Message;
        }
    }
}
