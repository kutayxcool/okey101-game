using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Okey.Core;
using Okey.Core.Casino;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Kart masaları (Batak, King, Pis Yedili, Konken) kahvehanenin kare çuhalı masasında oynanır:
    // kendi elin sana dönük yelpaze, rakiplerin kapalı elleri, ortada levha ya da yer destesi, önlerinde aldıkları ve perler.
    internal sealed partial class ParlorTable
    {
        const float Felt = CardTable.Felt, W = CardTable.W, H = CardTable.H, T = CardTable.T;
        const float HandScale = 1.3f;
        // Üst üste yatan açık kartlar arası yükseklik: kart kalınlığı ve yazının kabartısı (1,45 ölçekte ~2,6 mm)
        // bundan küçük olursa alttaki kartın sayısı üstteki kartın içinden görünür.
        const float Layer = .003f;

        readonly Bootstrap app;
        readonly Transform root;
        readonly Transform[] seats;
        readonly int n, me, game;
        readonly AudioSource audio;
        readonly Dictionary<string, (int id, CardMotion m)> cards = new();
        readonly HashSet<string> touched = new();
        readonly List<int> pileHistory = new();
        readonly TextMesh centerText, suitMark;
        static Font font;

        ParlorInfo info, prev;
        float topDown;
        int lastTrickWinner = -1;

        // Arayüz ve kontroller: seçili ve üzerinde durulan el kartları (eldeki sıra).
        public readonly HashSet<int> Selected = new();
        public int Hovered = -1;
        public int[] Hand => info?.hand ?? new int[0];

        public ParlorTable(Bootstrap app, Transform room, Transform[] seats, int count, int me, Snapshot v)
        {
            this.app = app;
            this.seats = seats;
            n = count;
            this.me = me;
            game = v.game;
            root = Root(room, "KartMasası");
            audio = root.gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = .6f;
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            centerText = Flat("", new Vector3(0, Felt + .003f, 0), .07f, new Color(1f, .93f, .7f, .95f));
            suitMark = Flat("", new Vector3(0, Felt + .003f, 0), .22f, Color.white);
            if (RoomRules.IsDiceGame(game)) BuildDice();
            if (RoomRules.IsBoardGame(game)) BuildSquares();
            if (RoomRules.IsPartyGame(game)) BuildParty();
            Refresh(v);
        }

        Quaternion Face => seats[me] ? seats[me].localRotation : Quaternion.identity;
        Vector3 SeatPoint(int s, Vector3 local) => seats[s] ? seats[s].localPosition + seats[s].localRotation * local : local;
        Quaternion SeatRot(int s) => seats[s] ? seats[s].localRotation : Quaternion.identity;

        TextMesh Flat(string text, Vector3 pos, float lineHeight, Color color)
        {
            var t = Root(root, "Yazı", pos);
            var tm = t.gameObject.AddComponent<TextMesh>();
            tm.font = font;
            tm.GetComponent<MeshRenderer>().sharedMaterial = TableText(font);
            tm.text = Lang.T(text);
            tm.fontSize = 64;
            tm.characterSize = .5f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            t.localScale = Vector3.one * (lineHeight / 3.2f);
            t.localRotation = Face * Quaternion.Euler(90, 0, 0);
            return tm;
        }

        void Play(AudioClip clip, float volume, float pitch = 1f)
        {
            if (!clip || !audio) return;
            audio.pitch = pitch;
            audio.PlayOneShot(clip, volume * app.SfxVolume);
        }

        // ---------- Kart nesneleri ----------

        CardMotion Card(string key, int id, (Vector3 pos, Quaternion rot) pose, (Vector3 pos, Quaternion rot) spawn, float size = 1f)
        {
            touched.Add(key);
            if (cards.TryGetValue(key, out var e))
            {
                if (e.id == id && e.m) { e.m.Set(pose, size); return e.m; }
                if (e.m)
                {
                    spawn = (e.m.transform.localPosition, e.m.transform.localRotation * Quaternion.Euler(0, 0, 180));
                    Object.Destroy(e.m.gameObject);
                }
                cards.Remove(key);
            }
            var m = CardTable.NewCard(root, id < 0 ? -1 : id, spawn);
            m.Set(pose, size);
            cards[key] = (id, m);
            Play(CardTable.FlickClip, .5f, Random.Range(.94f, 1.08f));
            return m;
        }

        void Sweep((Vector3 pos, Quaternion rot)? retireTo = null)
        {
            foreach (var key in cards.Keys.Where(k => !touched.Contains(k)).ToList())
            {
                var m = cards[key].m;
                if (m)
                {
                    if (key.StartsWith("t") && lastTrickWinner >= 0) m.Retire(TakenPose(lastTrickWinner, 0));
                    else if (retireTo.HasValue) m.Retire(retireTo.Value);
                    else m.Retire((new Vector3(0, Felt + .02f, 0), Quaternion.identity));
                }
                cards.Remove(key);
            }
            touched.Clear();
        }

        // ---------- Yerleşim ----------

        (Vector3, Quaternion) HandPose(int s, int k, int count)
        {
            bool mine = s == me;
            float off = k - (count - 1) * .5f;
            float td = mine ? topDown : 0f;
            float tilt = mine ? Mathf.Lerp(-62f, -16f, td) : -72f;
            float size = mine ? Mathf.Lerp(HandScale, 1.5f, td) : 1f;
            float maxWidth = mine ? Mathf.Lerp(1.1f, 1.5f, td) : .7f;
            float spacing = mine ? Mathf.Min(Mathf.Lerp(.084f * HandScale, .094f * 1.5f, td), maxWidth / Mathf.Max(1, count))
                : Mathf.Min(.05f, maxWidth / Mathf.Max(1, count));
            float zPos = mine ? Mathf.Lerp(-.98f, -.86f, td) : -1.0f;
            float yPos = Felt + H * .5f * size * Mathf.Sin(-tilt * Mathf.Deg2Rad) + .004f + td * .06f + k * .0022f; // kart kalınlığından fazla: elde üst üste kartlar birbirine girmesin
            var local = new Vector3(off * spacing, yPos, zPos);
            var rot = Quaternion.Euler(tilt, 0, 0) * Quaternion.Euler(0, off * (mine ? 1.2f : 3f), 0);
            if (!mine) rot *= Quaternion.Euler(0, 0, 180);
            if (mine)
            {
                if (Selected.Contains(k)) local += rot * Vector3.forward * .05f + Vector3.up * .01f;
                else if (k == Hovered) local += rot * Vector3.forward * .022f;
            }
            return (SeatPoint(s, local), SeatRot(s) * rot);
        }

        (Vector3, Quaternion) HandCenter(int s) => HandPose(s, 0, 1);

        (Vector3, Quaternion) TrickPose(int s)
        {
            var local = new Vector3(0, Felt + .003f + s * Layer, -.27f);
            return (SeatPoint(s, local), SeatRot(s) * Quaternion.Euler(0, (s * 37 % 11) - 5, 0));
        }

        (Vector3, Quaternion) TakenPose(int s, int j) =>
            (SeatPoint(s, new Vector3(.56f, Felt + T * (j + .5f) * 1.3f, -.62f)), SeatRot(s) * Quaternion.Euler(0, 180 - 14 + j * 9, 0));

        (Vector3, Quaternion) StockPose(int j) =>
            (new Vector3(-.2f, Felt + T * (j + .5f) * 1.6f, .02f), Face * Quaternion.Euler(0, 8 + j * 2, 0));

        (Vector3, Quaternion) PilePose(int j, int id)
        {
            float yaw = (id * 37 + j * 13) % 31 - 15;
            return (Face * new Vector3(.12f + (id * 53 % 9 - 4) * .004f, 0, (id * 29 % 9 - 4) * .004f) + new Vector3(0, Felt + .003f + j * Layer, 0),
                Face * Quaternion.Euler(0, yaw, 0));
        }

        public void Refresh(Snapshot v)
        {
            prev = info;
            info = v.parlor;
            if (info == null) return;
            if (RoomRules.IsDiceGame(game)) { RefreshDice(v); return; }
            if (RoomRules.IsBoardGame(game)) { RefreshSquares(); return; }
            if (RoomRules.IsPartyGame(game)) { RefreshParty(v); return; }
            if (info.trickWinner >= 0) lastTrickWinner = info.trickWinner;
            if (prev != null && prev.hand.Length != info.hand.Length) { Selected.Clear(); Hovered = -1; }
            Selected.RemoveWhere(k => k >= info.hand.Length);

            // Kendi elim
            var occurrences = new Dictionary<int, int>();
            for (int k = 0; k < info.hand.Length; k++)
            {
                int id = info.hand[k];
                occurrences.TryGetValue(id, out int occ);
                occurrences[id] = occ + 1;
                var m = Card($"h{id}_{occ}", id, HandPose(me, k, info.hand.Length), StockPose(0), Mathf.Lerp(HandScale, 1.5f, topDown));
                CardTable.SetClickable(m, Spot.Card, k, id, true);
            }
            // Rakiplerin kapalı elleri
            for (int s = 0; s < n && s < info.handCounts.Length; s++)
            {
                if (s == me) continue;
                int c = info.handCounts[s];
                for (int k = 0; k < c; k++) Card($"o{s}_{k}", -1, HandPose(s, k, c), StockPose(0));
            }
            // Levha
            if (info.trick.Length > 0)
                for (int s = 0; s < n && s < info.trick.Length; s++)
                    if (info.trick[s] >= 0) Card($"t{s}", info.trick[s], TrickPose(s), HandCenter(s), 1.45f);
            // Aldığı levhalar (kapalı küçük yığın)
            if (info.tricks.Length > 0)
                for (int s = 0; s < n && s < info.tricks.Length; s++)
                    for (int j = 0; j < Mathf.Min(info.tricks[s], 13); j++) Card($"k{s}_{j}", -1, TakenPose(s, j), TrickPose(s), .9f);

            if (game == RoomRules.PisYedili) RefreshPis();
            else if (game == RoomRules.Konken) RefreshKonken();
            RefreshCenterText();
            Sweep();
        }

        void RefreshPis()
        {
            int stock = Mathf.Min(info.stock, 12);
            for (int j = 0; j < stock; j++)
            {
                var m = Card($"s{j}", -1, StockPose(j), StockPose(j));
                if (j == stock - 1) CardTable.SetClickable(m, Spot.Stack, 0, -1, true);
            }
            if (info.top >= 0 && (pileHistory.Count == 0 || pileHistory[pileHistory.Count - 1] != info.top))
            {
                pileHistory.Add(info.top);
                if (pileHistory.Count > 5) pileHistory.RemoveAt(0);
            }
            for (int j = 0; j < pileHistory.Count; j++)
            {
                int from = prev != null && j == pileHistory.Count - 1 && prev.turnSeat >= 0 ? prev.turnSeat : me;
                Card($"p{j}_{pileHistory[j]}", pileHistory[j], PilePose(j, pileHistory[j]), HandCenter(from), 1.25f);
            }
            suitMark.text = info.activeSuit >= 0 && info.top >= 0 && Cards.Suit(info.top) != info.activeSuit ? Cards.SuitSymbols[info.activeSuit] : "";
            suitMark.color = info.activeSuit is 1 or 2 ? new Color(.85f, .15f, .15f) : new Color(.08f, .08f, .08f);
            suitMark.transform.localPosition = Face * new Vector3(.3f, 0, .02f) + new Vector3(0, Felt + .004f, 0);
            suitMark.transform.localRotation = Face * Quaternion.Euler(90, 0, 0);
        }

        // Konken perleri: sahibinin önünde sıra sıra; her kartın üstünde per numarası (işleme için tıklanır).
        (Vector3, Quaternion) MeldPose(int owner, int local, int k, int count)
        {
            int row = local / 3, col = local % 3;
            float spacing = .036f;
            var basePos = new Vector3((col - 1) * .36f, 0, -.5f + row * .15f);
            var p = basePos + new Vector3((k - (count - 1) * .5f) * spacing, Felt + .003f + k * Layer, 0);
            return (SeatPoint(owner, p), SeatRot(owner));
        }

        void RefreshKonken()
        {
            int stock = Mathf.Min(info.stock, 14);
            for (int j = 0; j < stock; j++)
            {
                var m = Card($"s{j}", -1, StockPose(j), StockPose(j));
                if (j == stock - 1) CardTable.SetClickable(m, Spot.Stack, 0, -1, true);
            }
            for (int j = 0; j < info.discard.Length; j++)
            {
                var m = Card($"d{j}_{info.discard[j]}", info.discard[j], PilePose(j, info.discard[j]), HandCenter(prev?.turnSeat >= 0 ? prev.turnSeat : me), 1.2f);
                CardTable.SetClickable(m, Spot.Pile, 0, -1, j == info.discard.Length - 1);
            }
            var perOwner = new Dictionary<int, int>();
            var seen = new Dictionary<(int, int), int>();
            for (int i = 0; i < info.meldStarts.Length; i++)
            {
                int start = info.meldStarts[i];
                int end = i + 1 < info.meldStarts.Length ? info.meldStarts[i + 1] : info.meldCards.Length;
                int owner = Mathf.Clamp(info.meldOwners[i], 0, n - 1);
                perOwner.TryGetValue(owner, out int local);
                perOwner[owner] = local + 1;
                for (int k = start; k < end; k++)
                {
                    // Anahtar per ve kart kimliği: pere kart işlenince eski kartlar yeniden yaratılmaz, yalnız kayar.
                    int id = info.meldCards[k];
                    seen.TryGetValue((i, id), out int occ);
                    seen[(i, id)] = occ + 1;
                    var m = Card($"m{i}_{id}_{occ}", id, MeldPose(owner, local, k - start, end - start), HandCenter(owner), .85f);
                    CardTable.SetClickable(m, Spot.Meld, i, -1, true);
                }
            }
        }

        static readonly string[] KingNames = { "El Almaz", "Kupa Almaz", "Erkek Almaz", "Kız Almaz", "Rıfkı", "Son İki", "Koz" };
        public static string ContractName(int c) => c >= 0 && c < KingNames.Length ? KingNames[c] : "";

        void RefreshCenterText()
        {
            string text = "";
            if (game == RoomRules.Batak && info.trump >= 0) text = "Koz " + Cards.SuitSymbols[info.trump] + (info.highBid > 0 ? $"   ·   İhale {info.highBid}" : "");
            else if (game == RoomRules.King && info.contract >= 0)
                text = ContractName(info.contract) + (info.contract == 6 && info.trump >= 0 ? " " + Cards.SuitSymbols[info.trump] : "");
            else if (game == RoomRules.PisYedili && info.pendingDraw > 0) text = $"+{info.pendingDraw} kart!";
            centerText.text = Lang.T(text);
            centerText.transform.localPosition = Face * new Vector3(0, 0, game is RoomRules.PisYedili or RoomRules.Konken ? -.24f : -.58f) + new Vector3(0, Felt + .003f, 0);
            centerText.transform.localRotation = Face * Quaternion.Euler(90, 0, 0);
        }

        public void Tick(float dt, float td)
        {
            topDown = Mathf.Clamp01(td);
            if (info == null) return;
            if (RoomRules.IsDiceGame(game)) { TickDice(dt); return; }
            if (RoomRules.IsBoardGame(game)) { TickSquares(dt); return; }
            if (RoomRules.IsPartyGame(game)) TickParty(dt);
            if (RoomRules.IsPartyGame(game) && game != RoomRules.Blof || BlofRevealing) return;
            var occurrences = new Dictionary<int, int>();
            float size = Mathf.Lerp(HandScale, 1.5f, topDown);
            for (int k = 0; k < info.hand.Length; k++)
            {
                int id = info.hand[k];
                occurrences.TryGetValue(id, out int occ);
                occurrences[id] = occ + 1;
                if (cards.TryGetValue($"h{id}_{occ}", out var e) && e.m) e.m.Set(HandPose(me, k, info.hand.Length), size);
            }
        }

        public void Cue(int seat, int code, string message)
        {
            if (code > ParlorHost.PartyCueBase) { CueParty(seat, code, message); return; }
            var kind = (Okey.Core.Cards.CardEventKind)(code - 1);
            switch (kind)
            {
                case Okey.Core.Cards.CardEventKind.TrickWon:
                case Okey.Core.Cards.CardEventKind.TookDiscard:
                    Play(CardTable.SweepClip, .6f, Random.Range(.95f, 1.05f));
                    break;
                case Okey.Core.Cards.CardEventKind.Dealt:
                    Play(CardTable.SweepClip, .7f, .85f);
                    pileHistory.Clear();
                    break;
            }
            CueDice(seat, code, message);
            CueSquares(code);
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
