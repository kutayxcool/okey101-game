using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using UnityEngine;

namespace Okey.Game
{
    // Okey masasındaki hareket: çekilen, atılan ve serilen taşların uçuşu, karıştırma ve dağıtım, el sonu sahnesi.
    // Hepsi yalnızca görüntüdür; oyunun durumu sunucudan geldiği gibi hemen uygulanır.
    public sealed partial class Board
    {
        readonly struct Placed
        {
            public readonly Vector3 Pos;
            public readonly Quaternion Rot;
            public readonly float Width;
            public Placed(Vector3 pos, Quaternion rot, float width) { Pos = pos; Rot = rot; Width = width; }
            public Placed(Transform t) : this(t.position, t.rotation, t.lossyScale.x) { }
        }

        // Taş nesneleri her durumda yeniden kurulur; uçuş taşı bu yüzden nesneyle değil yeriyle (find) izler.
        sealed class Flight
        {
            public Func<Transform> Find;
            public Placed From;
            public float Start, Time, Height, Slam, Tilt;
            public bool Pop, Landed;
            public EventKind Sound;
            public Transform Tile;
            public Vector3 RestPos, RestScale;
            public Quaternion RestRot;
        }

        readonly Transform[,] rackTile = new Transform[RoomRules.MaxSeats, 30];
        readonly List<Transform>[] discardTiles = { new(), new(), new(), new(), new(), new() };
        readonly Dictionary<int, Transform> meldTile = new();
        readonly List<Flight> flights = new();
        readonly List<(int seat, int from)> drawn = new(); // from: -1 deste, yoksa atığın sahibi
        readonly List<(int seat, int pile)> thrown = new();
        int layer = -1;
        readonly Placed?[,] lostAt = new Placed?[4, 30];
        readonly Placed?[] pileAt = new Placed?[4];
        readonly Dictionary<int, Placed> meldAt = new();
        Vector3 stackTop = new(0, .8f, .05f);
        Placed stackAt;
        Snapshot before;
        bool moving;
        float shake;

        // Açılan ya da eklenen perlerin puanı: arayüz bu noktada kısa süre "+108" gösterir.
        internal sealed class PointsPopup { public Vector3 World; public string Text; public float From, Until; }
        internal readonly List<PointsPopup> Popups = new();

        static float Hash(int n)
        {
            unchecked
            {
                uint x = (uint)n * 2654435761u;
                x ^= x >> 15;
                return (x * 2246822519u >> 8) / 16777216f;
            }
        }

        // Atılan taşlar cetvelle dizilmiş gibi durmasın: her taşın kendi küçük açısı var, desteye bakınca düzelir.
        static float DiscardYaw(int id) => (Hash(id * 7 + 3) - .5f) * 17f;

        Transform TileAt(int s, int j) => old.chairs[s].heldSlot == j ? grips[s] : rackTile[s, j];

        void Remember(EventKind kind, int s, int meld)
        {
            if ((uint)s >= 4) return;
            switch (kind)
            {
                case EventKind.Draw: drawn.Add((s, -1)); break;
                case EventKind.TakeDiscard: drawn.Add((s, (uint)meld < 4 ? meld : (s + 3) % 4)); break;
                case EventKind.Discard: thrown.Add((s, (uint)meld < 4 ? meld : s)); break;
                case EventKind.Open:
                case EventKind.AddToMeld:
                case EventKind.Swap: layer = s; break;
            }
        }

        void BeforeRefresh(Snapshot v)
        {
            before = old;
            bool sameHand = old != null && old.playing && old.handNumber == v.handNumber;
            if (old != null && old.phase == Phase.HandEnd && v.phase != Phase.HandEnd) ResetRacks();
            if (!sameHand) ClearFlights();
            moving = sameHand && old.phase != Phase.HandEnd && !dealing && !Application.isBatchMode && (drawn.Count + thrown.Count > 0 || layer >= 0);
            if (!moving) return;
            for (int s = 0; s < 4; s++)
            {
                int lost = old.chairs[s].occupied & ~v.chairs[s].occupied;
                for (int j = 0; j < 30; j++)
                {
                    var t = (lost & (1 << j)) != 0 ? TileAt(s, j) : null;
                    lostAt[s, j] = t ? new Placed(t) : null;
                }
                var pile = discardTiles[s];
                pileAt[s] = pile.Count > 0 && pile[^1] ? new Placed(pile[^1]) : null;
            }
            meldAt.Clear();
            foreach (var kv in meldTile) if (kv.Value) meldAt[kv.Key] = new Placed(kv.Value);
            stackAt = new Placed(room.TransformPoint(stackTop), room.rotation * Quaternion.Euler(-90, 0, 0), .082f);
        }

        void AfterRefresh(Snapshot v)
        {
            if (moving)
            {
                foreach (var (s, pile) in thrown) Throw(v, s, pile);
                foreach (var (s, from) in drawn) Fetch(v, s, from);
                if (layer >= 0) LayDown(v, layer);
            }
            drawn.Clear();
            thrown.Clear();
            layer = -1;
            if (dealing) ApplyDeal();
            if (before != null && before.phase != Phase.HandEnd && v.phase == Phase.HandEnd) BeginEndScene(v);
            PlaceFlights();
        }

        Placed TakeLost(int s, int slot = -1)
        {
            for (int j = slot >= 0 ? slot : 0; j < (slot >= 0 ? slot + 1 : 30); j++)
                if (lostAt[s, j] is { } at)
                {
                    lostAt[s, j] = null;
                    return at;
                }
            return new Placed(people[s].Grip.position, seats[s].rotation, .074f);
        }

        void Add(Flight f, float delay)
        {
            f.Start = Time.time + delay;
            flights.Add(f);
        }

        // Atış: kimi sakin bırakır, kimi çuhaya vurur; el bitiren son taşı hep vurur.
        void Throw(Snapshot v, int s, int pile)
        {
            int k = v.chairs[pile].discards.Length - 1;
            if (k < 0) return;
            float mood = Hash(v.turns * 31 + v.chairs[pile].discards[k]);
            float slam = pile != s ? .1f : v.phase == Phase.HandEnd && v.winner == s ? 1f : mood < .2f ? .75f + mood : .15f + .4f * mood;
            Add(new Flight
            {
                Find = () => k < discardTiles[pile].Count ? discardTiles[pile][k] : null,
                From = TakeLost(s), Time = Mathf.Lerp(.36f, .27f, slam), Height = Mathf.Lerp(.10f, .22f, slam),
                Slam = slam, Tilt = (mood - .5f) * 50f, Sound = EventKind.Discard
            }, .05f);
            if (slam > .7f)
            {
                people[s].Reach = seats[s].InverseTransformPoint(seats[pile].TransformPoint(Pile + Vector3.up * .05f));
                people[s].Until = Time.time + .6f;
            }
            Attention(seats[pile].TransformPoint(Pile), 1.1f);
        }

        // Çekiş: taş yerinden kalkar, havada oyuncuya döner ve ıstakaya (ya da ele) oturur.
        void Fetch(Snapshot v, int s, int from)
        {
            int gained = v.chairs[s].occupied & ~before.chairs[s].occupied;
            if (gained == 0) return;
            int slot = 0;
            while ((gained & (1 << slot)) == 0) slot++;
            Placed source;
            if (from < 0) source = new Placed(stackAt.Pos, seats[s].rotation * Quaternion.Euler(-90, 0, 0), stackAt.Width);
            else if (pileAt[from] is { } top) source = top;
            else return;
            Add(new Flight { Find = () => TileAt(s, slot), From = source, Time = .42f, Height = .13f, Sound = EventKind.Pick }, .16f);
        }

        // Açma ve işleme: taşlar ıstakadan tek tek kayar, yerine oturunca hafifçe büyüyüp parlar.
        void LayDown(Snapshot v, int s)
        {
            var known = new HashSet<int>(before.table.SelectMany(g => g.ids));
            var now = new HashSet<int>(v.table.SelectMany(g => g.ids));
            int total = now.Count(id => !known.Contains(id)), n = 0, points = 0, pairs = 0, groups = 0;
            float step = Mathf.Min(.065f, .9f / Mathf.Max(1, total)), end = 0;
            Vector3 middle = default;
            for (int j = 0; j < v.table.Length; j++)
            {
                var g = v.table[j];
                bool fresh = false;
                foreach (int id in g.ids)
                {
                    if (known.Contains(id)) continue;
                    fresh = true;
                    int slot = s == me ? Array.IndexOf(before.rack, id) : -1;
                    end = step * n++;
                    Add(new Flight
                    {
                        Find = () => meldTile.TryGetValue(id, out var t) ? t : null,
                        From = TakeLost(s, slot), Time = .34f, Height = .09f, Pop = true, Sound = EventKind.Open
                    }, end);
                }
                if (!fresh || g.ids.All(known.Contains) || g.ids.Any(known.Contains)) continue;
                if (Meld.Validate(g.ids.Select(id => new Tile(id)).ToList(), v.Wild) is { } meld)
                {
                    if (meld.Kind == MeldKind.Pair) pairs++; else points += meld.Points;
                }
                middle += j < meldTargets.Length ? meldTargets[j] : default;
                groups++;
            }
            if (groups > 0)
                Popups.Add(new PointsPopup
                {
                    World = middle / groups + Vector3.up * .1f, From = Time.time + end + .25f, Until = Time.time + end + 2.3f,
                    Text = pairs > 0 ? pairs + (pairs == 1 ? " çift" : " çift açtı") : "+" + points
                });
            // Perden alınan okey sahibinin ıstakasına uçar.
            int gained = v.chairs[s].occupied & ~before.chairs[s].occupied;
            foreach (int id in known)
            {
                if (now.Contains(id) || gained == 0 || !meldAt.TryGetValue(id, out var at)) continue;
                int slot = 0;
                while ((gained & (1 << slot)) == 0) slot++;
                gained &= gained - 1;
                Add(new Flight { Find = () => TileAt(s, slot), From = at, Time = .4f, Height = .12f, Sound = EventKind.Pick }, .1f);
            }
        }

        // Yarım kalan uçuşlar taşı havada bırakmasın.
        void ClearFlights()
        {
            foreach (var f in flights)
            {
                if (!f.Tile || f.Find() != f.Tile) continue;
                f.Tile.localPosition = f.RestPos;
                f.Tile.localRotation = f.RestRot;
                f.Tile.localScale = f.RestScale;
                if (f.Pop) Tiles.Glow(f.Tile, 0f);
            }
            flights.Clear();
        }

        void PlaceFlights()
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i];
                var t = f.Find();
                if (!t || !t.gameObject.activeInHierarchy || !t.parent) { flights.RemoveAt(i); continue; }
                if (t != f.Tile)
                {
                    f.Tile = t;
                    f.RestPos = t.localPosition;
                    f.RestRot = t.localRotation;
                    f.RestScale = t.localScale;
                }
                var parent = t.parent;
                var pos = parent.TransformPoint(f.RestPos);
                var rot = parent.rotation * f.RestRot;
                float scale = 1f, u = (Time.time - f.Start) / f.Time, from = f.From.Width / Mathf.Max(.001f, f.RestScale.x * parent.lossyScale.x);
                if (u <= 0f)
                {
                    pos = f.From.Pos;
                    rot = f.From.Rot;
                    scale = from;
                }
                else if (u < 1f)
                {
                    // Vuruş hızlanarak iner, sakin hareket yumuşak durur.
                    float a = Mathf.Lerp(u * u * (3f - 2f * u), u * u, f.Slam);
                    pos = Vector3.Lerp(f.From.Pos, pos, a) + Vector3.up * (f.Height * 4f * a * (1f - a));
                    rot = Quaternion.Slerp(f.From.Rot, rot, Mathf.Clamp01(a * 1.12f)) *
                        Quaternion.Euler(f.Tilt * Mathf.Sin(a * Mathf.PI), 0, 0);
                    scale = Mathf.Lerp(from, 1f, a);
                }
                else
                {
                    if (!f.Landed) { f.Landed = true; Land(f); }
                    float tail = f.Pop ? .55f : f.Slam > 0f ? .26f : .01f, b = (Time.time - f.Start - f.Time) / tail;
                    if (b >= 1f)
                    {
                        t.localPosition = f.RestPos;
                        t.localRotation = f.RestRot;
                        t.localScale = f.RestScale;
                        if (f.Pop) Tiles.Glow(t, 0f);
                        flights.RemoveAt(i);
                        continue;
                    }
                    float fade = (1f - b) * (1f - b);
                    if (f.Slam > 0f)
                    {
                        float hop = Mathf.Abs(Mathf.Sin(b * Mathf.PI * 2f)) * fade;
                        pos += Vector3.up * (.020f * f.Slam * hop);
                        rot *= Quaternion.Euler(9f * f.Slam * Mathf.Sin(b * Mathf.PI * 4f) * fade, 0, 5f * f.Slam * Mathf.Sin(b * Mathf.PI * 3f) * fade);
                    }
                    if (f.Pop)
                    {
                        scale = 1f + .17f * Mathf.Sin(Mathf.Min(1f, b * 2.6f) * Mathf.PI);
                        pos += Vector3.up * (.012f * Mathf.Sin(Mathf.Min(1f, b * 2.6f) * Mathf.PI));
                        Tiles.Glow(t, fade);
                    }
                }
                t.SetPositionAndRotation(pos, rot);
                t.localScale = f.RestScale * scale;
            }
        }

        void Land(Flight f)
        {
            if (f.Sound == EventKind.Pick || !sound || tileAudio == null) return;
            if (f.Sound == EventKind.Discard)
            {
                // Hız arttıkça ses kalınlaşır ve yükselir; sert vuruşa ahşap tok sesi eklenir.
                sound.pitch = Mathf.Lerp(1.14f, .82f, f.Slam) * UnityEngine.Random.Range(.97f, 1.03f);
                sound.PlayOneShot(tileAudio.PickClip(EventKind.Discard), Mathf.Lerp(.5f, 1f, f.Slam));
                if (f.Slam > .7f)
                {
                    sound.PlayOneShot(tileAudio.PickClip(EventKind.MoveRack), .5f * f.Slam);
                    shake = Mathf.Max(shake, f.Slam);
                }
            }
            else if (sfxLimiter.TryAcquire(Time.unscaledTime))
            {
                sound.pitch = UnityEngine.Random.Range(.98f, 1.14f);
                sound.PlayOneShot(tileAudio.PickClip(EventKind.Open), .55f);
            }
        }

        // ---------- Karıştırma ve dağıtım ----------

        const int TowerHeight = 7, SeatTowers = 8, CenterTowers = 3, LooseTiles = (SeatTowers + CenterTowers) * TowerHeight;
        readonly List<Transform> loose = new(LooseTiles);
        bool dealing, centerDealt;
        int dealtTiles;

        // Dağıtım sürerken gerçek ıstaka taşları sırayla, ortadaki kuleler de yerine itilince görünür.
        void ApplyDeal()
        {
            for (int s = 0; s < 4; s++)
            {
                int n = 0;
                for (int j = 0; j < 30; j++)
                {
                    var t = rackTile[s, j];
                    if (t) t.gameObject.SetActive(!dealing || n++ < dealtTiles);
                }
                if (grips[s]) grips[s].gameObject.SetActive(!dealing);
            }
            if (center) center.gameObject.SetActive(!dealing || centerDealt);
        }

        void StopDeal()
        {
            if (dealRoutine != null && app) app.StopCoroutine(dealRoutine);
            dealRoutine = null;
            Tiles.ReleaseList(loose);
            if (!dealing) return;
            dealing = false;
            ApplyDeal();
        }

        static float Ease(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        IEnumerator DealShow()
        {
            yield return null; // Refresh ıstakaları ve ortayı kursun
            // Oyuna ortadan katılana karıştırma gösterilmez.
            if (!room || old == null || old.table.Length > 0 || old.chairs.Take(4).Any(c => c.discards.Length > 0))
            {
                StopDeal();
                yield break;
            }
            int d = Mathf.Clamp(old.dealer, 0, 3);
            var turn = seats[d].localRotation;
            const float w = .080f, thick = w * Tiles.ThicknessRatio, felt = .761f + thick * .5f;
            var home = new (float radius, float angle, float yaw, float wobble)[LooseTiles];
            for (int k = 0; k < LooseTiles; k++)
            {
                home[k] = (.10f + .56f * Mathf.Sqrt(UnityEngine.Random.value), UnityEngine.Random.value * Mathf.PI * 2f,
                    UnityEngine.Random.value * 360f, UnityEngine.Random.value * Mathf.PI * 2f);
                loose.Add(Tiles.Make(room, default, -1, w, true));
            }
            if (sound)
            {
                var clip = SoundBank.Pick("Sounds/Tiles", "karistirma_");
                sound.pitch = 1f;
                if (clip) sound.PlayOneShot(clip, .8f);
            }
            var person = people[d];
            void Hands(Vector3 left, Vector3 right)
            {
                person.Reach = right;
                person.LeftReach = left;
                person.Until = person.LeftUntil = Time.time + .15f;
            }
            Vector3 Scattered(int k, float t)
            {
                var h = home[k];
                float a = h.angle + 2.6f * Ease(t / 1.2f) + .25f * Mathf.Sin(t * 5f + h.wobble);
                float r = h.radius + .06f * Mathf.Sin(t * 6.5f + h.wobble);
                return new Vector3(Mathf.Cos(a) * r, felt + k % 5 * .004f, Mathf.Sin(a) * r);
            }
            float ScatteredYaw(int k, float t) => home[k].yaw + 150f * Mathf.Sin(t * 3.1f + home[k].wobble);

            // 1) Taşlar keçede karıştırılır.
            const float shuffle = 1.15f, gather = .5f, push = .6f;
            for (float t = 0; t < shuffle; t += Time.deltaTime)
            {
                for (int k = 0; k < loose.Count; k++)
                {
                    loose[k].localPosition = Scattered(k, t);
                    loose[k].localRotation = Quaternion.Euler(90, ScatteredYaw(k, t), 0);
                    loose[k].localScale = new Vector3(w, w * 1.34f, w * Tiles.ThicknessRatio) * Ease(t / .16f);
                }
                Hands(new(-.24f - .17f * Mathf.Cos(t * 7f), .84f, -.42f + .20f * Mathf.Sin(t * 7f)),
                    new(.24f + .17f * Mathf.Cos(t * 7f), .84f, -.42f + .20f * Mathf.Sin(t * 7f + 1f)));
                yield return null;
            }
            // 2) Dağıtıcının önünde yedişerli kuleler olur.
            Vector3 Tower(int b, int level) => turn * new Vector3((b - 5) * .104f, 0, -.44f) + Vector3.up * (felt + level * (thick + .0008f));
            float turnYaw = turn.eulerAngles.y;
            for (float t = 0; t < gather; t += Time.deltaTime)
            {
                for (int k = 0; k < loose.Count; k++)
                {
                    int level = k % TowerHeight;
                    float u = Ease((t - level * .025f) / (gather - .17f));
                    loose[k].localPosition = Vector3.Lerp(Scattered(k, shuffle), Tower(k / TowerHeight, level), u) + Vector3.up * (.05f * Mathf.Sin(u * Mathf.PI));
                    loose[k].localRotation = Quaternion.Slerp(Quaternion.Euler(90, ScatteredYaw(k, shuffle), 0), Quaternion.Euler(90, turnYaw, 0), u);
                }
                float close = Ease(t / gather);
                Hands(new(Mathf.Lerp(-.44f, -.58f, close), .85f, -.46f), new(Mathf.Lerp(.44f, .58f, close), .85f, -.46f));
                yield return null;
            }
            // 3) Kuleler oyuncuların önüne ve ortaya itilir.
            Vector3 Goal(int b, int level)
            {
                var up = Vector3.up * (felt + level * (thick + .0008f));
                if (b >= SeatTowers) return new Vector3((b - SeatTowers - 1) * .102f, 0, .05f) + up;
                return seats[(d + 1 + b / 2) % 4].localRotation * new Vector3(b % 2 == 0 ? -.056f : .056f, 0, -.76f) + up;
            }
            Quaternion GoalRot(int b) => Quaternion.Euler(90, b >= SeatTowers ? 0 : seats[(d + 1 + b / 2) % 4].localEulerAngles.y, 0);
            for (float t = 0; t < push; t += Time.deltaTime)
            {
                for (int k = 0; k < loose.Count; k++)
                {
                    int b = k / TowerHeight, level = k % TowerHeight;
                    float u = Ease((t - b * .02f) / (push - .22f));
                    loose[k].localPosition = Vector3.Lerp(Tower(b, level), Goal(b, level), u);
                    loose[k].localRotation = Quaternion.Slerp(Quaternion.Euler(90, turnYaw, 0), GoalRot(b), u);
                }
                float reach = Ease(t / push);
                Hands(new(-.34f, .85f, Mathf.Lerp(-.62f, -.12f, reach)), new(.34f, .85f, Mathf.Lerp(-.62f, -.12f, reach)));
                yield return null;
            }
            // 4) Kuleler erirken taşlar ıstakalara dizilir.
            centerDealt = true;
            for (int k = SeatTowers * TowerHeight; k < loose.Count; k++) loose[k].gameObject.SetActive(false);
            const int waves = 8;
            for (int wave = 1; wave <= waves; wave++)
            {
                dealtTiles = wave * 22 / waves + 1;
                ApplyDeal();
                int left = Mathf.RoundToInt(TowerHeight * (1f - wave / (float)waves));
                for (int k = 0; k < SeatTowers * TowerHeight; k++)
                    if (k % TowerHeight >= left) loose[k].gameObject.SetActive(false);
                if (sound && tileAudio != null && sfxLimiter.TryAcquire(Time.unscaledTime))
                {
                    sound.pitch = .94f + wave * .02f;
                    sound.PlayOneShot(tileAudio.PickClip(EventKind.Draw), .42f);
                }
                yield return new WaitForSeconds(.07f);
            }
            StopDeal();
        }

        // ---------- El sonu ----------

        float endSceneFrom, closeUpUntil, endSceneUntil;
        // Sahne sürerken yaz-boz defteri bekler; tıklayan hemen geçer.
        public bool EndScene => Time.time < endSceneUntil;
        public void SkipEndScene() => endSceneUntil = 0f;

        void BeginEndScene(Snapshot v)
        {
            if (Application.isBatchMode) return;
            bool won = (uint)v.winner < 4;
            endSceneFrom = Time.time;
            // Kazanan önce komşu ıstakalara vurur (FinishMoveRoutine), sonra kollarını kaldırır. Ardından kamera
            // masaya döner; ötekiler başını sallayıp ıstakasını çevirirken görülür, en son defter açılır.
            float cheer = !won ? -.5f : v.chairs[v.winner].finishMove == 2 ? 2.2f : 1.3f;
            closeUpUntil = Time.time + cheer + 1.4f;
            endSceneUntil = Time.time + cheer + 3.1f;
            for (int s = 0; s < 4; s++)
            {
                bool happy = won && (s == v.winner || v.teams && (s - v.winner) % 2 == 0);
                if (happy) people[s].Cheer(cheer, 2.8f);
                else people[s].Sigh(cheer + 1.1f + .3f * Hash(v.turns * 5 + s), 2f);
                bool hit = won && FinishTargets(v.winner, v.chairs[v.winner].finishMove).Contains(s);
                if (s != me && !hit && !(won && s == v.winner)) app.StartCoroutine(TurnRack(s, cheer + 1.2f + .13f * s));
            }
            if (won) Attention(people[v.winner].HeadWorld, cheer + 1.1f);
        }

        // Oyuncu ıstakasını çevirip elinde kalanları masaya gösterir.
        IEnumerator TurnRack(int s, float delay)
        {
            yield return new WaitForSeconds(delay);
            for (float t = 0; ; t += Time.deltaTime)
            {
                if (!room || old == null || old.phase != Phase.HandEnd) yield break;
                float u = Ease(t / .6f);
                var pos = RackSeatedPos + new Vector3(0, .07f * Mathf.Sin(u * Mathf.PI), .02f * u);
                var rot = Quaternion.Euler(0, 180f * u, 0) * RackSeatedRot;
                var row = tiles[s] ? tiles[s].Find("Sıralar") : null;
                foreach (var part in new[] { racks[s], row })
                    if (part)
                    {
                        part.localPosition = pos;
                        part.localRotation = rot;
                    }
                if (u >= 1f) yield break;
                yield return null;
            }
        }

        void ResetRacks()
        {
            endSceneUntil = 0f;
            for (int s = 0; s < 4; s++)
                if (racks[s])
                {
                    racks[s].localPosition = RackSeatedPos;
                    racks[s].localRotation = RackSeatedRot;
                }
        }

        static int[] FinishTargets(int s, int move)
        {
            int right = (s + 1) % 4, left = (s + 3) % 4;
            return move == 1 ? new[] { left } : move == 2 ? new[] { left, right } : new[] { right };
        }

        float closeWeight, closeZoom;
        Vector3 closeFocus;

        // Pişti el/maç sonu: son kart ve yığın süpürmesi tamamlanırken kazanan taraf sevinir, defter hemen ardından açılır.
        void BeginPistiEndScene(Snapshot v)
        {
            if (Application.isBatchMode || v.pisti == null) return;
            endSceneFrom = Time.time;
            closeUpUntil = Time.time;
            endSceneUntil = Time.time + .95f;
            int winSide = v.pisti.stage == 2 ? v.pisti.winner :
                (v.pisti.lastCards != null && v.pisti.lastCards.Length == 2
                    ? (v.pisti.lastCardPoints[0] + v.pisti.lastPistiPoints[0] + v.pisti.lastMajority[0] >=
                       v.pisti.lastCardPoints[1] + v.pisti.lastPistiPoints[1] + v.pisti.lastMajority[1] ? 0 : 1)
                    : -1);
            for (int s = 0; s < 4; s++)
            {
                if (!v.pisti.Plays(s) || people[s] == null) continue;
                if (winSide >= 0 && v.pisti.Side(s) == winSide) people[s].Cheer(.18f, 1.8f);
                else if (winSide >= 0) people[s].Sigh(.28f, 1.4f);
            }
        }

        void BeginDamaEndScene(Snapshot v)
        {
            if (Application.isBatchMode || v.dama == null) return;
            endSceneFrom = Time.time;
            closeUpUntil = Time.time;
            endSceneUntil = Time.time + .95f;
            int winSide = v.dama.winnerSide;
            for (int s = 0; s < 4; s++)
            {
                if (!v.dama.Plays(s) || people[s] == null) continue;
                if (winSide >= 0 && v.dama.Side(s) == winSide) people[s].Cheer(.15f, 1.8f);
                else if (winSide >= 0) people[s].Sigh(.25f, 1.4f);
            }
        }

        // El sonu kamerası: önce son atılan taş, sonra kazanan, en son kalan taşları görmek için masanın ortası.
        // Kendi kazandığımızda kazanan yerine devrilen ıstaka gösterilir. Kuş bakışında karışmaz.
        float CloseUp(Vector3 eye, out Quaternion look)
        {
            bool on = EndScene && old != null && !cardMode && !damaMode;
            closeWeight = Mathf.MoveTowards(closeWeight, on ? 1f : 0f, Time.deltaTime * 2.8f);
            look = Quaternion.identity;
            if (closeWeight <= 0f) return 0f;
            if (on)
            {
                float t = Time.time - endSceneFrom;
                var table = room.TransformPoint(new Vector3(0, .9f, 0));
                int w = old.winner;
                closeFocus = table;
                float back = 1f;
                if ((uint)w < 4)
                {
                    var pile = seats[w].TransformPoint(Pile);
                    var hero = w == me ? racks[FinishTargets(w, old.chairs[w].finishMove)[0]].position : people[w].HeadWorld + Vector3.down * .22f;
                    back = Ease((Time.time - closeUpUntil + .5f) / .6f);
                    closeFocus = Vector3.Lerp(Vector3.Lerp(pile, hero, Ease((t - .55f) / .5f)), table, back);
                }
                closeZoom = 1f - back;
            }
            look = Quaternion.LookRotation(closeFocus - eye);
            return .92f * Ease(closeWeight) * (1f - topDownBlend);
        }

        // ---------- Bakışlar ve konuşma ----------

        Vector3 attention;
        float attentionUntil;
        readonly float[] gazeUntil = new float[RoomRules.MaxSeats];
        readonly Vector2[] gazeAt = new Vector2[RoomRules.MaxSeats];
        readonly float[] voiceSamples = new float[256];

        void Attention(Vector3 world, float time)
        {
            attention = world;
            attentionUntil = Time.time + time;
        }

        Vector2 LookFrom(int s, Vector3 world)
        {
            var d = Quaternion.Inverse(seats[s].rotation) * (world - people[s].HeadWorld + Vector3.up * .2f);
            return new Vector2(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        // Botlar taş gibi durmasın: ıstakasına, sırası gelene, ortaya bakar; atılan taşı gözüyle izler.
        void BotGaze(int s, Snapshot v, float dt)
        {
            if (Time.time >= gazeUntil[s])
            {
                gazeUntil[s] = Time.time + UnityEngine.Random.Range(1.4f, 4.5f);
                float pick = UnityEngine.Random.value;
                gazeAt[s] = v.turn == s || pick < .5f ? new Vector2(UnityEngine.Random.Range(-9f, 9f), UnityEngine.Random.Range(-25f, -17f))
                    : pick < .8f && v.turn >= 0 && v.turn < 4 ? LookFrom(s, people[v.turn].HeadWorld + Vector3.down * .15f)
                    : LookFrom(s, room.TransformPoint(new Vector3(0, .8f, 0)));
            }
            if (FaceRig.Force.HasValue) { people[s].Look = new Vector2(0, 12f); return; }
            var goal = Time.time < attentionUntil ? LookFrom(s, attention) : gazeAt[s];
            people[s].Look = Vector2.Lerp(people[s].Look, goal, 1f - Mathf.Exp(-5f * dt));
        }

        // Söz sesi çalarken karakterin çenesi sesin yüksekliğine göre açılır.
        void MoveMouth(int s)
        {
            var src = voiceSources[s];
            float level = 0f;
            if (src && src.isPlaying)
            {
                src.GetOutputData(voiceSamples, 0);
                foreach (float x in voiceSamples) level += x * x;
                level = Mathf.Clamp01(Mathf.Sqrt(level / voiceSamples.Length) * 7f);
            }
            people[s].Talk(Mathf.Max(level, app.Voice.LevelOf(s) * 1.5f)); // oyuncunun kendi sesi de ağzı oynatır
        }

        void TickMotion(Snapshot v, float dt)
        {
            shake = Mathf.Max(0f, shake - dt * 3.4f);
            for (int s = 0; s < seatCount; s++)
            {
                MoveMouth(s);
                if (!casinoMode && !parlorMode && v.chairs[s].bot && s != me &&
                    (!cardMode || (v.pisti != null && v.pisti.Plays(s))) &&
                    (!damaMode || (v.dama != null && v.dama.Plays(s))))
                    BotGaze(s, v, dt);
            }
        }
    }
}
