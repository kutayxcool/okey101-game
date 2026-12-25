using Unity.Netcode;
using UnityEngine;
using Okey.Core;

namespace Okey.Game
{
    public sealed class Session : NetworkBehaviour, IMatchOutput
    {
        Match match;
        internal Match Host => match; // yalnızca kurucuda dolu (hareket kaydı kullanır)
        Bootstrap app;
        readonly float[] lastLook = new float[RoomRules.MaxSeats];

        public override void OnNetworkSpawn()
        {
            app = Bootstrap.Current;
            app.link = this;
            if (IsServer)
            {
                bool career = CareerMode.AtTable;
                match = new Match(this, career ? RuleMode.Strict : app.settings.mode,
                    career ? CareerMode.AtRematch ? Okey.Core.Bot.Difficulty.Hard : Okey.Core.Bot.Difficulty.Normal : app.settings.difficulty,
                    new System.Random(), app.CareerRules ?? app.settings.rules);
                if (career && CareerMode.GuestAtTable is { } guest) match.Guest = guest;
                NetworkManager.OnClientDisconnectCallback += Lost;
            }
            HelloRpc(app.settings.name.Trim(), app.settings.avatar, app.settings.finishMove, app.settings.look,
                CareerMode.AtTable ? CareerMode.PocketAtTable
                    : (int)System.Math.Min(int.MaxValue, app.Stats?.CurrentBalance ?? StakeLedger.DefaultStartingWallet), Settings.SeatKey);
        }

        public override void OnNetworkDespawn()
        {
            if (match != null) NetworkManager.OnClientDisconnectCallback -= Lost;
            if (app) app.link = null;
        }

        void Lost(ulong id)
        {
            if (IsSpawned && !NetworkManager.ShutdownInProgress) match.Leave(id);
        }

        void Update()
        {
            if (IsSpawned && IsServer) { long t = FrameProbe.Start(); match.Tick(app.autoStart); FrameProbe.Stop(0, t); }
        }

        internal const string Refusal = "Ad kullanımda, masa dolu veya oyun başladı.", Elsewhere = "Masaya başka bir yerden bağlandın.";

        [Rpc(SendTo.Server)]
        void HelloRpc(string player, int avatar, int finishMove, int look, int wallet, string key, RpcParams rpc = default)
        {
            var sender = rpc.Receive.SenderClientId;
            if (key != null && key.Length > 64) key = null;
            if (!match.Join(sender, player, avatar, finishMove, look, wallet, key))
                NetworkManager.DisconnectClient(sender, Refusal);
        }

        /// <summary>Masadan kendi isteğiyle kalkan oyuncu haber verir: koltuğu beklenmez.</summary>
        [Rpc(SendTo.Server)]
        internal void ByeRpc(RpcParams rpc = default) => match.Bye(rpc.Receive.SenderClientId);

        void IMatchOutput.Drop(ulong id)
        {
            if (NetworkManager.ConnectedClients.ContainsKey(id)) NetworkManager.DisconnectClient(id, Elsewhere);
        }

        public void Send(Intent kind, int value = 0, int[] ids = null, Group[] groups = null,
            int seat = -1, int sub = -1, float x = 0, float z = 0, string text = null)
        {
            IntentRpc(JsonUtility.ToJson(new Command
            {
                kind = kind, value = value, seat = seat, sub = sub, x = x, z = z, text = text, ids = ids, groups = groups
            }));
        }

        [Rpc(SendTo.Server)]
        void IntentRpc(string json, RpcParams rpc = default)
        {
            if (string.IsNullOrEmpty(json) || json.Length > 8192) return;
            Command cmd;
            try { cmd = JsonUtility.FromJson<Command>(json); }
            catch (System.ArgumentException) { return; }
            match.Handle(match.Seat(rpc.Receive.SenderClientId), cmd);
        }

        float IMatchOutput.Now => Time.time;
        void IMatchOutput.Log(string message) => Debug.Log(message);
        void IMatchOutput.Animate(GameEvent e) => AnimateRpc(e.Kind, e.Seat, e.MeldIndex ?? -1, e.Message);
        void IMatchOutput.Deliver(ulong id, Snapshot state) => ViewRpc(JsonUtility.ToJson(state), RpcTarget.Single(id, RpcTargetUse.Temp));
        void IMatchOutput.Notify(ulong id, string message) => NoticeRpc(message, RpcTarget.Single(id, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void ViewRpc(string json, RpcParams rpc = default) { long t = FrameProbe.Start(); app.Receive(JsonUtility.FromJson<Snapshot>(json)); FrameProbe.Stop(1, t); }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void NoticeRpc(string message, RpcParams rpc = default) => app.Toast(message);

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        internal void AnimateRpc(EventKind kind, int seat, int meld, string message)
        {
            if (kind == EventKind.Chat)
            {
                app.ShowChat(seat, message);
                return;
            }
            if (kind == EventKind.Emote)
            {
                if (message == Match.CemalReplyTag) app.ShowCemalReply(seat, meld);
                else app.ShowEmote(seat, meld);
                return;
            }
            if (kind is EventKind.CardDeal or EventKind.CardPlayed or EventKind.CardCaptured or EventKind.CardPisti)
            {
                app.board?.CardEvent(kind, seat, meld);
                if (kind == EventKind.CardPisti) app.ShowPisti(seat, meld);
                return;
            }
            if (kind == EventKind.ParlorCue)
            {
                app.ParlorCue(seat, meld, message);
                return;
            }
            if (kind == EventKind.CasinoCue)
            {
                app.CasinoCue(seat, meld, message);
                return;
            }
            if (kind == EventKind.DamaCue)
            {
                app.DamaCue(seat, meld, message);
                return;
            }
            if (kind == EventKind.Treat) { app.TreatOrdered(seat, meld, message); return; }
            if (kind == EventKind.TreatServed) { app.TreatServed(seat, meld, message); return; }
            if (kind == EventKind.TeaServed)
            {
                app.ShowCemalRemark(meld);
                return;
            }
            if (kind == EventKind.Reach)
            {
                if (!string.IsNullOrEmpty(message))
                {
                    var parts = message.Split(';');
                    if (parts.Length == 2 &&
                        float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rx) &&
                        float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rz))
                        app.board?.ReachTo(seat, rx, rz);
                }
                return;
            }
            if (kind == EventKind.Exhale)
            {
                app.board?.Exhale(seat, Mathf.Clamp01(meld / 100f), message == "dizzy");
                return;
            }
            if (kind == EventKind.SmokeRing)
            {
                app.board?.SmokeRing(seat);
                return;
            }
            if (kind == EventKind.FlickCigarette)
            {
                if (!string.IsNullOrEmpty(message))
                {
                    var parts = message.Split(';');
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    if (parts.Length == 3 &&
                        float.TryParse(parts[0], System.Globalization.NumberStyles.Float, inv, out float tx) &&
                        float.TryParse(parts[1], System.Globalization.NumberStyles.Float, inv, out float ty) &&
                        float.TryParse(parts[2], System.Globalization.NumberStyles.Float, inv, out float tz))
                        app.board?.FlickCigarette(seat, new Vector3(tx, ty, tz), meld != 0);
                }
                return;
            }
            if (!string.IsNullOrEmpty(message))
            {
                if (kind == EventKind.Penalty && app.View != null && (uint)seat < app.View.chairs.Length)
                {
                    app.Toast("⚠ " + GameState.PenaltyText(message, seat == app.View.me, app.View.chairs[seat].name));
                }
                else app.Toast(message);
            }
            app.board?.Animate(kind, seat, meld);
        }

        readonly Okey.Core.Voice.VoiceMeter[] voiceMeters = new Okey.Core.Voice.VoiceMeter[RoomRules.MaxSeats];

        /// <summary>Konuşma karesi; boş veri sözün bittiğini söyler. Sunucu içeriğe bakmaz, boyu ve hızı denetleyip ötekilere dağıtır.</summary>
        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        internal void VoiceRpc(byte number, byte[] data, RpcParams rpc = default)
        {
            if (data == null || data.Length != 0 && data.Length != Okey.Core.Voice.VoiceCodec.Packed) return;
            ulong sender = rpc.Receive.SenderClientId;
            int s = match.Seat(sender);
            if (s < 0 || !(voiceMeters[s] ??= new()).Pass(Time.time)) return;
            foreach (ulong id in NetworkManager.ConnectedClientsIds)
                if (id != sender) HearRpc((byte)s, number, data, RpcTarget.Single(id, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server, Delivery = RpcDelivery.Unreliable)]
        void HearRpc(byte seat, byte number, byte[] data, RpcParams rpc = default) => app.Voice.Hear(seat, number, data);

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        public void LookRpc(Vector2 look, Vector3 aim, RpcParams rpc = default)
        {
            int s = match.Seat(rpc.Receive.SenderClientId);
            if (s < 0 || Time.time - lastLook[s] < .075f || !(look.sqrMagnitude <= 25000 && aim.sqrMagnitude <= 16)) return;
            lastLook[s] = Time.time;
            HeadRpc(s, Controls.ClampLook(look), aim);
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server, Delivery = RpcDelivery.Unreliable)]
        void HeadRpc(int seat, Vector2 look, Vector3 aim)
        {
            if (seat != app.View?.me) app.board?.Pose(seat, look, aim);
        }
    }
}
