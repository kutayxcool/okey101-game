using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Okey.Core;
using Okey.Core.Pisti;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Pişti masası: elindeki kartlar sana dönük, rakiplerinki ters; ortada yığın, dağıtanın yanında deste,
    // herkesin önünde aldığı kartlar. El başında 3B deste karıştırma (Shuffle.wav) ve sırayla kart dağıtımı
    // (Deal.wav), kart atış yayı ve toplama süpürme animasyonları (CardMotion) burada yürütülür.
    internal sealed class CardTable
    {
        public const float W = .074f, H = .104f, T = .0014f, Felt = .7625f;
        // Uzaktan okunsun diye ortadaki yığın ve kendi elin gerçek boydan büyük.
        const float HandScale = 1.3f, PileScale = 1.65f, DeckScale = 1.3f;

        // Shuffle.wav (2.92s) ve Deal.wav (2.50s) dosyalarındaki baştaki/sondaki ölü sessizliği kırparak
        // animasyonla milisaniye düzeyinde eşzamanlı çalınmasını sağlayan aktif aralıklar.
        internal const float ShuffleTrimStart = 0.98f, ShuffleTrimEnd = 1.66f;
        internal const float DealTrimStart = 0.22f, DealTrimEnd = 1.74f;
        internal const float ShuffleDuration = 1.88f;

        static Material body, back, ink;
        static Font font;
        // Blender kart modeli (Tools/Blender/make_card.py) ve yüz dokuları (Tools/Cards/make_card_faces.py).
        // Yüz, ayrı yazı katmanı değil gövdenin kendi yüzeyidir: üst üste kartlarda alttakinin sayısı üsttekinden görünmez.
        static Mesh cardMesh;
        static readonly Material[] faceMats = new Material[53];
        static AudioClip flick, sweep, shuffleClip, dealClip, shuffleTrimmed, dealTrimmed;

        readonly MonoBehaviour host;
        readonly Transform root;
        readonly Transform[] seats;
        readonly PlayerFigure[] people;
        readonly System.Action<float> onShake;
        readonly int me;
        readonly AudioSource audio, dealAudio;
        readonly Dictionary<int, CardMotion> faces = new();
        readonly List<CardMotion>[] oppHands = { new(), new(), new(), new() };
        readonly List<CardMotion> pileBacks = new();
        readonly Dictionary<int, int> playedBy = new();
        readonly (Vector3 pos, Quaternion rot)?[] removedOppPose = new (Vector3, Quaternion)?[4];
        readonly Transform deckStack;
        readonly Transform[] takenStacks = new Transform[4];
        readonly int[] visualCaptured = new int[4];
        readonly List<Transform> shuffleCards = new();
        readonly List<Transform> handHitSlots = new();
        int[] hand = new int[0];
        int hovered = -1;
        float topDownBlend;
        float volumeScale = 1f;
        PistiInfo info;
        bool pendingDealAnim, pendingPistiFlag;
        int lastPlayedCard = -1, lastPlayedSeat = -1;
        int lastHandNumber = -1, lastDeckCount = -1, lastStage = -1;
        int visualDeckCount;
        bool isShuffling, isDealing;
        Coroutine activeRoutine;
        readonly List<Coroutine> extraRoutines = new();

        public CardTable(Transform room, Transform[] seats, int me,
            MonoBehaviour host = null, PlayerFigure[] people = null, System.Action<float> onShake = null)
        {
            this.host = host;
            this.seats = seats;
            this.people = people;
            this.onShake = onShake;
            this.me = me;
            root = Root(room, "Kartlar");
            EnsureAssets();
            audio = root.gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = .55f;
            audio.volume = .8f;
            dealAudio = root.gameObject.AddComponent<AudioSource>();
            dealAudio.spatialBlend = .45f;
            dealAudio.volume = .85f;
            deckStack = Stack("Deste");
            for (int s = 0; s < 4; s++) takenStacks[s] = Stack("AlınanKartlar");
        }

        public int Hovered => hovered;
        public bool IsShuffling => isShuffling;
        public bool IsDealing => isShuffling || isDealing;
        public void Hover(int id) => hovered = id;
        public bool InHand(int id) => System.Array.IndexOf(hand, id) >= 0;

        public void SetVolumeScale(float scale)
        {
            volumeScale = Mathf.Clamp01(scale);
            if (audio) audio.volume = .8f * volumeScale;
            if (dealAudio) dealAudio.volume = .85f * volumeScale;
        }

        internal static AudioClip TrimClip(AudioClip src, float startSec, float endSec, string name)
        {
            if (!src) return null;
            try
            {
                if (src.loadState != AudioDataLoadState.Loaded) src.LoadAudioData();
                int freq = src.frequency;
                int channels = src.channels;
                int totalFrames = src.samples;
                if (freq <= 0 || channels <= 0 || totalFrames <= 0) return src;
                int s0 = Mathf.Clamp(Mathf.FloorToInt(startSec * freq), 0, totalFrames - 1);
                int s1 = Mathf.Clamp(Mathf.CeilToInt(endSec * freq), s0 + 1, totalFrames);
                int frames = s1 - s0;
                var data = new float[frames * channels];
                if (!src.GetData(data, s0)) return src;
                // Baş ve sonda 10 ms yumuşak geçiş: çıtırtı olmasın.
                int fade = Mathf.Min(frames / 4, Mathf.Max(1, freq / 100));
                for (int i = 0; i < fade; i++)
                {
                    float wIn = i / (float)fade;
                    float wOut = (fade - 1 - i) / (float)fade;
                    for (int c = 0; c < channels; c++)
                    {
                        data[i * channels + c] *= wIn;
                        data[(frames - 1 - i) * channels + c] *= wOut;
                    }
                }
                var trimmed = AudioClip.Create(name, frames, channels, freq, false);
                trimmed.SetData(data, 0);
                return trimmed;
            }
            catch
            {
                return src;
            }
        }

        // Dağıtım kart sayısına göre adım süresi, uçuş süresi ve Deal.wav hızını eşzamanlı hesaplar.
        internal static void ComputeDealTiming(int cardCount, bool initialDeal, out float step, out float flight, out float dealPitch, out float totalDuration)
        {
            int n = Mathf.Max(1, cardCount);
            if (initialDeal)
            {
                step = n <= 12 ? .115f : .082f;
                flight = n <= 12 ? .34f : .32f;
            }
            else
            {
                step = n <= 8 ? .165f : .095f;
                flight = n <= 8 ? .34f : .32f;
            }
            totalDuration = (n - 1) * step + flight;
            float clipLen = DealTrimEnd - DealTrimStart;
            dealPitch = Mathf.Clamp(clipLen / Mathf.Max(.4f, totalDuration - .04f), .84f, 1.12f);
        }

        static void EnsureAssets()
        {
            if (body) return;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Yazı malzemesi derinlik testli olmalı: yoksa yığında alttaki kartların yazısı üsttekinin üstüne biner.
            ink = TableText(font);
            body = Print();
            body.SetColor("_BaseColor", new Color32(226, 220, 207, 255));
            body.SetFloat("_Smoothness", .08f);
            back = Print();
            Reback();
            back.SetColor("_BaseColor", Color.white);
            back.SetFloat("_Smoothness", .25f);
            var model = Resources.Load<GameObject>("Cards/Kart");
            cardMesh = model ? model.GetComponentInChildren<MeshFilter>()?.sharedMesh : null;
            if (cardMesh && cardMesh.subMeshCount < 3) cardMesh = null;
            flick = Noise("KartSesi", .085f, 55f, .55f);
            sweep = Noise("KartToplama", .32f, 9f, .35f);
            shuffleClip = Resources.Load<AudioClip>("Audio/Shuffle");
            dealClip = Resources.Load<AudioClip>("Audio/Deal");
            shuffleTrimmed = TrimClip(shuffleClip, ShuffleTrimStart, ShuffleTrimEnd, "ShuffleTrim");
            dealTrimmed = TrimClip(dealClip, DealTrimStart, DealTrimEnd, "DealTrim");
        }

        /// <summary>Kart sırtını seçilen desenle değiştirir.</summary>
        internal static void Reback()
        {
            if (!back) return; // ilk destede kurulur
            back.SetTexture("_BaseMap", TableSet.Back() is { } own ? own : classic ? classic : classic = BackTexture());
        }
        static Texture2D classic;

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
            if (!stack) return;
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

        Transform MakeShufflePropCard()
        {
            var t = Root(root, "KarıştırmaKartı");
            if (cardMesh)
            {
                var g = new GameObject("Gövde");
                g.transform.SetParent(t, false);
                g.AddComponent<MeshFilter>().sharedMesh = cardMesh;
                g.AddComponent<MeshRenderer>().sharedMaterials = new[] { back, back, body };
            }
            else
            {
                var b = Box(t, default, new(W, T, H), 0xf6f2e8);
                b.GetComponent<Renderer>().sharedMaterial = body;
                var plate = Box(t, new(0, T * .5f + .0002f, 0), new(W * .94f, .0003f, H * .95f), 0);
                plate.GetComponent<Renderer>().sharedMaterial = back;
            }
            t.localScale = Vector3.one * DeckScale;
            return t;
        }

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
                var rear = HouseArt.CardBack(back);
                r.sharedMaterials = new[] { faceMat ? faceMat : rear, rear, body };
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
            var m = Print("KartYüzü " + id);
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

        (Vector3, Quaternion) HandBasePose(int s, int k, int n)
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
            return (SeatPoint(s, local), seats[s].localRotation * rot);
        }

        (Vector3, Quaternion) HandPose(int s, int k, int n)
        {
            var (pos, rot) = HandBasePose(s, k, n);
            bool mine = s == me;
            bool isHovered = mine && !IsDealing && hand.Length > k && hand[k] == hovered;
            if (isHovered) pos += rot * Vector3.forward * .032f + Vector3.up * .014f;
            return (pos, rot);
        }

        // Alt kenar hover titremesini önlemek için eldeki kartların tıklama/hover collider'ları taban yuvada sabit durur;
        // yalnızca görsel kart nesnesi yukarı kayar.
        void SyncHandHitSlots()
        {
            float baseScale = Mathf.Lerp(HandScale, 1.55f, topDownBlend);
            while (handHitSlots.Count < hand.Length)
            {
                var slot = Root(root, "KartYuvaHit");
                var col = slot.gameObject.AddComponent<BoxCollider>();
                col.size = new Vector3(W, T * 8f, H * 1.18f);
                col.center = new Vector3(0f, 0f, H * 0.08f);
                var h = slot.gameObject.AddComponent<Hit>();
                h.spot = Spot.Card;
                h.index = -1;
                handHitSlots.Add(slot);
            }
            for (int i = 0; i < handHitSlots.Count; i++)
            {
                var slot = handHitSlots[i];
                if (!slot) continue;
                bool active = !IsDealing && i < hand.Length &&
                    faces.TryGetValue(hand[i], out var m) && m && !m.IsInFlight && !m.IsDelayed && !m.IsHidden;
                slot.gameObject.SetActive(active);
                if (!active) continue;
                var (pos, rot) = HandBasePose(me, i, hand.Length);
                slot.localPosition = pos;
                slot.localRotation = rot;
                slot.localScale = Vector3.one * baseScale;
                var hit = slot.GetComponent<Hit>();
                if (hit) hit.index = hand[i];
            }
        }

        (Vector3, Quaternion) PilePose(int i, int id)
        {
            float jx = (id * 53 % 9 - 4) * .003f, jz = (id * 29 % 9 - 4) * .003f, yaw = id * 37 % 31 - 15;
            // Kartlar arası en az kalınlık + yazı kabartısı (.0018); daha az olursa alttaki kartın sayısı üstteki kartın içinden görünür.
            return (new Vector3(jx * PileScale, Felt + (T * .5f + (i + .5f) * .0021f) * PileScale, jz * PileScale), seats[me].localRotation * Quaternion.Euler(0, yaw, 0));
        }

        (Vector3, Quaternion) PileBackPose(int i) =>
            (new Vector3(0, Felt + (T * .5f + i * T * 1.2f) * PileScale, 0), Quaternion.Euler(0, 40 + i * 33, 0));

        (Vector3 pos, Quaternion rot) DeckPose() => DeckPose(info?.dealer ?? 0);

        (Vector3 pos, Quaternion rot) DeckPose(int dealer) =>
            (SeatPoint(dealer, new Vector3(-.5f, Felt, -.52f)), seats[dealer].localRotation * Quaternion.Euler(0, 24, 0));

        (Vector3, Quaternion) DeckTop(int? deckOverride = null)
        {
            int count = deckOverride ?? (isDealing ? visualDeckCount : (info?.deck ?? 0));
            var (pos, rot) = DeckPose();
            return (pos + Vector3.up * (Mathf.Max(0, count) * T * 1.1f + T), rot);
        }

        // Kartın yüzü kapalı hâlde destenin üstünde başlangıç duruşu (uçarken yüzü açılacak kartlar için Z=180°).
        (Vector3, Quaternion) DeckTopFaceDown(int? deckOverride = null)
        {
            var (pos, rot) = DeckTop(deckOverride);
            return (pos, rot * Quaternion.Euler(0, 0, 180f));
        }

        (Vector3, Quaternion) TakenPose(int s) =>
            (SeatPoint(s, new Vector3(.5f, Felt, -.6f)), seats[s].localRotation * Quaternion.Euler(0, -14, 0));

        (Vector3, Quaternion) TakenTop(int s)
        {
            var (pos, rot) = TakenPose(s);
            return (pos + Vector3.up * (visualCaptured[s] * T * 1.1f + T * 2), rot);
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
                PlayFlick(Random.Range(.93f, 1.08f), .9f);
            }
            else if (kind == EventKind.CardPisti)
            {
                pendingPistiFlag = true;
            }
            else if (kind == EventKind.CardDeal)
            {
                pendingDealAnim = true;
            }
        }

        void PlayFlick(float pitch = 1f, float vol = .85f)
        {
            if (!audio || !flick) return;
            audio.pitch = pitch;
            audio.PlayOneShot(flick, vol);
        }

        void PlaySweep(bool pisti = false)
        {
            if (!audio || !sweep) return;
            audio.pitch = pisti ? 1.15f : Random.Range(.96f, 1.04f);
            audio.PlayOneShot(sweep, .88f);
        }

        void PlayShuffleClip(float pitch = 1f, float vol = .9f)
        {
            if (!dealAudio) return;
            var clip = shuffleTrimmed ? shuffleTrimmed : shuffleClip;
            if (!clip) return;
            dealAudio.Stop();
            dealAudio.clip = clip;
            dealAudio.pitch = pitch;
            dealAudio.volume = .88f * volumeScale * vol;
            dealAudio.Play();
        }

        void PlayDealClip(float pitch = 1f, float vol = .92f)
        {
            if (!dealAudio) return;
            var clip = dealTrimmed ? dealTrimmed : (dealClip ? dealClip : sweep);
            if (!clip) return;
            dealAudio.Stop();
            dealAudio.clip = clip;
            dealAudio.pitch = pitch;
            dealAudio.volume = .88f * volumeScale * vol;
            dealAudio.Play();
        }

        void StopDealAudio()
        {
            if (dealAudio && dealAudio.isPlaying) dealAudio.Stop();
        }

        void PulseDealerHand(int dealer, Vector3 roomTarget, float hold = .24f)
        {
            if (people == null || (uint)dealer >= people.Length || people[dealer] == null) return;
            var localTarget = Quaternion.Inverse(seats[dealer].localRotation) * roomTarget;
            localTarget.y = Mathf.Max(.84f, localTarget.y + .06f);
            people[dealer].Reach = localTarget;
            people[dealer].Until = Time.time + hold;
        }

        void SetDealerBothHands(int dealer, Vector3 localLeft, Vector3 localRight, float hold = .16f)
        {
            if (people == null || (uint)dealer >= people.Length || people[dealer] == null) return;
            people[dealer].LeftReach = localLeft;
            people[dealer].LeftUntil = Time.time + hold;
            people[dealer].Reach = localRight;
            people[dealer].Until = Time.time + hold;
        }

        void StopActiveRoutine(bool revealHiddenCards = false)
        {
            if (activeRoutine != null && host) host.StopCoroutine(activeRoutine);
            activeRoutine = null;
            CleanupShuffleVisuals();
            isShuffling = false;
            isDealing = false;
            StopDealAudio();
            if (revealHiddenCards) RevealAllHiddenCards();
        }

        void RevealAllHiddenCards()
        {
            float myScale = Mathf.Lerp(HandScale, 1.55f, topDownBlend);
            for (int k = 0; k < hand.Length; k++)
                if (faces.TryGetValue(hand[k], out var m) && m && m.IsHidden)
                {
                    var p = HandPose(me, k, hand.Length);
                    m.Snap(p.Item1, p.Item2, myScale);
                }
            var pile = info?.pile ?? new int[0];
            for (int i = 0; i < pile.Length; i++)
                if (pile[i] >= 0 && faces.TryGetValue(pile[i], out var m) && m && m.IsHidden)
                {
                    var p = PilePose(i, pile[i]);
                    m.Snap(p.Item1, p.Item2, PileScale);
                }
            for (int i = 0; i < pileBacks.Count; i++)
                if (pileBacks[i] && pileBacks[i].IsHidden)
                {
                    var p = PileBackPose(i);
                    pileBacks[i].Snap(p.Item1, p.Item2, PileScale);
                }
            for (int s = 0; s < 4; s++)
            {
                if (s == me) continue;
                int n = oppHands[s].Count;
                for (int k = 0; k < n; k++)
                    if (oppHands[s][k] && oppHands[s][k].IsHidden)
                    {
                        var p = HandPose(s, k, n);
                        oppHands[s][k].Snap(p.Item1, p.Item2, 1f);
                    }
            }
            if (info != null)
            {
                visualDeckCount = info.deck;
                SetStack(deckStack, visualDeckCount, DeckPose());
            }
        }

        void CleanupShuffleVisuals()
        {
            for (int i = 0; i < shuffleCards.Count; i++)
                if (shuffleCards[i]) Object.Destroy(shuffleCards[i].gameObject);
            shuffleCards.Clear();
        }

        void RunDelayed(float delay, System.Action act)
        {
            if (delay <= 0f || !host || Application.isBatchMode) { act(); return; }
            Coroutine c = null;
            c = host.StartCoroutine(DelayedCo(delay, () => { extraRoutines.Remove(c); act(); }));
            extraRoutines.Add(c);
        }

        static IEnumerator DelayedCo(float delay, System.Action act)
        {
            yield return new WaitForSeconds(delay);
            act?.Invoke();
        }

        static bool SameInts(int[] a, int[] b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static bool CardStateUnchanged(PistiInfo prev, PistiInfo cur)
        {
            if (prev == null || cur == null) return false;
            return prev.deck == cur.deck && prev.stage == cur.stage && prev.dealer == cur.dealer &&
                   prev.lastCapturer == cur.lastCapturer &&
                   SameInts(prev.hand, cur.hand) && SameInts(prev.handCounts, cur.handCounts) &&
                   SameInts(prev.pile, cur.pile) && SameInts(prev.captured, cur.captured);
        }

        static int InitialDeckCount(PistiInfo p) => 52 - 4 - 4 * (p?.players?.Length ?? 2);

        public void Refresh(Snapshot v)
        {
            var prevInfo = info;
            info = v.pisti;
            if (info == null) return;

            bool stateSame = prevInfo != null && v.handNumber == lastHandNumber && CardStateUnchanged(prevInfo, info);
            if (stateSame && !pendingDealAnim)
            {
                // Yalnızca süre sayacı, çay/sigara veya radyo güncellemesi geldi: devam eden karıştırma/dağıtımı bozma.
                return;
            }

            int initDeck = InitialDeckCount(info);
            bool allFullHands = info.players != null && info.players.Length > 0 && info.players.All(s => info.handCounts[s] == 4);
            bool zeroCaptured = info.captured != null && info.captured.All(c => c == 0);
            bool isFreshHand = info.stage == 0 && info.deck == initDeck && (info.pile?.Length ?? 0) == 4 &&
                zeroCaptured && allFullHands && (v.handNumber != lastHandNumber || lastDeckCount != info.deck);

            int prevHandCount = hand.Length;
            bool isRoundDeal = !isFreshHand && info.stage == 0 && lastDeckCount >= 0 && info.deck < lastDeckCount &&
                allFullHands && (pendingDealAnim || prevHandCount == 0);

            bool wasPisti = pendingPistiFlag;
            pendingPistiFlag = false;
            pendingDealAnim = false;
            bool animateDeal = !Application.isBatchMode && host != null;

            lastHandNumber = v.handNumber;
            lastDeckCount = info.deck;
            lastStage = info.stage;

            if (isFreshHand)
            {
                StopActiveRoutine();
                RefreshFreshHand(animateDeal);
                return;
            }

            // Kart oynandıysa ve hâlâ eski karıştırma/dağıtım çalışıyorsa gizli kartları açıp gerçek duruma geç.
            if (isShuffling || isDealing) StopActiveRoutine(revealHiddenCards: true);

            RefreshOngoing(isRoundDeal, wasPisti, animateDeal);
        }

        // El başı (ilk oyun başlangıcı, Yeni El, Yeni Maç): önce 3B deste karıştırma (Shuffle.wav),
        // hemen ardından yere 4 kart (4.'sü havada ters dönerek açılır) + oyunculara sırayla 4'er kart (Deal.wav).
        void RefreshFreshHand(bool animate)
        {
            ClearAllCards();
            for (int s = 0; s < 4; s++)
            {
                visualCaptured[s] = 0;
                SetStack(takenStacks[s], 0, TakenPose(s));
            }
            hand = info.hand ?? new int[0];
            var pile = info.pile ?? new int[0];
            int dealer = info.dealer;

            if (!animate)
            {
                // Headless / batchmode: tüm kartları anında yerine koy.
                for (int k = 0; k < hand.Length; k++)
                {
                    int id = hand[k];
                    var pose = HandPose(me, k, hand.Length);
                    var m = faces[id] = MakeCard(id, pose);
                    SetHit(m, id, false);
                    m.ShowFace(true);
                    m.Snap(pose.Item1, pose.Item2, Mathf.Lerp(HandScale, 1.55f, topDownBlend));
                }
                SyncHandHitSlots();
                int down = 0;
                for (int i = 0; i < pile.Length; i++)
                {
                    int id = pile[i];
                    if (id < 0)
                    {
                        var bp = PileBackPose(down++);
                        var bm = MakeCard(-1, bp);
                        bm.Snap(bp.Item1, bp.Item2, PileScale);
                        pileBacks.Add(bm);
                    }
                    else
                    {
                        var pp = PilePose(i, id);
                        var pm = faces[id] = MakeCard(id, pp);
                        pm.ShowFace(true);
                        pm.Snap(pp.Item1, pp.Item2, PileScale);
                    }
                }
                for (int s = 0; s < 4; s++)
                {
                    if (s == me || !info.Plays(s)) continue;
                    int n = info.handCounts[s];
                    for (int k = 0; k < n; k++)
                    {
                        var op = HandPose(s, k, n);
                        var om = MakeCard(-1, op);
                        om.Snap(op.Item1, op.Item2, 1f);
                        oppHands[s].Add(om);
                    }
                }
                visualDeckCount = info.deck;
                SetStack(deckStack, info.deck, DeckPose(dealer));
                return;
            }

            // Canlı oynanış: tüm kartları deste tepesinde gizli başlat ve sırayla dağıtım kuyruğu kur.
            visualDeckCount = 52;
            var deckSpawn = DeckTop(52);
            var deckSpawnDown = DeckTopFaceDown(52);
            var queue = new List<DealJob>(24);

            // 1) Önce yere 4 kart (3 kapalı, 4.'sü havada dönerek yüzü açık iner).
            int downIdx = 0;
            for (int i = 0; i < pile.Length; i++)
            {
                int id = pile[i];
                if (id < 0)
                {
                    var m = MakeCard(-1, deckSpawn);
                    m.HideUntilFlight();
                    pileBacks.Add(m);
                    var pose = PileBackPose(downIdx++);
                    queue.Add(new DealJob(m, pose.Item1, pose.Item2, PileScale, .085f, false, false, -1, new Vector3(0, Felt + .05f, 0)));
                }
                else
                {
                    var m = faces[id] = MakeCard(id, deckSpawnDown);
                    m.ShowFace(true);
                    m.HideUntilFlight();
                    var pose = PilePose(i, id);
                    // 4. açık kart havada biraz daha yüksek yayla açılır.
                    queue.Add(new DealJob(m, pose.Item1, pose.Item2, PileScale, .135f, false, true, -1, new Vector3(0, Felt + .08f, 0)));
                }
            }

            // 2) Herkese sırayla (dağıtanın sağından başlayarak round-robin) 4'er kart.
            var players = info.players ?? new[] { 0, 2 };
            int startIdx = (System.Array.IndexOf(players, dealer) + 1) % players.Length;
            var myCards = new CardMotion[hand.Length];
            for (int k = 0; k < hand.Length; k++)
            {
                int id = hand[k];
                var m = faces[id] = MakeCard(id, deckSpawnDown);
                SetHit(m, id, false);
                m.ShowFace(true);
                m.HideUntilFlight();
                myCards[k] = m;
            }
            for (int s = 0; s < 4; s++)
            {
                if (s == me || !info.Plays(s)) continue;
                int n = info.handCounts[s];
                for (int k = 0; k < n; k++)
                {
                    var om = MakeCard(-1, deckSpawn);
                    om.HideUntilFlight();
                    oppHands[s].Add(om);
                }
            }

            for (int round = 0; round < 4; round++)
            {
                for (int p = 0; p < players.Length; p++)
                {
                    int seat = players[(startIdx + p) % players.Length];
                    if (seat == me)
                    {
                        if (round < myCards.Length)
                        {
                            var pose = HandPose(me, round, hand.Length);
                            float scale = Mathf.Lerp(HandScale, 1.55f, topDownBlend);
                            queue.Add(new DealJob(myCards[round], pose.Item1, pose.Item2, scale, .095f, true, false, me, pose.Item1));
                        }
                    }
                    else if (round < oppHands[seat].Count)
                    {
                        var pose = HandPose(seat, round, oppHands[seat].Count);
                        queue.Add(new DealJob(oppHands[seat][round], pose.Item1, pose.Item2, 1f, .09f, false, false, seat, pose.Item1));
                    }
                }
            }

            isShuffling = true;
            isDealing = true;
            SetStack(deckStack, 0, DeckPose(dealer));
            activeRoutine = host.StartCoroutine(ShuffleAndDealRoutine(dealer, queue));
        }

        // El içi akış: kart atışı, toplama/pişti süpürmesi ve ara 4'er kart dağıtımı.
        void RefreshOngoing(bool isRoundDeal, bool wasPisti, bool animate)
        {
            var prevHandSet = new HashSet<int>(hand ?? System.Array.Empty<int>());
            hand = info.hand ?? new int[0];
            var pile = info.pile ?? new int[0];

            // Önce rakip ellerinden eksilen kartların tam konumlarını kaydet (rakip attığında o noktadan çıksın).
            for (int s = 0; s < 4; s++)
            {
                removedOppPose[s] = null;
                if (s == me) continue;
                int targetCount = info.Plays(s) ? info.handCounts[s] : 0;
                var list = oppHands[s];
                while (list.Count > targetCount)
                {
                    var m = list[list.Count - 1];
                    list.RemoveAt(list.Count - 1);
                    if (m)
                    {
                        if (!removedOppPose[s].HasValue)
                            removedOppPose[s] = (m.transform.localPosition, m.transform.localRotation);
                        Object.Destroy(m.gameObject);
                    }
                }
            }

            var keep = new HashSet<int>();
            var newHandCards = new List<(int slot, CardMotion m)>();
            int prevDeckBeforeRound = isRoundDeal ? info.deck + 4 * (info.players?.Length ?? 2) : info.deck;

            for (int k = 0; k < hand.Length; k++)
            {
                int id = hand[k];
                keep.Add(id);
                bool isNew = !faces.ContainsKey(id);
                if (isNew)
                {
                    var spawn = isRoundDeal ? DeckTopFaceDown(prevDeckBeforeRound) : DeckTopFaceDown();
                    var m = faces[id] = MakeCard(id, spawn);
                    SetHit(m, id, false);
                    m.ShowFace(true);
                    if (isRoundDeal && animate)
                    {
                        m.HideUntilFlight();
                        newHandCards.Add((k, m));
                    }
                    else
                    {
                        var pose = HandPose(me, k, hand.Length);
                        m.FlyTo(pose.Item1, pose.Item2, Mathf.Lerp(HandScale, 1.55f, topDownBlend), .30f, .085f);
                    }
                }
                else
                {
                    SetHit(faces[id], id, false);
                    faces[id].ShowFace(true);
                }
            }

            // Ortadaki yığın kartları (oynanan yeni kart yayla ve hafif dönüşle çuhaya iner).
            int down = 0;
            for (int i = 0; i < pile.Length; i++)
            {
                int id = pile[i];
                if (id < 0) { down++; continue; }
                keep.Add(id);
                bool isNew = !faces.TryGetValue(id, out var m);
                bool justPlayedFromMyHand = !isNew && prevHandSet.Contains(id);
                if (isNew)
                {
                    (Vector3, Quaternion) from;
                    if (playedBy.TryGetValue(id, out int s) && s != me)
                        from = removedOppPose[s] ?? HandCenter(s);
                    else
                        from = DeckTop();
                    m = faces[id] = MakeCard(id, from);
                }
                SetHit(m, id, false);
                m.ShowFace(true);
                var pPose = PilePose(i, id);
                if (isNew || justPlayedFromMyHand)
                {
                    float arc = new Card(id).IsJack ? .145f : .115f;
                    float dur = new Card(id).IsJack ? .25f : .28f;
                    m.FlyTo(pPose.Item1, pPose.Item2, PileScale, dur, arc, Random.Range(-18f, 18f));
                }
                else
                {
                    m.Set(pPose, PileScale);
                }
            }

            // Toplama (capture) veya Pişti süpürme animasyonu.
            int taker = info.lastCapturer >= 0 ? info.lastCapturer : me;
            var retiredIds = faces.Keys.Where(id => !keep.Contains(id)).ToList();
            bool captured = pile.Length == 0 && (retiredIds.Count > 0 || pileBacks.Count > 0);
            float capturePause = wasPisti ? .56f : .36f;

            if (captured && lastPlayedCard >= 0 && !faces.ContainsKey(lastPlayedCard) && lastPlayedSeat >= 0)
            {
                // Rakibin (veya elimizden yeni çıkan) toplama kartını önce belirgin yayla ortaya vur, sonra yığınla birlikte kazananın destesine süpür.
                var spawn = lastPlayedSeat == me ? HandCenter(me) : (removedOppPose[lastPlayedSeat] ?? HandCenter(lastPlayedSeat));
                var capCard = MakeCard(lastPlayedCard, spawn);
                capCard.ShowFace(true);
                var centerPose = PilePose(retiredIds.Count + pileBacks.Count, lastPlayedCard);
                float throwDur = wasPisti ? .22f : .25f;
                float throwArc = wasPisti ? .165f : .135f;
                capCard.FlyTo(centerPose.Item1, centerPose.Item2, PileScale, throwDur, throwArc, Random.Range(-14f, 14f),
                    wasPisti ? () => onShake?.Invoke(.62f) : null);
                capCard.CaptureTo(TakenTop(taker), throwDur + capturePause, .36f);
                lastPlayedCard = -1;
            }

            int capIdx = 0;
            foreach (int id in retiredIds)
            {
                if (captured)
                {
                    bool isCapturingCard = id == lastPlayedCard;
                    if (isCapturingCard)
                    {
                        var centerPose = PilePose(retiredIds.Count + pileBacks.Count, id);
                        float throwDur = wasPisti ? .22f : .25f;
                        float throwArc = wasPisti ? .165f : .135f;
                        faces[id].FlyTo(centerPose.Item1, centerPose.Item2, PileScale, throwDur, throwArc, Random.Range(-14f, 14f),
                            wasPisti ? () => onShake?.Invoke(.62f) : null);
                        lastPlayedCard = -1;
                    }
                    faces[id].CaptureTo(TakenTop(taker), .24f + capturePause + capIdx * .022f, .36f);
                    capIdx++;
                }
                else
                {
                    faces[id].Retire(TakenTop(taker));
                }
                faces.Remove(id);
                playedBy.Remove(id);
            }

            // Kapalı yer kartlarını eşitle (toplanmışsa kazananın yığınına süpür).
            while (pileBacks.Count > down)
            {
                var m = pileBacks[pileBacks.Count - 1];
                pileBacks.RemoveAt(pileBacks.Count - 1);
                if (captured) m.CaptureTo(TakenTop(taker), .24f + capturePause + (capIdx++) * .022f, .36f);
                else m.Retire(TakenTop(taker));
            }
            while (pileBacks.Count < down)
            {
                var bp = PileBackPose(pileBacks.Count);
                var m = MakeCard(-1, bp);
                m.Set(bp, PileScale);
                pileBacks.Add(m);
            }

            if (captured)
            {
                // Süpürme sesini kartlar gerçekten toplanmaya başladığı anda çal ve alınan yığın yüksekliğini kartlar varınca büyüt.
                float sweepStart = .24f + capturePause;
                RunDelayed(sweepStart, () => PlaySweep(wasPisti));
                var snapshotCaptured = info.captured.ToArray();
                RunDelayed(sweepStart + .32f, () =>
                {
                    for (int s = 0; s < 4; s++)
                    {
                        visualCaptured[s] = snapshotCaptured[s];
                        SetStack(takenStacks[s], visualCaptured[s], TakenPose(s));
                    }
                });
            }
            else
            {
                for (int s = 0; s < 4; s++)
                {
                    visualCaptured[s] = info.captured[s];
                    SetStack(takenStacks[s], visualCaptured[s], TakenPose(s));
                }
            }

            // Rakip elleri büyütme: ara dağıtım varsa sırayla (round-robin) uçur; yoksa yerleştir.
            if (isRoundDeal && animate)
            {
                var newOppBySeat = new Dictionary<int, List<CardMotion>>();
                for (int s = 0; s < 4; s++)
                {
                    if (s == me || !info.Plays(s)) continue;
                    int n = info.handCounts[s];
                    var added = new List<CardMotion>();
                    while (oppHands[s].Count < n)
                    {
                        var om = MakeCard(-1, DeckTop(prevDeckBeforeRound));
                        om.HideUntilFlight();
                        oppHands[s].Add(om);
                        added.Add(om);
                    }
                    newOppBySeat[s] = added;
                }

                var queue = new List<DealJob>(16);
                var players = info.players ?? new[] { 0, 2 };
                int dealer = info.dealer;
                int startIdx = (System.Array.IndexOf(players, dealer) + 1) % players.Length;

                for (int round = 0; round < 4; round++)
                {
                    for (int p = 0; p < players.Length; p++)
                    {
                        int seat = players[(startIdx + p) % players.Length];
                        if (seat == me)
                        {
                            if (round < newHandCards.Count)
                            {
                                var (slot, m) = newHandCards[round];
                                var pose = HandPose(me, slot, hand.Length);
                                float scale = Mathf.Lerp(HandScale, 1.55f, topDownBlend);
                                queue.Add(new DealJob(m, pose.Item1, pose.Item2, scale, .095f, true, false, me, pose.Item1));
                            }
                        }
                        else if (newOppBySeat.TryGetValue(seat, out var list) && round < list.Count)
                        {
                            int slot = oppHands[seat].Count - list.Count + round;
                            var pose = HandPose(seat, slot, oppHands[seat].Count);
                            queue.Add(new DealJob(list[round], pose.Item1, pose.Item2, 1f, .09f, false, false, seat, pose.Item1));
                        }
                    }
                }

                float waitBeforeDeal = captured ? (wasPisti ? .95f : .76f) : .34f;
                StopActiveRoutine();
                isDealing = true;
                visualDeckCount = prevDeckBeforeRound;
                SetStack(deckStack, visualDeckCount, DeckPose(dealer));
                activeRoutine = host.StartCoroutine(RoundDealRoutine(dealer, waitBeforeDeal, queue));
            }
            else
            {
                for (int s = 0; s < 4; s++)
                {
                    if (s == me || !info.Plays(s)) continue;
                    int n = info.handCounts[s];
                    while (oppHands[s].Count < n) oppHands[s].Add(MakeCard(-1, DeckTop()));
                    for (int k = 0; k < oppHands[s].Count; k++)
                        oppHands[s][k].Set(HandPose(s, k, n), 1f);
                }
                if (!isDealing)
                {
                    visualDeckCount = info.deck;
                    SetStack(deckStack, info.deck, DeckPose());
                }
            }
        }

        readonly struct DealJob
        {
            public readonly CardMotion Card;
            public readonly Vector3 Pos, ReachRoom;
            public readonly Quaternion Rot;
            public readonly float Scale, Arc;
            public readonly bool IsMyHand, FlipOpen;
            public readonly int TargetSeat;
            public DealJob(CardMotion card, Vector3 pos, Quaternion rot, float scale, float arc, bool isMyHand, bool flipOpen, int targetSeat, Vector3 reachRoom)
            {
                Card = card; Pos = pos; Rot = rot; Scale = scale; Arc = arc;
                IsMyHand = isMyHand; FlipOpen = flipOpen; TargetSeat = targetSeat; ReachRoom = reachRoom;
            }
        }

        static float Ease(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        // El başı gösterisi: 24 kartlık 3B deste dağıtıcının önünde ikiye ayrılır, 2 kez riffle + köprü (bridge)
        // yaparak karıştırılır (Shuffle.wav), desteye kayar ve hemen ardından ilk dağıtım (Deal.wav) başlar.
        IEnumerator ShuffleAndDealRoutine(int dealer, List<DealJob> dealQueue)
        {
            const int cardCount = 24;
            const int half = cardCount / 2;
            var seatRot = seats[dealer].localRotation;
            Vector3 centerLocal = new(0f, Felt + .022f, -.54f);
            Vector3 ToRoom(Vector3 local) => seatRot * local;
            Quaternion CardRot(float pitch, float yaw, float roll) => seatRot * Quaternion.Euler(pitch, yaw, roll);

            CleanupShuffleVisuals();
            for (int i = 0; i < cardCount; i++) shuffleCards.Add(MakeShufflePropCard());
            var deckPose = DeckPose(dealer);
            var startLocal = Quaternion.Inverse(seatRot) * deckPose.pos;

            void PlaceSplit(float splitU, float lift)
            {
                float dx = Mathf.Lerp(0f, .105f, splitU);
                float tilt = Mathf.Lerp(0f, 13f, splitU);
                for (int i = 0; i < cardCount; i++)
                {
                    bool right = i >= half;
                    int idx = right ? i - half : i;
                    float y = Felt + .018f + lift + idx * T * 1.45f;
                    var loc = Vector3.Lerp(startLocal, centerLocal, Mathf.Clamp01(splitU * 1.4f));
                    loc.x += (right ? dx : -dx);
                    loc.y = y;
                    shuffleCards[i].localPosition = ToRoom(loc);
                    shuffleCards[i].localRotation = CardRot(0f, right ? -8f * splitU : 8f * splitU, right ? tilt : -tilt);
                }
                SetDealerBothHands(dealer,
                    new Vector3(-.12f - dx, .88f + lift, -.56f),
                    new Vector3(.12f + dx, .88f + lift, -.56f));
            }

            // 1) Deste ortaya gelir ve iki yarıya ayrılır (0.00 - 0.28s).
            for (float t = 0f; t < .28f; t += Time.deltaTime)
            {
                if (!root) yield break;
                float u = Ease(t / .28f);
                PlaceSplit(u, .022f * Mathf.Sin(u * Mathf.PI * .5f));
                yield return null;
            }

            // 2) İki turlu Riffle + Köprü (Bridge) karıştırma; her turda kırpılmış Shuffle.wav anında çalar.
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1)
                {
                    // İkinci karıştırma öncesi hızlı ayırma.
                    for (float t = 0f; t < .16f; t += Time.deltaTime)
                    {
                        if (!root) yield break;
                        float u = Ease(t / .16f);
                        for (int i = 0; i < cardCount; i++)
                        {
                            bool right = (i % 2) == 1;
                            int idx = i / 2;
                            float dx = .105f * u;
                            var loc = new Vector3(right ? dx : -dx, Felt + .026f + idx * T * 1.45f, centerLocal.z);
                            shuffleCards[i].localPosition = ToRoom(loc);
                            shuffleCards[i].localRotation = CardRot(0f, right ? -7f * u : 7f * u, right ? 12f * u : -12f * u);
                        }
                        SetDealerBothHands(dealer, new Vector3(-.16f - .06f * u, .89f, -.56f), new Vector3(.16f + .06f * u, .89f, -.56f));
                        yield return null;
                    }
                }

                // Riffle sesi tam yaprakların iç içe girdiği anda başlar!
                PlayShuffleClip(pass == 0 ? .98f : 1.04f, .92f);

                // 2a) Yaprakların alttan üste sırayla birbirine geçmesi (0.42s).
                const float riffleDur = .42f;
                for (float t = 0f; t < riffleDur; t += Time.deltaTime)
                {
                    if (!root) yield break;
                    float globalU = t / riffleDur;
                    for (int i = 0; i < cardCount; i++)
                    {
                        bool right = pass == 0 ? i >= half : (i % 2) == 1;
                        int idx = pass == 0 ? (right ? i - half : i) : i / 2;
                        int order = idx * 2 + (right ? 1 : 0);
                        float cardStart = (order / (float)cardCount) * .72f;
                        float cu = Ease((globalU - cardStart) / .28f);

                        float startX = right ? .105f : -.105f;
                        float endX = right ? .018f : -.018f;
                        float startY = Felt + .032f + idx * T * 1.45f;
                        float endY = Felt + .018f + order * T * 1.15f;
                        float arc = Mathf.Sin(cu * Mathf.PI) * .038f;
                        float x = Mathf.Lerp(startX, endX, cu);
                        float y = Mathf.Lerp(startY, endY, cu) + arc;
                        float z = centerLocal.z + (right ? .004f : -.004f) * (1f - cu);
                        float roll = Mathf.Lerp(right ? 13f : -13f, right ? 2f : -2f, cu) + Mathf.Sin(cu * Mathf.PI) * (right ? -16f : 16f);
                        shuffleCards[i].localPosition = ToRoom(new Vector3(x, y, z));
                        shuffleCards[i].localRotation = CardRot(0f, Mathf.Lerp(right ? -8f : 8f, 0f, cu), roll);
                    }
                    float pinch = Ease(globalU);
                    SetDealerBothHands(dealer,
                        new Vector3(Mathf.Lerp(-.22f, -.13f, pinch), .89f + .02f * Mathf.Sin(globalU * Mathf.PI), -.56f),
                        new Vector3(Mathf.Lerp(.22f, .13f, pinch), .89f + .02f * Mathf.Sin(globalU * Mathf.PI), -.56f));
                    yield return null;
                }

                // 2b) Köprü (bridge) kavisi ve desteyi toparlama vuruşu (0.24s).
                const float bridgeDur = .24f;
                for (float t = 0f; t < bridgeDur; t += Time.deltaTime)
                {
                    if (!root) yield break;
                    float u = Ease(t / bridgeDur);
                    float arch = Mathf.Sin(u * Mathf.PI) * .042f;
                    for (int i = 0; i < cardCount; i++)
                    {
                        bool right = pass == 0 ? i >= half : (i % 2) == 1;
                        int idx = pass == 0 ? (right ? i - half : i) : i / 2;
                        int order = idx * 2 + (right ? 1 : 0);
                        float x = Mathf.Lerp(right ? .018f : -.018f, 0f, u);
                        float y = Felt + .004f + order * T * 1.15f + arch * (order / (float)cardCount);
                        shuffleCards[i].localPosition = ToRoom(new Vector3(x, y, centerLocal.z));
                        shuffleCards[i].localRotation = CardRot(0f, 0f, Mathf.Sin(u * Mathf.PI) * (right ? -8f : 8f));
                    }
                    SetDealerBothHands(dealer,
                        new Vector3(-.12f, .86f + arch * .6f, -.55f),
                        new Vector3(.12f, .86f + arch * .6f, -.55f));
                    yield return null;
                }
            }

            // 3) Deste dağıtıcının yanındaki yerine kayar ve gerçek 52'lik deste görünür olur (0.22s).
            const float slideDur = .22f;
            for (float t = 0f; t < slideDur; t += Time.deltaTime)
            {
                if (!root) yield break;
                float u = Ease(t / slideDur);
                for (int i = 0; i < cardCount; i++)
                {
                    var from = ToRoom(new Vector3(0f, Felt + i * T * 1.15f, centerLocal.z));
                    var to = deckPose.pos + Vector3.up * (i * T * 1.15f);
                    shuffleCards[i].localPosition = Vector3.Lerp(from, to, u) + Vector3.up * (.018f * Mathf.Sin(u * Mathf.PI));
                    shuffleCards[i].localRotation = Quaternion.Slerp(seatRot, deckPose.rot, u);
                }
                SetDealerBothHands(dealer,
                    Vector3.Lerp(new Vector3(-.12f, .86f, -.55f), new Vector3(-.46f, .86f, -.54f), u),
                    Vector3.Lerp(new Vector3(.12f, .86f, -.55f), new Vector3(-.30f, .86f, -.56f), u));
                yield return null;
            }

            CleanupShuffleVisuals();
            isShuffling = false;
            visualDeckCount = 52;
            SetStack(deckStack, visualDeckCount, deckPose);
            yield return new WaitForSeconds(.08f);

            // 4) İlk dağıtım (4 yer + herkese 4'er kart, Deal.wav ile tam eşzamanlı).
            yield return RunDealSequence(dealer, dealQueue, initialDeal: true);
            activeRoutine = null;
        }

        // Her el ortasında 4'er kart dağıtımı (Deal.wav animasyon süresine tam oturur, uzayıp kalmaz).
        IEnumerator RoundDealRoutine(int dealer, float initialWait, List<DealJob> dealQueue)
        {
            if (initialWait > 0f) yield return new WaitForSeconds(initialWait);
            if (!root) yield break;
            yield return RunDealSequence(dealer, dealQueue, initialDeal: false);
            activeRoutine = null;
        }

        IEnumerator RunDealSequence(int dealer, List<DealJob> queue, bool initialDeal)
        {
            if (queue == null || queue.Count == 0)
            {
                isDealing = false;
                SetStack(deckStack, info?.deck ?? 0, DeckPose(dealer));
                yield break;
            }

            ComputeDealTiming(queue.Count, initialDeal, out float step, out float flight, out float dealPitch, out float _);
            PlayDealClip(dealPitch, .94f);

            var deckPose = DeckPose(dealer);
            for (int i = 0; i < queue.Count; i++)
            {
                if (!root) yield break;
                var job = queue[i];
                if (job.Card)
                {
                    // Kart destenin tepesinden fırlar ve deste 1 kart azalır.
                    var topPose = (job.IsMyHand || job.FlipOpen) ? DeckTopFaceDown(visualDeckCount) : DeckTop(visualDeckCount);
                    job.Card.RevealAt(topPose.Item1, topPose.Item2, DeckScale);
                    visualDeckCount = Mathf.Max(info?.deck ?? 0, visualDeckCount - 1);
                    SetStack(deckStack, visualDeckCount, deckPose);

                    // Kendi elimizin hedef pozu kuş bakışına geçilmişse anlık güncellensin.
                    var targetPos = job.Pos;
                    var targetRot = job.Rot;
                    float targetScale = job.Scale;
                    if (job.IsMyHand)
                    {
                        int slot = FindHandSlot(job.Card);
                        if (slot >= 0)
                        {
                            var livePose = HandPose(me, slot, hand.Length);
                            targetPos = livePose.Item1;
                            targetRot = livePose.Item2;
                            targetScale = Mathf.Lerp(HandScale, 1.55f, topDownBlend);
                        }
                    }
                    float spin = job.FlipOpen ? 0f : Random.Range(-10f, 10f);
                    job.Card.FlyTo(targetPos, targetRot, targetScale, flight, job.Arc, spin);
                }

                // Dağıtıcının eli her kartta hedef oyuncuya / ortaya doğru uzanır.
                var reachMid = Vector3.Lerp(deckPose.pos, job.ReachRoom, .48f);
                PulseDealerHand(dealer, reachMid, Mathf.Max(.20f, step * 1.45f));

                if (i < queue.Count - 1) yield return new WaitForSeconds(step);
            }

            // Son kartın yerine inişini bekle, sonra Deal.wav'ı temizce bitir (arkada uzamasın).
            yield return new WaitForSeconds(flight);
            StopDealAudio();
            isDealing = false;
            visualDeckCount = info?.deck ?? 0;
            SetStack(deckStack, visualDeckCount, deckPose);
        }

        int FindHandSlot(CardMotion m)
        {
            for (int k = 0; k < hand.Length; k++)
                if (faces.TryGetValue(hand[k], out var card) && card == m) return k;
            return -1;
        }

        void ClearAllCards()
        {
            foreach (var m in faces.Values) if (m) Object.Destroy(m.gameObject);
            faces.Clear();
            playedBy.Clear();
            for (int s = 0; s < 4; s++)
            {
                foreach (var m in oppHands[s]) if (m) Object.Destroy(m.gameObject);
                oppHands[s].Clear();
            }
            foreach (var m in pileBacks) if (m) Object.Destroy(m.gameObject);
            pileBacks.Clear();
            lastPlayedCard = -1;
            lastPlayedSeat = -1;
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
            float baseScale = Mathf.Lerp(HandScale, 1.55f, topDownBlend);
            for (int k = 0; k < hand.Length; k++)
            {
                int id = hand[k];
                if (!faces.TryGetValue(id, out var m) || m.IsInFlight || m.IsDelayed || m.IsHidden) continue;
                float s = (!IsDealing && id == hovered) ? baseScale * 1.07f : baseScale;
                m.Set(HandPose(me, k, hand.Length), s);
            }
            SyncHandHitSlots();
        }

        public void BurstPisti(bool jack)
        {
            if (!root) return;
            var fx = Root(root, "PistiKutlamaFX", new Vector3(0, Felt + .02f, 0));
            fx.gameObject.AddComponent<PistiBurstFX>().Init(jack);
        }

        public void Dispose()
        {
            StopActiveRoutine();
            if (host)
            {
                for (int i = 0; i < extraRoutines.Count; i++)
                    if (extraRoutines[i] != null) host.StopCoroutine(extraRoutines[i]);
            }
            extraRoutines.Clear();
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
            glow = gameObject.AddLight();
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

    // Her kart kendi hedefine kayar; uçuş yayı, gecikmeli başlatma ve toplama süpürmesi desteklenir.
    internal sealed class CardMotion : MonoBehaviour
    {
        Vector3 pos, startPos, pendingPos;
        Quaternion rot, startRot, pendingRot;
        float startScale = 1f, scale = 1f, pendingScale = 1f;
        float dieAt = -1, startAt = -1, flightStart = -1, flightDuration = .32f, arcHeight, spinYaw;
        float pendingFlightDur = .34f, pendingArc;
        bool hasPending, hideFaceOnPending, inFlight, hidden;
        System.Action onStartAction, onLandAction;

        public bool IsDelayed => hasPending && Time.time < startAt;
        public bool IsInFlight => inFlight;
        public bool IsHidden => hidden;

        public void Set((Vector3 pos, Quaternion rot) pose, float size = 1f) => Set(pose.pos, pose.rot, size);
        public void Set(Vector3 p, Quaternion r, float size = 1f)
        {
            pos = p;
            rot = r;
            scale = size;
        }

        public void Snap(Vector3 p, Quaternion r, float size = 1f)
        {
            inFlight = false;
            hasPending = false;
            hidden = false;
            SetRenderersVisible(true);
            pos = startPos = p;
            rot = startRot = r;
            scale = startScale = size;
            transform.localPosition = p;
            transform.localRotation = r;
            transform.localScale = Vector3.one * size;
        }

        public void HideUntilFlight()
        {
            hidden = true;
            inFlight = false;
            SetRenderersVisible(false);
        }

        public void RevealAt(Vector3 p, Quaternion r, float size = 1f)
        {
            hidden = false;
            SetRenderersVisible(true);
            transform.localPosition = pos = startPos = p;
            transform.localRotation = rot = startRot = r;
            transform.localScale = Vector3.one * size;
            scale = startScale = size;
        }

        void SetRenderersVisible(bool on)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (on && !faceShown && r.GetComponent<TextMesh>() != null)
                {
                    r.enabled = false;
                    continue;
                }
                r.enabled = on;
            }
        }

        // Kartı mevcut konumundan hedefe yay çizerek ve yumuşak dönüşle uçurur.
        public void FlyTo(Vector3 p, Quaternion r, float size, float duration = .30f, float arc = .10f, float spin = 0f, System.Action onLand = null)
        {
            hidden = false;
            SetRenderersVisible(true);
            startPos = transform.localPosition;
            startRot = transform.localRotation;
            startScale = transform.localScale.x > .001f ? transform.localScale.x : scale;
            pos = p;
            rot = r;
            scale = size;
            flightStart = Time.time;
            flightDuration = Mathf.Max(.08f, duration);
            arcHeight = arc;
            spinYaw = spin;
            onLandAction = onLand;
            inFlight = true;
        }

        public void MoveDelayed(Vector3 p, Quaternion r, float size, float delay, float arc = .06f, System.Action onStart = null)
        {
            pendingPos = p;
            pendingRot = r;
            pendingScale = size;
            pendingFlightDur = .34f;
            pendingArc = arc;
            startAt = Time.time + Mathf.Max(0f, delay);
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
                text.GetComponent<MeshRenderer>().enabled = on && !hidden;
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
            FlyTo(to.pos, to.rot, 1f, .36f, .07f);
            dieAt = Time.time + .48f;
            StripHit();
        }

        // Toplama animasyonu: kart önce kısa süre masada görünür kalır, sonra alan oyuncunun yığınına kavisle süpürülür.
        public void CaptureTo((Vector3 pos, Quaternion rot) to, float delay, float duration = .36f)
        {
            pendingPos = to.pos;
            pendingRot = to.rot;
            pendingScale = 1f;
            pendingFlightDur = duration;
            pendingArc = .10f;
            startAt = Time.time + Mathf.Max(0f, delay);
            hasPending = true;
            hideFaceOnPending = true;
            onStartAction = null;
            dieAt = startAt + duration + .14f;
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
                if (hideFaceOnPending) ShowFace(false);
                var cb = onStartAction;
                onStartAction = null;
                cb?.Invoke();
                FlyTo(pendingPos, pendingRot, pendingScale, pendingFlightDur, pendingArc);
            }

            if (hidden)
            {
                if (dieAt > 0 && Time.time >= dieAt) Destroy(gameObject);
                return;
            }

            if (inFlight)
            {
                float u = Mathf.Clamp01((Time.time - flightStart) / flightDuration);
                float ease = u * u * (3f - 2f * u);
                var p = Vector3.Lerp(startPos, pos, ease);
                p.y += Mathf.Sin(u * Mathf.PI) * arcHeight;
                var r = Quaternion.Slerp(startRot, rot, ease);
                if (Mathf.Abs(spinYaw) > .01f)
                    r *= Quaternion.Euler(0f, spinYaw * Mathf.Sin(u * Mathf.PI), 0f);
                float s = Mathf.Lerp(startScale, scale, ease);
                transform.localPosition = p;
                transform.localRotation = r;
                transform.localScale = Vector3.one * s;
                if (u >= 1f)
                {
                    inFlight = false;
                    var landed = onLandAction;
                    onLandAction = null;
                    landed?.Invoke();
                }
            }
            else
            {
                float k = 1f - Mathf.Exp(-14f * Time.deltaTime);
                transform.localPosition = Vector3.Lerp(transform.localPosition, pos, k);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, rot, k);
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * scale, k);
            }

            if (dieAt > 0 && Time.time >= dieAt) Destroy(gameObject);
        }
    }
}
