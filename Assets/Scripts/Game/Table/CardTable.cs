using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Okey.Core;
using Okey.Core.Pisti;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Pişti masası: elindeki kartlar sana dönük, rakiplerinki ters; ortada yığın, dağıtanın yanında deste,
    // herkesin önünde aldığı kartlar. Kartlar hedeflerine yumuşakça kayar (CardMotion).
    internal sealed class CardTable
    {
        public const float W = .074f, H = .104f, T = .0014f, Felt = .7625f;
        // Uzaktan okunsun diye ortadaki yığın ve kendi elin gerçek boydan büyük.
        const float HandScale = 1.3f, PileScale = 1.65f, DeckScale = 1.3f;
        static Material body, back, ink;
        static Font font;
        // Blender kart modeli (Tools/Blender/make_card.py) ve yüz dokuları (Tools/Cards/make_card_faces.py).
        // Yüz, ayrı yazı katmanı değil gövdenin kendi yüzeyidir: üst üste kartlarda alttakinin sayısı üsttekinden görünmez.
        static Mesh cardMesh;
        static readonly Material[] faceMats = new Material[53];
        static AudioClip flick, sweep, shuffleClip, dealClip;

        readonly Transform root;
        readonly Transform[] seats;
        readonly int me;
        readonly AudioSource audio;
        readonly Dictionary<int, CardMotion> faces = new();
        readonly List<CardMotion>[] oppHands = { new(), new(), new(), new() };
        readonly List<CardMotion> pileBacks = new();
        readonly Dictionary<int, int> playedBy = new();
        readonly Transform deckStack;
        readonly Transform[] takenStacks = new Transform[4];
        int[] hand = new int[0];
        int hovered = -1;
        float topDownBlend;
        PistiInfo info;
        bool pendingDealAnim;
        int lastPlayedCard = -1, lastPlayedSeat = -1;

        public CardTable(Transform room, Transform[] seats, int me)
        {
            this.seats = seats;
            this.me = me;
            root = Root(room, "Kartlar");
            EnsureAssets();
            audio = root.gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = .6f;
            audio.volume = .8f;
            deckStack = Stack("Deste");
            for (int s = 0; s < 4; s++) takenStacks[s] = Stack("AlınanKartlar");
        }

        public int Hovered => hovered;
        public void Hover(int id) => hovered = id;
        public bool InHand(int id) => System.Array.IndexOf(hand, id) >= 0;
        public void SetVolumeScale(float scale) { if (audio) audio.volume = .8f * Mathf.Clamp01(scale); }

        static void EnsureAssets()
        {
            if (body) return;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Yazı malzemesi derinlik testli olmalı: yoksa yığında alttaki kartların yazısı üsttekinin üstüne biner.
            ink = TableText(font);
            body = new Material(Bootstrap.Current.lit);
            body.SetColor("_BaseColor", new Color32(226, 220, 207, 255));
            body.SetFloat("_Smoothness", .08f);
            back = new Material(Bootstrap.Current.lit);
            back.SetTexture("_BaseMap", BackTexture());
            back.SetColor("_BaseColor", Color.white);
            back.SetFloat("_Smoothness", .25f);
            var model = Resources.Load<GameObject>("Cards/Kart");
            cardMesh = model ? model.GetComponentInChildren<MeshFilter>()?.sharedMesh : null;
            if (cardMesh && cardMesh.subMeshCount < 3) cardMesh = null;
            flick = Noise("KartSesi", .085f, 55f, .55f);
            sweep = Noise("KartToplama", .32f, 9f, .35f);
            shuffleClip = Resources.Load<AudioClip>("Audio/Shuffle");
            dealClip = Resources.Load<AudioClip>("Audio/Deal");
        }

        // Kart arkası: koyu kırmızı zemin, açık baklava kafes ve krem çerçeve.
        static Texture2D BackTexture()
        {
            const int w = 128, h = 180;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            var px = new Color32[w * h];
            var cream = new Color32(240, 228, 204, 255);
            var red = new Color32(138, 24, 30, 255);
            var light = new Color32(176, 52, 54, 255);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int border = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    Color32 c;
                    if (border < 7) c = cream;
                    else if (border < 9) c = red;
                    else if (border < 11) c = cream;
                    else
                    {
                        float u = (x + y) % 16, v = (x - y + 1600) % 16;
                        c = u < 2 || v < 2 ? light : red;
                    }
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        static AudioClip Noise(string name, float seconds, float decay, float gain)
        {
            int rate = 44100, n = Mathf.CeilToInt(rate * seconds);
            var data = new float[n];
            var rnd = new System.Random(name.Length * 7);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float white = (float)(rnd.NextDouble() * 2 - 1);
                lp += (white - lp) * .35f;
                float env = Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 900f);
                data[i] = (white - lp) * env * gain;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        Transform Stack(string name)
        {
            var t = Root(root, name);
            var b = Box(t, default, new(W, 1, H), 0xf6f2e8);
            b.name = "Gövde";
            b.GetComponent<Renderer>().sharedMaterial = body;
            var top = Box(t, default, new(W * .94f, .0003f, H * .95f), 0);
            top.name = "Sırt";
            top.GetComponent<Renderer>().sharedMaterial = back;
            t.gameObject.SetActive(false);
            return t;
        }

        static void SetStack(Transform stack, int count, (Vector3 pos, Quaternion rot) pose)
        {
            stack.gameObject.SetActive(count > 0);
            if (count <= 0) return;
            float h = Mathf.Max(T, count * T * 1.1f);
            stack.localPosition = pose.pos;
            stack.localRotation = pose.rot;
            stack.localScale = new Vector3(DeckScale, 1, DeckScale);
            var b = stack.Find("Gövde");
            b.localScale = new Vector3(W, h, H);
            b.localPosition = new Vector3(0, h * .5f, 0);
            stack.Find("Sırt").localPosition = new Vector3(0, h + .0002f, 0);
        }

        CardMotion MakeCard(int id, (Vector3 pos, Quaternion rot) spawn) => NewCard(root, id, spawn);

        internal static AudioClip FlickClip { get { EnsureAssets(); return flick; } }
        internal static AudioClip SweepClip { get { EnsureAssets(); return sweep; } }

        // Karta tıklanabilirlik: kart masalarında (Batak, King…) eldeki kartın sırası index olarak gider.
        internal static void SetClickable(CardMotion m, Spot spot, int index, int sub, bool on)
        {
            var hit = m.GetComponent<Hit>();
            if (on && !hit)
            {
                m.gameObject.AddComponent<BoxCollider>().size = new Vector3(W, T * 6, H);
                hit = m.gameObject.AddComponent<Hit>();
            }
            else if (!on && hit)
            {
                Object.Destroy(hit);
                Object.Destroy(m.GetComponent<BoxCollider>());
                return;
            }
            if (!on) return;
            hit.spot = spot;
            hit.index = index;
            hit.subIndex = sub;
        }

        // Kumar masaları da aynı kartları kullanır. id < 0: kapalı kart.
        internal static CardMotion NewCard(Transform root, int id, (Vector3 pos, Quaternion rot) spawn)
        {
            EnsureAssets();
            bool joker = id == 52;
            var t = Root(root, joker ? "Joker" : id >= 0 ? new Card(id).ToString() : "Kart");
            var faceMat = id >= 0 ? Face(id) : null;
            if (cardMesh && (id < 0 || faceMat))
            {
                var g = new GameObject("Gövde");
                g.transform.SetParent(t, false);
                g.AddComponent<MeshFilter>().sharedMesh = cardMesh;
                var r = g.AddComponent<MeshRenderer>();
                // Yuva sırası: 0 yüz (üst), 1 arka (alt), 2 kenar. Kapalı kart (id -1) arkası üstte durur.
                r.sharedMaterials = new[] { faceMat ? faceMat : back, back, body };
            }
            else
            {
                var b = Box(t, default, new(W, T, H), 0xf6f2e8);
                b.GetComponent<Renderer>().sharedMaterial = body;
                var plate = Box(t, new(0, id >= 0 ? -T * .5f - .0002f : T * .5f + .0002f, 0), new(W * .94f, .0003f, H * .95f), 0);
                plate.GetComponent<Renderer>().sharedMaterial = back;
                if (joker) PrintJoker(t);
                else if (id >= 0) PrintFace(t, new Card(id));
            }
            t.localPosition = spawn.pos;
            t.localRotation = spawn.rot;
            var m = t.gameObject.AddComponent<CardMotion>();
            m.Set(spawn.pos, spawn.rot);
            return m;
        }

        static Material Face(int id)
        {
            if ((uint)id >= faceMats.Length) return null;
            if (faceMats[id]) return faceMats[id];
            var tex = Resources.Load<Texture2D>($"Cards/Faces/k{id:00}");
            if (!tex) return null;
            tex.mipMapBias = -.7f; // uzaktan bakınca yazı bulanıklaşmasın
            var m = new Material(Bootstrap.Current.lit) { name = "KartYüzü " + id };
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", .22f);
            return faceMats[id] = m;
        }

        // Konken jokeri: iki renkli yıldız ve dikey JOKER yazısı.
        static void PrintJoker(Transform card)
        {
            float top = T * .5f + .0004f;
            var red = new Color(.78f, .1f, .12f);
            var dark = new Color(.07f, .07f, .08f);
            Ink(card, "J\nO\nK\nE\nR", new(-W * .5f + .0095f, top, H * .5f - .005f), 0, .0085f, red, TextAnchor.UpperCenter);
            Ink(card, "J\nO\nK\nE\nR", new(W * .5f - .0095f, top, -H * .5f + .005f), 180, .0085f, dark, TextAnchor.UpperCenter);
            Ink(card, "JOKER", new(0, top, .004f), 0, .016f, red, TextAnchor.MiddleCenter);
        }

        static void PrintFace(Transform card, Card c)
        {
            var ink = c.IsRed ? new Color(.78f, .1f, .12f) : new Color(.07f, .07f, .08f);
            string rank = c.RankText, suit = Card.SuitSymbols[c.Suit];
            float top = T * .5f + .0004f;
            Ink(card, rank + "\n" + suit, new(-W * .5f + .0095f, top, H * .5f - .005f), 0, .0125f, ink, TextAnchor.UpperCenter);
            Ink(card, rank + "\n" + suit, new(W * .5f - .0095f, top, -H * .5f + .005f), 180, .0125f, ink, TextAnchor.UpperCenter);
            // Ortada iri sayı ve renk: masanın öbür ucundan da okunur.
            Ink(card, rank, new(0, top, .01f), 0, rank.Length > 1 ? .03f : .036f, ink, TextAnchor.MiddleCenter);
            Ink(card, suit, new(0, top, -.025f), 0, .026f, ink, TextAnchor.MiddleCenter);
        }

        static void Ink(Transform card, string text, Vector3 pos, float yaw, float lineHeight, Color color, TextAnchor anchor)
        {
            var t = Root(card, "Yazı", pos);
            t.localRotation = Quaternion.Euler(90, yaw, 0);
            var tm = t.gameObject.AddComponent<TextMesh>();
            tm.font = font;
            t.GetComponent<MeshRenderer>().sharedMaterial = ink;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = .5f;
            tm.lineSpacing = .9f;
            tm.fontStyle = FontStyle.Bold;
            tm.alignment = TextAlignment.Center;
            tm.anchor = anchor;
            tm.color = color;
            t.localScale = Vector3.one * (lineHeight / 3.2f);
        }

        Vector3 SeatPoint(int s, Vector3 local) => seats[s].localRotation * local;

        (Vector3, Quaternion) HandPose(int s, int k, int n)
        {
            bool mine = s == me;
            float off = k - (n - 1) * .5f;
            float td = mine ? topDownBlend : 0f;
            float tilt = mine ? Mathf.Lerp(-62f, -16f, td) : -72f;
            float size = mine ? Mathf.Lerp(HandScale, 1.55f, td) : 1f;
            float spacing = mine ? Mathf.Lerp(.084f * HandScale, .094f * 1.55f, td) : .05f;
            float zPos = mine ? Mathf.Lerp(-.98f, -.88f, td) : -1.0f;
            float yPos = Felt + H * .5f * size * Mathf.Sin(-tilt * Mathf.Deg2Rad) + .004f + td * .06f;
            var local = new Vector3(off * spacing, yPos, zPos);
            var rot = Quaternion.Euler(tilt, 0, 0) * Quaternion.Euler(0, off * (mine ? 2.5f : 5f), 0);
            if (!mine) rot *= Quaternion.Euler(0, 0, 180);
            if (mine && hand.Length > k && hand[k] == hovered) local += rot * Vector3.forward * .024f;
            return (SeatPoint(s, local), seats[s].localRotation * rot);
        }

        (Vector3, Quaternion) PilePose(int i, int id)
        {
            float jx = (id * 53 % 9 - 4) * .003f, jz = (id * 29 % 9 - 4) * .003f, yaw = id * 37 % 31 - 15;
            // Kartlar arası en az kalınlık + yazı kabartısı (.0018); daha az olursa alttaki kartın sayısı üstteki kartın içinden görünür.
            return (new Vector3(jx * PileScale, Felt + (T * .5f + (i + .5f) * .0021f) * PileScale, jz * PileScale), seats[me].localRotation * Quaternion.Euler(0, yaw, 0));
        }

        (Vector3, Quaternion) PileBackPose(int i) =>
            (new Vector3(0, Felt + (T * .5f + i * T * 1.2f) * PileScale, 0), Quaternion.Euler(0, 40 + i * 33, 0));

        (Vector3, Quaternion) DeckPose() =>
            (SeatPoint(info?.dealer ?? 0, new Vector3(-.5f, Felt, -.52f)), seats[info?.dealer ?? 0].localRotation * Quaternion.Euler(0, 24, 0));

        (Vector3, Quaternion) DeckTop()
        {
            var (pos, rot) = DeckPose();
            return (pos + Vector3.up * ((info?.deck ?? 0) * T * 1.1f + T), rot);
        }

        (Vector3, Quaternion) TakenPose(int s) =>
            (SeatPoint(s, new Vector3(.5f, Felt, -.6f)), seats[s].localRotation * Quaternion.Euler(0, -14, 0));

        (Vector3, Quaternion) TakenTop(int s)
        {
            var (pos, rot) = TakenPose(s);
            return (pos + Vector3.up * ((info?.captured?[s] ?? 0) * T * 1.1f + T * 2), rot);
        }

        (Vector3, Quaternion) HandCenter(int s)
        {
            int n = Mathf.Max(1, s == me ? hand.Length : oppHands[s].Count);
            var (pos, rot) = HandPose(s, (n - 1) / 2, n);
            return (pos + Vector3.up * .05f, rot);
        }

        public void Animate(EventKind kind, int seat, int value)
        {
            if (kind == EventKind.CardPlayed)
            {
                if (value >= 0)
                {
                    playedBy[value] = seat;
                    lastPlayedCard = value;
                    lastPlayedSeat = seat;
                }
                if (audio && flick)
                {
                    audio.pitch = Random.Range(.93f, 1.08f);
                    audio.PlayOneShot(flick, .9f);
                }
            }
            else if (kind is EventKind.CardCaptured or EventKind.CardPisti)
            {
                if (audio && sweep)
                {
                    audio.pitch = kind == EventKind.CardPisti ? 1.15f : 1f;
                    audio.PlayOneShot(sweep, .85f);
                }
            }
            else if (kind == EventKind.CardDeal)
            {
                pendingDealAnim = true;
                if (audio)
                {
                    bool initialShuffle = info == null || info.deck >= 36;
                    if (initialShuffle && shuffleClip)
                    {
                        audio.pitch = Random.Range(.97f, 1.03f);
                        audio.PlayOneShot(shuffleClip, .85f);
                    }
                    else
                    {
                        audio.pitch = Random.Range(.96f, 1.05f);
                        audio.PlayOneShot(dealClip ? dealClip : sweep, .9f);
                    }
                }
            }
        }

        public void Refresh(Snapshot v)
        {
            info = v.pisti;
            if (info == null) return;
            bool dealing = pendingDealAnim;
            pendingDealAnim = false;
            int dealIndex = 0;

            hand = info.hand ?? new int[0];
            var keep = new HashSet<int>();
            for (int k = 0; k < hand.Length; k++)
            {
                int id = hand[k];
                keep.Add(id);
                bool isNew = !faces.ContainsKey(id);
                if (isNew) faces[id] = MakeCard(id, DeckTop());
                SetHit(faces[id], id, true);
                faces[id].ShowFace(true);
                if (isNew)
                {
                    float delay = dealing ? .22f + dealIndex * .075f : dealIndex * .045f;
                    dealIndex++;
                    var pose = HandPose(me, k, hand.Length);
                    faces[id].MoveDelayed(pose.Item1, pose.Item2, Mathf.Lerp(HandScale, 1.55f, topDownBlend), delay, .07f);
                }
            }
            var pile = info.pile ?? new int[0];
            int down = 0;
            for (int i = 0; i < pile.Length; i++)
            {
                int id = pile[i];
                if (id < 0) { down++; continue; }
                keep.Add(id);
                bool isNew = !faces.TryGetValue(id, out var m);
                if (isNew)
                {
                    var from = playedBy.TryGetValue(id, out int s) && s != me ? HandCenter(s) : DeckTop();
                    m = faces[id] = MakeCard(id, from);
                }
                SetHit(m, id, false);
                m.ShowFace(true);
                var pPose = PilePose(i, id);
                if (isNew && dealing && !playedBy.ContainsKey(id))
                {
                    float delay = .22f + dealIndex * .075f;
                    dealIndex++;
                    m.MoveDelayed(pPose.Item1, pPose.Item2, PileScale, delay, .06f);
                }
                else
                {
                    m.Set(pPose, PileScale);
                }
            }

            int taker = info.lastCapturer >= 0 ? info.lastCapturer : me;
            var retiredIds = faces.Keys.Where(id => !keep.Contains(id)).ToList();
            bool captured = pile.Length == 0 && (retiredIds.Count > 0 || pileBacks.Count > 0);
            if (captured && lastPlayedCard >= 0 && !faces.ContainsKey(lastPlayedCard) && lastPlayedSeat >= 0)
            {
                // Rakibin (veya elimizden yeni çıkan) toplama kartını önce ortaya uçur, sonra yığınla birlikte kazananın destesine çek.
                var capCard = MakeCard(lastPlayedCard, lastPlayedSeat == me ? HandCenter(me) : HandCenter(lastPlayedSeat));
                capCard.ShowFace(true);
                var centerPose = PilePose(retiredIds.Count + pileBacks.Count, lastPlayedCard);
                capCard.Set(centerPose, PileScale);
                capCard.CaptureTo(TakenTop(taker), .30f);
                lastPlayedCard = -1;
            }

            int capIdx = 0;
            foreach (int id in retiredIds)
            {
                if (captured)
                {
                    if (id == lastPlayedCard)
                    {
                        faces[id].Set(PilePose(retiredIds.Count + pileBacks.Count, id), PileScale);
                        lastPlayedCard = -1;
                    }
                    faces[id].CaptureTo(TakenTop(taker), .28f + capIdx * .025f);
                    capIdx++;
                }
                else
                {
                    faces[id].Retire(TakenTop(taker));
                }
                faces.Remove(id);
                playedBy.Remove(id);
            }
            Sync(pileBacks, down, PileBackPose, TakenTop(taker), PileScale, dealing, captured, ref dealIndex, ref capIdx);
            for (int s = 0; s < 4; s++)
            {
                if (s == me) continue;
                int n = info.Plays(s) ? info.handCounts[s] : 0;
                int seat = s;
                Sync(oppHands[s], n, k => HandPose(seat, k, n), null, 1f, dealing, false, ref dealIndex, ref capIdx);
            }
            SetStack(deckStack, info.deck, DeckPose());
            for (int s = 0; s < 4; s++) SetStack(takenStacks[s], info.captured[s], TakenPose(s));
        }

        void Sync(List<CardMotion> list, int n, System.Func<int, (Vector3, Quaternion)> pose, (Vector3, Quaternion)? retireTo, float size,
            bool dealing, bool captured, ref int dealIndex, ref int capIdx)
        {
            while (list.Count > n)
            {
                var m = list[list.Count - 1];
                list.RemoveAt(list.Count - 1);
                if (retireTo.HasValue)
                {
                    if (captured) m.CaptureTo(retireTo.Value, .28f + (capIdx++) * .025f);
                    else m.Retire(retireTo.Value);
                }
                else if (m) Object.Destroy(m.gameObject);
            }
            int prevCount = list.Count;
            while (list.Count < n) list.Add(MakeCard(-1, DeckTop()));
            for (int i = 0; i < list.Count; i++)
            {
                var targetPose = pose(i);
                if (i >= prevCount && dealing)
                {
                    float delay = .22f + (dealIndex++) * .065f;
                    list[i].MoveDelayed(targetPose.Item1, targetPose.Item2, size, delay, .065f);
                }
                else
                {
                    list[i].Set(targetPose, size);
                }
            }
        }

        static void SetHit(CardMotion m, int id, bool on)
        {
            var hit = m.GetComponent<Hit>();
            if (on && !hit)
            {
                m.gameObject.AddComponent<BoxCollider>().size = new Vector3(W, T * 6, H);
                hit = m.gameObject.AddComponent<Hit>();
                hit.spot = Spot.Card;
                hit.index = id;
            }
            else if (!on && hit)
            {
                Object.Destroy(hit);
                Object.Destroy(m.GetComponent<BoxCollider>());
            }
        }

        public void Tick(float topDown = 0f)
        {
            topDownBlend = Mathf.Clamp01(topDown);
            float scale = Mathf.Lerp(HandScale, 1.55f, topDownBlend);
            for (int k = 0; k < hand.Length; k++)
                if (faces.TryGetValue(hand[k], out var m) && !m.IsDelayed) m.Set(HandPose(me, k, hand.Length), scale);
        }

        public void BurstPisti(bool jack)
        {
            if (!root) return;
            var fx = Root(root, "PistiKutlamaFX", new Vector3(0, Felt + .02f, 0));
            fx.gameObject.AddComponent<PistiBurstFX>().Init(jack);
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
        }
    }

    // Pişti veya Vale Piştisi yapıldığında masanın ortasında parlayan halka ve yükselen kıvılcımlar.
    internal sealed class PistiBurstFX : MonoBehaviour
    {
        Light glow;
        Transform ring;
        readonly List<(Transform t, Vector3 vel)> sparks = new();
        float elapsed;
        const float Duration = 1.65f;

        public void Init(bool jack)
        {
            int mainCol = jack ? 0xff5a4f : 0xffd166;
            int altCol = jack ? 0xffd166 : 0xfff0b8;
            ring = Disc(transform, Vector3.zero, .12f, .006f, mainCol, true);
            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = jack ? new Color(1f, .42f, .32f) : new Color(1f, .84f, .38f);
            glow.range = 2.6f;
            glow.intensity = jack ? 7.5f : 5.5f;
            glow.shadows = LightShadows.None;

            int count = jack ? 22 : 14;
            for (int i = 0; i < count; i++)
            {
                float a = i * (Mathf.PI * 2f / count) + Random.Range(-.15f, .15f);
                float spd = Random.Range(.35f, .95f);
                var sp = Ball(transform, new Vector3(Mathf.Cos(a) * .04f, .02f, Mathf.Sin(a) * .04f),
                    Vector3.one * Random.Range(.016f, .028f), i % 2 == 0 ? mainCol : altCol, true);
                sparks.Add((sp, new Vector3(Mathf.Cos(a) * spd, Random.Range(.65f, 1.35f), Mathf.Sin(a) * spd)));
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / Duration);
            if (ring)
            {
                float s = Mathf.Lerp(1f, 5.2f, 1f - Mathf.Pow(1f - t, 2f));
                ring.localScale = new Vector3(.12f * s, .003f * (1f - t), .12f * s);
            }
            if (glow) glow.intensity = Mathf.Lerp(6.5f, 0f, t);
            for (int i = 0; i < sparks.Count; i++)
            {
                var (tr, vel) = sparks[i];
                if (!tr) continue;
                vel.y -= 1.6f * dt;
                tr.localPosition += vel * dt;
                tr.localScale = Vector3.one * Mathf.Lerp(.024f, .001f, t);
                sparks[i] = (tr, vel);
            }
            if (elapsed >= Duration) Destroy(gameObject);
        }
    }

    // Her kart kendi hedefine kayar; dağıtım ve toplama animasyonlarında gecikme ve yay yüksekliği desteklenir.
    internal sealed class CardMotion : MonoBehaviour
    {
        Vector3 pos, startPos, pendingPos;
        Quaternion rot, pendingRot;
        float dieAt = -1, startAt = -1, flightStart = -1, arcHeight;
        float scale = 1f, pendingScale = 1f;
        bool hasPending, hideFaceOnPending;
        System.Action onStartAction;

        public bool IsDelayed => hasPending && Time.time < startAt;

        public void Set((Vector3 pos, Quaternion rot) pose, float size = 1f) => Set(pose.pos, pose.rot, size);
        public void Set(Vector3 p, Quaternion r, float size = 1f)
        {
            pos = p;
            rot = r;
            scale = size;
        }

        public void MoveDelayed(Vector3 p, Quaternion r, float size, float delay, float arc = .06f, System.Action onStart = null)
        {
            pendingPos = p;
            pendingRot = r;
            pendingScale = size;
            startAt = Time.time + Mathf.Max(0f, delay);
            arcHeight = arc;
            onStartAction = onStart;
            hasPending = true;
            hideFaceOnPending = false;
        }

        bool faceShown = true;
        public void ShowFace(bool on)
        {
            if (faceShown == on) return;
            faceShown = on;
            foreach (var text in GetComponentsInChildren<TextMesh>(true))
                text.GetComponent<MeshRenderer>().enabled = on;
            // Blender modelli kart: yüz yuvası ya baskılı yüz ya da düz kart rengi.
            var body = transform.Find("Gövde");
            var r = body ? body.GetComponent<MeshRenderer>() : null;
            if (r && r.sharedMaterials.Length == 3)
            {
                if (printed == null) printed = r.sharedMaterials[0];
                var mats = r.sharedMaterials;
                mats[0] = on ? printed : mats[2];
                r.sharedMaterials = mats;
            }
        }

        Material printed;

        public void Retire((Vector3 pos, Quaternion rot) to)
        {
            ShowFace(false);
            Set(to);
            dieAt = Time.time + .55f;
            StripHit();
        }

        // Toplama animasyonu: kart önce kısa süre masada görünür kalır, sonra alan oyuncunun yığınına kavisle uçar.
        public void CaptureTo((Vector3 pos, Quaternion rot) to, float delay)
        {
            pendingPos = to.pos;
            pendingRot = to.rot;
            pendingScale = 1f;
            startAt = Time.time + Mathf.Max(0f, delay);
            arcHeight = .09f;
            hasPending = true;
            hideFaceOnPending = true;
            onStartAction = null;
            dieAt = startAt + .55f;
            StripHit();
        }

        void StripHit()
        {
            var hit = GetComponent<Hit>();
            if (hit) Destroy(hit);
            var col = GetComponent<BoxCollider>();
            if (col) Destroy(col);
        }

        void Update()
        {
            if (hasPending && Time.time >= startAt)
            {
                hasPending = false;
                startPos = transform.localPosition;
                flightStart = Time.time;
                if (hideFaceOnPending) ShowFace(false);
                pos = pendingPos;
                rot = pendingRot;
                scale = pendingScale;
                var cb = onStartAction;
                onStartAction = null;
                cb?.Invoke();
            }

            float k = 1f - Mathf.Exp(-11f * Time.deltaTime);
            Vector3 nextPos = Vector3.Lerp(transform.localPosition, pos, k);
            if (arcHeight > 0.001f && flightStart > 0f)
            {
                float progress = Mathf.Clamp01((Time.time - flightStart) / .34f);
                if (progress < 1f) nextPos.y = Mathf.Max(nextPos.y, Mathf.Lerp(startPos.y, pos.y, progress) + Mathf.Sin(progress * Mathf.PI) * arcHeight);
                else arcHeight = 0f;
            }
            transform.localPosition = nextPos;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, rot, k);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * scale, k);
            if (dieAt > 0 && Time.time >= dieAt) Destroy(gameObject);
        }
    }
}
