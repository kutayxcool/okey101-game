using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Game.Audio;
using UnityEngine;
using static Okey.Game.Shapes;
using Object = UnityEngine.Object;

namespace Okey.Game
{
    public sealed partial class Board
    {
        readonly Bootstrap app;
        readonly Transform room;
        readonly Transform[] seats = new Transform[RoomRules.MaxSeats], racks = new Transform[RoomRules.MaxSeats], tiles = new Transform[RoomRules.MaxSeats], grips = new Transform[RoomRules.MaxSeats];
        readonly List<Transform>[] discardHolders = { new(), new(), new(), new(), new(), new() };
        readonly List<Transform>[] seatTilesPool = { new(32), new(32), new(32), new(32), new(0), new(0) };
        readonly List<Transform> centerTilesPool = new(64);
        readonly float[] fanBlend = new float[RoomRules.MaxSeats];
        readonly PlayerFigure[] people = new PlayerFigure[RoomRules.MaxSeats];
        readonly CemalDayiNpc cemalDayi;
        readonly AudioVoiceLimiter sfxLimiter = new(0.055f, 0.35f, 4);
        readonly bool[] picking = new bool[RoomRules.MaxSeats];
        Coroutine dealRoutine;
        float lastDealStartedAt = -10f;
        readonly Camera camera;
        readonly AudioSource sound;
        readonly TileAudio tileAudio;
        readonly Ambience ambience;
        internal readonly Radio Radio;
        readonly Renderer[] centerLampMeshes;
        readonly int me;
        readonly float fov;
        readonly LineRenderer hover;
        readonly Transform[] slots = new Transform[30];
        internal readonly struct MeldFrame
        {
            public readonly int MeldIndex;
            public readonly Vector3 Center, Right, Forward;
            public readonly float HalfW, HalfH;

            public MeldFrame(int meldIndex, Vector3 center, Vector3 right, Vector3 forward, int count, float tileW)
            {
                MeldIndex = meldIndex;
                Center = new Vector3(center.x, 0, center.z);
                Right = new Vector3(right.x, 0, right.z).normalized;
                Forward = new Vector3(forward.x, 0, forward.z).normalized;
                HalfW = Mathf.Max(1, count) * tileW * .5f;
                HalfH = tileW * .95f * 1.34f * .5f;
            }
        }

        Transform center, previewRoot;
        int previewCount;
        bool previewSnapped;
        MeshRenderer[] previewRenderers = Array.Empty<MeshRenderer>();
        Vector3[] meldTargets = Array.Empty<Vector3>();
        readonly List<MeldFrame> meldFrames = new();
        Snapshot old;
        int hoveredPile = -1;
        float topDownBlend;
        Vector2 lastLook = new(0, -32);
        static Material rackWood, rackFelt, rackCap;
        static Mesh rackWedge;

        static readonly Vector3 Pile = new(.88f, .775f, -.88f);
        internal static readonly Vector3 Eye = new(0, 1.62f, -1.70f);
        // Birinci şahıs kamerayı gözden biraz yukarı ve geriye al: ıstaka ve masa daha rahat görünür.
        internal static readonly Vector3 CameraLift = new(0, .12f, -.04f);
        static readonly Vector3 RackSeatedPos = new(0, .787f, -1.055f);
        static readonly Quaternion RackSeatedRot = Quaternion.Euler(19f, 0, 0);
        static readonly Vector3 RackTopDownPos = new(0, .92f, -1.06f);
        static readonly Quaternion RackTopDownRot = Quaternion.Euler(68f, 0, 0);

        // Test görüntüsü (-okeyShots) için oda koordinatlarında sabit kamera.
        public (Vector3 pos, Quaternion rot)? ShotPose;
        public bool TopDown { get; set; }
        public bool Zooming { get; set; }
        // Pişti masasında ıstaka ve taş yerine kartlar (CardTable), Damada ahşap tahta (DamaTable) kullanılır.
        internal CardTable Cards { get; private set; }
        internal DamaTable Dama { get; private set; }
        readonly bool cardMode, casinoMode, parlorMode, damaMode;
        internal ParlorTable Parlor { get; private set; }
        // Dart ve bilardo: masa ve sandalye yerine bilardo salonu.
        internal SportTable Sport { get; private set; }
        readonly bool sportMode;
        readonly int seatCount;
        // Kumar masası (Yirmibir, Poker, Rulet): 4-6 koltuklu yuvarlak masa.
        internal CasinoTable Casino { get; private set; }
        public Transform MySeat => seats[me];
        public Transform RoomRoot => room;

        public Board(Bootstrap app, Camera camera, Snapshot v)
        {
            this.app = app;
            this.camera = camera;
            // Taş ve kart sesleri masa kurulurken yüklensin; ilk hamlede diskten okuyup takılmasın.
            SoundBank.Has("Sounds/Tiles", "tas_");
            SoundBank.Has("Sounds/Tiles", "karistirma_");
            me = v.me;
            cardMode = v.IsPisti && v.pisti != null;
            casinoMode = v.IsCasino && v.casino != null;
            parlorMode = v.IsParlor && v.parlor != null;
            sportMode = parlorMode && RoomRules.IsSportGame(v.game);
            damaMode = v.IsDama && v.dama != null;
            seatCount = Mathf.Min(v.chairs.Length, RoomRules.MaxSeats);
            // Tombala yuvarlak masada, bilek güreşi küçük masada oynanır; koltuklar masayla birlikte kurulur.
            bool ownTable = casinoMode || parlorMode && v.game is RoomRules.Tombala or RoomRules.BilekGuresi;
            var yaws = casinoMode || parlorMode && v.game == RoomRules.Tombala ? TableLayout.Yaws(v.game) : parlorMode && seatCount == 2 ? new float[] { 0, -180 } : null;
            var shifts = casinoMode ? TableLayout.Shifts(v.game) : parlorMode && v.game == RoomRules.BilekGuresi ? new[] { new Vector3(0, 0, ParlorTable.ArmShift), new Vector3(0, 0, -ParlorTable.ArmShift) } : null;
            CemalDayiNpc.SeatYaws = yaws;
            CemalDayiNpc.SeatShifts = shifts;
            room = Root(null, "Masa");
            Room.Build(room, v.map, v.tableSpot, ownTable ? yaws : null, shifts, ownTable ? TableLayout.Shape(v.game) : 0, v.game, v.poolVariant);
            var centerLamp = room.Find("Sarkıt");
            centerLampMeshes = centerLamp ? centerLamp.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>();
            Radio = new Radio(room, app);
            if (ownTable && yaws != null) PlaceRadio(yaws, shifts, v.game == RoomRules.BilekGuresi ? .8f : 1.5f);
            if (sportMode) Radio.Place(new Vector3(0, -8, 0), Quaternion.identity); // salonda müzik dolabı var; radyo tuşları çalışır
            hover = Root(room, "Hedef").gameObject.AddComponent<LineRenderer>();
            hover.enabled = false;
            hover.useWorldSpace = false;
            hover.loop = true;
            hover.positionCount = 4;
            hover.numCornerVertices = 4;
            hover.sharedMaterial = Paint(0xffd36b, true);
            hover.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            EnsureRackAssets();

            for (int i = 0; i < seatCount; i++)
            {
                var seat = seats[i] = Root(room, v.chairs[i].name ?? "Boş Koltuk");
                seat.localRotation = Quaternion.Euler(0, yaws != null ? yaws[i] : -90 * i, 0);
                if (shifts != null) seat.localPosition = shifts[i];
                people[i] = new PlayerFigure(seat, v.chairs[i].avatar, i == me, v.chairs[i].look);
                var rack = racks[i] = Root(seat, "Istaka", new(0, .787f, -1.055f));
                rack.localRotation = Quaternion.Euler(19, 0, 0);
                if (cardMode)
                {
                    // 2 kişilik piştide yan koltuklar boş kalır.
                    if (!v.pisti.Plays(i)) people[i].RootObject.gameObject.SetActive(false);
                }
                else if (damaMode)
                {
                    // Türk Damasında oyuncular karşılıklı 0 (Beyaz) ve 2 (Siyah) koltuklarına oturur.
                    if (!v.dama.Plays(i)) people[i].RootObject.gameObject.SetActive(false);
                }
                else if (casinoMode || parlorMode)
                {
                    if (v.chairs[i].name == null || sportMode) people[i].RootObject.gameObject.SetActive(false);
                }
                else
                {
                    BuildRack(rack);
                    Dress(rack, Cosmetics.Rack(v.chairs[i].look));
                    for (int j = 0; j < 30; j++)
                    {
                        var slot = Slot(j);
                        if (i == me) slots[j] = Target(rack, slot, new(.08f, .115f, .024f), Spot.Slot, j).transform;
                    }
                    Box(seat, Pile, new(.204f, .008f, .204f), i == me ? 0xffc55d : 0xcca364);
                    Box(seat, Pile + .006f * Vector3.up, new(.184f, .008f, .184f), 0x174438);
                    Target(seat, Pile, new(.24f, .04f, .24f), Spot.Pile, i, -1);
                }

                // Dedicated focused warm spotlight directly above our rack so tile numbers stay crisp in the dim room.
                if (i == me && !sportMode)
                {
                    var lightObj = Root(seat, "OyuncuIşığı", new(0, 2.38f, -1.46f));
                    lightObj.LookAt(seat.TransformPoint(new Vector3(0, .88f, -1.04f)));
                    var spot = lightObj.gameObject.AddLight();
                    spot.type = LightType.Spot;
                    spot.color = new Color(1f, .95f, .86f);
                    spot.intensity = 2.4f;
                    spot.range = 2.6f;
                    spot.spotAngle = 60f;
                    spot.innerSpotAngle = 36f;
                    spot.shadows = LightShadows.None;
                    spot.renderMode = LightRenderMode.ForcePixel;
                }
            }
            if (!casinoMode && !parlorMode && !damaMode) Target(room, new(0, .756f, 0), new(2.48f, .01f, 2.48f), Spot.Center);
            if (sportMode) Sport = new SportTable(app, room, seatCount, me, v);
            else if (parlorMode) Parlor = new ParlorTable(app, room, seats, seatCount, me, v);
            if (Parlor != null) Parlor.People = people;
            if (cardMode) Cards = new CardTable(room, seats, me, app, people, s => shake = Mathf.Max(shake, s));
            if (casinoMode) Casino = new CasinoTable(app, room, seats, seatCount, me, v);
            sound = room.gameObject.AddComponent<AudioSource>();
            tileAudio = new TileAudio(app);
            if (damaMode) Dama = new DamaTable(room, seats, me, tileAudio);
            ambience = new Ambience(room, v.map);
            // Çaycı Cemal Dayı Okey, Pişti ve Dama masalarında dolaşır (kariyerdeki kıraathanenin kendi Cemal'i vardır: TeaMan).
            if (!casinoMode && !parlorMode && !CareerMode.AtTable)
                cemalDayi = new CemalDayiNpc(room, (servedSeat, remarkIdx) =>
                {
                    if (app.Host && app.link)
                        app.link.Send(Intent.ServeTea, value: remarkIdx, seat: servedSeat);
                });
            if (!casinoMode && !parlorMode && !damaMode) StartDealAnimation();
            ApplyAudioSettings();
            fov = Mathf.Clamp(108 / camera.aspect, 67, 89);
            camera.fieldOfView = fov;
            SetCamera(new Vector2(0, -32));
            Debug.Log($"OKEY table ready seat={me} slots=120 eye={people[me].Eye + CameraLift}");
        }

        static void EnsureRackAssets()
        {
            if (!rackWood)
            {
                // Natural warm honey-beech woodgrain matching classic Turkish wooden Okey racks.
                var tex = new Texture2D(256, 128, TextureFormat.RGBA32, true)
                    { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
                var px = new Color32[256 * 128];
                for (int y = 0; y < 128; y++)
                for (int x = 0; x < 256; x++)
                {
                    float u = x / 256f, v = y / 128f;
                    float wave = Mathf.Sin((v * 34f + Mathf.Sin(u * 6.283f) * .45f + Mathf.Sin(u * 18.85f + v * 4f) * .18f));
                    float fine = Mathf.Sin(v * 110f + u * 6.283f * 2f) * .25f;
                    float knot = Mathf.Sin(u * 12.566f + v * 2.5f) * .12f;
                    float grain = Mathf.Clamp01(.5f + wave * .24f + fine * .11f + knot);
                    var c = Color.Lerp(new Color(.68f, .47f, .28f), new Color(.87f, .69f, .47f), grain);
                    px[y * 256 + x] = (Color32)c;
                }
                tex.SetPixels32(px);
                tex.Apply(true, true);
                rackWood = new Material(Bootstrap.Current.lit);
                rackWood.SetTexture("_BaseMap", tex);
                rackWood.SetColor("_BaseColor", Color.white);
                rackWood.SetFloat("_Smoothness", .34f);
            }
            if (!rackFelt)
            {
                rackFelt = new Material(Bootstrap.Current.lit);
                rackFelt.SetColor("_BaseColor", new Color(.14f, .13f, .13f));
                rackFelt.SetFloat("_Smoothness", .08f);
            }
            if (!rackCap)
            {
                rackCap = new Material(Bootstrap.Current.lit);
                rackCap.SetColor("_BaseColor", new Color(.95f, .93f, .88f));
                rackCap.SetFloat("_Smoothness", .52f);
            }
            if (!rackWedge)
            {
                // Triangular dark felt-covered prism backing behind the sloped wooden front.
                const float hw = .628f;
                Vector3 fBot = new(0, -.005f, .026f);
                Vector3 fTop = new(0, .239f, .026f);
                Vector3 bBot = new(0, -.032f, .105f);
                var v = new List<Vector3>();
                var t = new List<int>();
                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    int i = v.Count;
                    v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                    t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                }
                void Tri(Vector3 a, Vector3 b, Vector3 c)
                {
                    int i = v.Count;
                    v.Add(a); v.Add(b); v.Add(c);
                    t.AddRange(new[] { i, i + 1, i + 2 });
                }
                Vector3 L(Vector3 p) => new(-hw, p.y, p.z);
                Vector3 R(Vector3 p) => new(hw, p.y, p.z);
                // Back slope, bottom, front seal, and both triangular ends.
                Quad(L(fTop), R(fTop), R(bBot), L(bBot));
                Quad(L(bBot), R(bBot), R(fBot), L(fBot));
                Quad(R(fTop), L(fTop), L(fBot), R(fBot));
                Tri(L(fTop), L(bBot), L(fBot));
                Tri(R(fTop), R(fBot), R(bBot));
                rackWedge = new Mesh { name = "IstakaDestek", vertices = v.ToArray(), triangles = t.ToArray() };
                rackWedge.RecalculateNormals();
                rackWedge.UploadMeshData(true);
            }
        }

        // Classic Turkish wooden Okey rack matching reference photo:
        // warm beech wood front with 2 recessed tile ledges, dark triangular wedge back,
        // and iconic stepped white end-caps with tiny screws on both ends.
        static void BuildRack(Transform rack)
        {
            // Main sloped beech backplane behind both tile tiers.
            Block(rack, new(0, .118f, .016f), new(1.258f, .244f, .024f), rackWood, 0xc99a6b);

            // Bottom shelf + crisp front retaining lip.
            Block(rack, new(0, .002f, -.007f), new(1.262f, .014f, .058f), rackWood, 0xc99a6b);
            Block(rack, new(0, .011f, -.033f), new(1.262f, .014f, .008f), rackWood, 0xc99a6b);

            // Middle divider shelf + front retaining lip + subtle recessed shadow groove underneath.
            Block(rack, new(0, .116f, -.007f), new(1.262f, .014f, .058f), rackWood, 0xc99a6b);
            Block(rack, new(0, .125f, -.033f), new(1.262f, .014f, .008f), rackWood, 0xc99a6b);
            Box(rack, new(0, .107f, .003f), new(1.230f, .005f, .005f), 0x6a4326);

            // Dark felt-covered triangular wedge backing & side profile.
            Vessel(rack, "IstakaArka", rackWedge, rackFelt);

            // Stepped white/cream end-caps with small screws on both left and right edges.
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * .630f;
                Block(rack, new(x, .057f, -.007f), new(.028f, .124f, .062f), rackCap, 0xf3eee4);
                Block(rack, new(x, .180f, .001f), new(.026f, .122f, .046f), rackCap, 0xf3eee4);
                // Small dark metallic screws on each white cap.
                Box(rack, new(x, .048f, -.039f), new(.006f, .006f, .004f), 0x45413c);
                Box(rack, new(x, .196f, -.023f), new(.006f, .006f, .004f), 0x45413c);
            }
        }

        /// <summary>Vitrin için masasız bir ıstaka kurar.</summary>
        internal static void Raise(Transform rack)
        {
            EnsureRackAssets();
            BuildRack(rack);
        }

        /// <summary>Istakaya seçilen ahşabı ve kapağı giydirir.</summary>
        internal static void Dress(Transform rack, int kind)
        {
            EnsureRackAssets();
            foreach (var r in rack.GetComponentsInChildren<Renderer>(true))
            {
                var now = r.sharedMaterial;
                if (TableSet.IsRack(now, rackWood)) r.sharedMaterial = TableSet.Rack(kind, rackWood);
                else if (TableSet.IsCap(now, rackCap)) r.sharedMaterial = TableSet.Cap(kind, rackCap);
            }
        }

        internal static Vector3 Slot(int i) => new((i % 15 - 7) * .08f, .058f + (1 - i / 15) * .115f, -.006f);

        static Vector3 DiscardStackedPos(int k) =>
            Pile + new Vector3(((k * 7) % 5 - 2) * .0024f, .017f + k * .022f, ((k * 11) % 5 - 2) * .0024f);

        static Vector3 DiscardFannedPos(int k)
        {
            // Fan rightward into the open bottom-right felt corner so tiles never clip into the rack.
            int col = k % 4, row = k / 4;
            return Pile + new Vector3(col * .094f, .017f, -row * .126f);
        }

        public void Refresh(Snapshot v)
        {
            if (cardMode || casinoMode || parlorMode || damaMode)
            {
                for (int i = 0; i < seatCount; i++)
                {
                    var c = v.chairs[i];
                    if (!people[i].Fits(c) && c.name != null)
                    {
                        Object.Destroy(people[i].RootObject.gameObject);
                        people[i] = new PlayerFigure(seats[i], c.avatar, i == me, c.look);
                    }
                    if (casinoMode || parlorMode) people[i].RootObject.gameObject.SetActive(c.name != null && !sportMode);
                    if (!sportMode) people[i].SyncProp(c, old?.chairs[i]);
                }
                if (cardMode)
                {
                    bool endedNow = old?.pisti != null && old.pisti.stage == 0 && v.pisti != null && v.pisti.stage > 0;
                    Cards.Refresh(v);
                    if (endedNow) BeginPistiEndScene(v);
                }
                else if (damaMode)
                {
                    bool endedNow = old?.dama != null && old.dama.stage == 0 && v.dama != null && v.dama.stage > 0;
                    Dama.Refresh(v);
                    if (endedNow) BeginDamaEndScene(v);
                }
                else if (sportMode) Sport.Refresh(v);
                else if (parlorMode) Parlor.Refresh(v);
                else Casino.Refresh(v);
                if (me != 0 && Radio != null)
                    Radio.SyncState(v.radioChannel, v.radioVolume, v.radioTime, v.radioSeekSeq);
                old = v;
                return;
            }
            BeforeRefresh(v);
            for (int i = 0; i < 4; i++)
            {
                var c = v.chairs[i];
                var prev = old?.chairs[i];
                if (!people[i].Fits(c))
                {
                    Object.Destroy(people[i].RootObject.gameObject);
                    people[i] = new PlayerFigure(seats[i], c.avatar, i == me, c.look);
                }
                if (prev != null && Cosmetics.Rack(prev.look) != Cosmetics.Rack(c.look)) Dress(racks[i], Cosmetics.Rack(c.look)); // koltuğa başkası oturdu
                people[i].SyncProp(c, prev);
                if (prev != null && prev.occupied == c.occupied && prev.selected == c.selected &&
                    prev.flippedMask == c.flippedMask && prev.heldSlot == c.heldSlot && c.discards.SequenceEqual(prev.discards) &&
                    (c.remains?.Length ?? 0) == (prev.remains?.Length ?? 0) &&
                    (me != i || (old.taken == v.taken && v.rack.SequenceEqual(old.rack) && old.table.Length == v.table.Length && !TableChanged(old.table, v.table))) && prev.avatar == c.avatar) continue;
                Tiles.ReleaseList(seatTilesPool[i]);
                if (tiles[i]) Object.Destroy(tiles[i].gameObject);
                grips[i] = null;
                discardHolders[i].Clear();
                discardTiles[i].Clear();
                bool shown = c.remains != null && c.remains.Length == 30;
                var row = tiles[i] = Root(seats[i], "Taşlar");
                var rack = Root(row, "Sıralar", racks[i].localPosition);
                rack.localRotation = racks[i].localRotation;
                for (int j = 0; j < 30; j++)
                {
                    rackTile[i, j] = null;
                    bool present = (c.occupied & (1 << j)) != 0 && c.heldSlot != j;
                    bool selected = present && (c.selected & (1 << j)) != 0;
                    bool flipped = present && (c.flippedMask & (1 << j)) != 0;
                    var pos = Slot(j) + (selected ? new Vector3(0, .026f, -.027f) : default);
                    if (i == me) slots[j].localPosition = pos;
                    if (!present) continue;
                    var tileObj = rackTile[i, j] = Tiles.Make(rack, pos, flipped ? -1 : i == me ? v.rack[j] : shown ? c.remains[j] : -1, .074f, selected: selected);
                    if (flipped) tileObj.localRotation = Quaternion.Euler(0, 180, 0);
                    seatTilesPool[i].Add(tileObj);
                    // Klasik modda masadaki bir pere işlenebilen (işlek) taşın altına yeşil çizgi.
                    if (i == me && v.mode == RuleMode.Strict && v.rack[j] >= 0 && Islek(v.rack[j], v))
                        Box(rack, pos + new Vector3(0, -.053f, -.03f), new Vector3(.064f, .007f, .007f), 0x3BE27A, true).name = IslekMark;
                    // Soldaki atık yığınından alınan taşı ıstakada altın çerçeve/şerit ile belirginleştir.
                    if (i == me && v.taken >= 0 && v.rack[j] == v.taken)
                    {
                        Box(rack, pos + new Vector3(0, .054f, -.028f), new Vector3(.068f, .008f, .009f), 0xFFB833, true).name = TakenMark;
                        Box(rack, pos + new Vector3(-.037f, 0, -.028f), new Vector3(.007f, .106f, .009f), 0xFFB833, true).name = TakenMark;
                        Box(rack, pos + new Vector3(.037f, 0, -.028f), new Vector3(.007f, .106f, .009f), 0xFFB833, true).name = TakenMark;
                    }
                }
                if (picking[i] && c.heldSlot >= 0)
                {
                    var rackPoint = racks[i].TransformPoint(Slot(c.heldSlot));
                    people[i].Reach = seats[i].InverseTransformPoint(rackPoint) + new Vector3(.05f, .06f, -.052f);
                    people[i].Until = Time.time + .25f;
                }
                picking[i] = false;
                if (c.heldSlot >= 0)
                {
                    bool heldFlipped = (c.flippedMask & (1 << c.heldSlot)) != 0;
                    grips[i] = Tiles.Make(people[i].Grip, people[i].TileOffset, (i == me && !heldFlipped) ? v.held : -1, .078f, true);
                    if (heldFlipped) grips[i].localRotation = Quaternion.Euler(-90, 0, 0);
                    seatTilesPool[i].Add(grips[i]);
                }

                // Render ALL discarded tiles with individual colliders (supports Shift-fan & exact tile selection).
                for (int k = 0; k < c.discards.Length; k++)
                {
                    var startPos = Vector3.Lerp(DiscardStackedPos(k), DiscardFannedPos(k), fanBlend[i]);
                    var holder = Target(row, startPos, new(.090f, .022f, .120f), Spot.Pile, i, k).transform;
                    holder.localRotation = Quaternion.Euler(0, DiscardYaw(c.discards[k]) * (1f - fanBlend[i]), 0);
                    var thrownTile = Tiles.Make(holder, Vector3.zero, c.discards[k], .088f, true);
                    seatTilesPool[i].Add(thrownTile);
                    discardTiles[i].Add(thrownTile);
                    discardHolders[i].Add(holder);
                }
            }
            if (old == null || old.count != v.count || old.indicator != v.indicator ||
                old.table.Length != v.table.Length || TableChanged(old.table, v.table))
                Layout(v);
            if (me != 0 && Radio != null)
                Radio.SyncState(v.radioChannel, v.radioVolume, v.radioTime, v.radioSeekSeq);
            else if (me == 0 && Radio != null && old != null && (old.radioChannel != v.radioChannel || Mathf.Abs(old.radioVolume - v.radioVolume) > .01f))
                Radio.SyncState(v.radioChannel, v.radioVolume, v.radioTime, v.radioSeekSeq);
            if (old != null && old.phase != Phase.HandEnd && v.phase == Phase.HandEnd && (uint)v.winner < 4)
                app.StartCoroutine(FinishMoveRoutine(v.winner, v.chairs[v.winner].finishMove));
            old = v;
            AfterRefresh(v);
        }

        // El bitiren oyuncu seçtiği hareketle sağdaki, soldaki ya da iki ıstakaya birden vurur;
        // vurulan ıstakadaki taşlar keçeye saçılır. Taşlar yeni dağıtımda Refresh ile yeniden kurulur.
        IEnumerator FinishMoveRoutine(int s, int move)
        {
            yield return new WaitForSeconds(.5f);
            foreach (int t in FinishTargets(s, move))
            {
                if (!room || people[s] == null) yield break;
                // Istakanın el bitirene yakın ucuna vur.
                var endA = racks[t].TransformPoint(new Vector3(-.45f, .16f, 0));
                var endB = racks[t].TransformPoint(new Vector3(.45f, .16f, 0));
                var me0 = seats[s].position;
                var hit = (endA - me0).sqrMagnitude < (endB - me0).sqrMagnitude ? endA : endB;
                people[s].Reach = seats[s].InverseTransformPoint(hit + Vector3.up * .12f);
                people[s].Until = Time.time + .75f;
                yield return new WaitForSeconds(.28f);
                people[s].Reach = seats[s].InverseTransformPoint(hit);
                yield return new WaitForSeconds(.1f);
                ScatterRack(t);
                yield return new WaitForSeconds(.5f);
            }
        }

        void ScatterRack(int t)
        {
            if (sound && tileAudio != null)
            {
                sound.pitch = .62f;
                sound.PlayOneShot(tileAudio.PickClip(EventKind.MoveRack), 1f);
                sound.pitch = .9f;
                sound.PlayOneShot(tileAudio.PickClip(EventKind.Discard), .8f);
            }
            var row = tiles[t] ? tiles[t].Find("Sıralar") : null;
            if (!row || !tiles[t]) return;
            var list = new List<Transform>();
            for (int k = 0; k < row.childCount; k++)
            {
                var child = row.GetChild(k);
                if (child.name == IslekMark || child.name == TakenMark) child.gameObject.SetActive(false);
                else if (child.gameObject.activeSelf) list.Add(child);
            }
            foreach (var tile in list)
            {
                int slot = 0;
                while (slot < 30 && rackTile[t, slot] != tile) slot++;
                var remains = old.chairs[t].remains;
                int id = slot == 30 ? -1 : t == me ? old.rack[slot] : remains != null && remains.Length == 30 ? remains[slot] : -1;
                var from = seats[t].InverseTransformPoint(tile.position);
                var fromRot = Quaternion.Inverse(seats[t].rotation) * tile.rotation;
                tile.gameObject.SetActive(false);
                var flying = Tiles.Make(tiles[t], from, id, .074f);
                flying.localRotation = fromRot;
                seatTilesPool[t].Add(flying);
                var to = new Vector3(Mathf.Clamp(from.x * 1.15f + UnityEngine.Random.Range(-.12f, .12f), -.78f, .78f),
                    .761f + .074f * Tiles.ThicknessRatio * .5f, UnityEngine.Random.Range(-.93f, -.66f));
                var toRot = Quaternion.Euler(id >= 0 ? 90f : -90f, UnityEngine.Random.Range(-70f, 70f), 0);
                app.StartCoroutine(TumbleTile(flying, from, to, fromRot, toRot, UnityEngine.Random.Range(.38f, .62f)));
            }
        }

        static IEnumerator TumbleTile(Transform tile, Vector3 from, Vector3 to, Quaternion fromRot, Quaternion toRot, float time)
        {
            var spin = Quaternion.Euler(UnityEngine.Random.Range(-540f, 540f), UnityEngine.Random.Range(-360f, 360f), 0);
            float height = UnityEngine.Random.Range(.12f, .26f);
            for (float e = 0; e < time; e += Time.deltaTime)
            {
                if (!tile || !tile.gameObject.activeInHierarchy) yield break;
                float u = e / time;
                tile.localPosition = Vector3.Lerp(from, to, u) + Vector3.up * (height * 4f * u * (1f - u));
                tile.localRotation = Quaternion.Slerp(fromRot * Quaternion.Slerp(Quaternion.identity, spin, u), toRot, u * u);
                yield return null;
            }
            if (tile && tile.gameObject.activeInHierarchy)
            {
                tile.localPosition = to;
                tile.localRotation = toRot;
            }
        }

        const string IslekMark = "İşlek";
        const string TakenMark = "YandanAlınan";

        internal static bool Islek(int id, Snapshot v)
        {
            var wild = v.Wild;
            var tile = new Tile(id);
            if (tile.IsJoker(wild) || v.table == null) return false;
            foreach (var g in v.table)
            {
                if (g?.ids == null || g.ids.Length < 3) continue;
                var tiles = g.ids.Select(x => new Tile(x)).ToList();
                if (Meld.Validate(tiles, wild) is not { } m || m.Kind == MeldKind.Pair) continue;
                if (m.SwapIndex(tile, wild) >= 0) return true;
                if (m.Extend(tile, wild) != null) return true;
            }
            return false;
        }

        static bool TableChanged(Group[] a, Group[] b)
        {
            for (int i = 0; i < a.Length; i++)
                if (!a[i].ids.SequenceEqual(b[i].ids) || a[i].hasPos != b[i].hasPos ||
                    a[i].flippedMask != b[i].flippedMask || a[i].rotation != b[i].rotation ||
                    Mathf.Abs(a[i].x - b[i].x) > .001f || Mathf.Abs(a[i].z - b[i].z) > .001f)
                    return true;
            return false;
        }

        void Layout(Snapshot v)
        {
            Tiles.ReleaseList(centerTilesPool);
            meldTile.Clear();
            if (center) Object.Destroy(center.gameObject);
            center = Root(room, "Ortası");

            // Render ALL remaining stock tiles in 7-tile center stacks (7'şerli kule taşlar).
            const int perStack = 7;
            const float tileW = .082f, tileThick = tileW * Tiles.ThicknessRatio, stepY = tileThick + .0008f;
            int stackCount = v.count > 0 ? (v.count + perStack - 1) / perStack : 0;
            int rows = stackCount > 0 ? (stackCount + 4) / 5 : 1;
            const float dx = .102f, dz = .130f;
            float baseZ = rows > 1 ? .02f : .05f;

            for (int st = 0; st < stackCount; st++)
            {
                int inStack = Mathf.Min(perStack, v.count - st * perStack);
                int r = st / 5;
                int colsInRow = r == rows - 1 ? stackCount - r * 5 : 5;
                int col = st % 5;
                float sx = (col - (colsInRow - 1) * .5f) * dx;
                float sz = baseZ + (r - (rows - 1) * .5f) * dz;
                for (int k = 0; k < inStack; k++)
                {
                    var t = Tiles.Make(center, new(sx, .761f + tileThick * .5f + k * stepY, sz), -1, tileW, true);
                    float jitter = ((st * 7 + k * 13) % 5 - 2) * 0.95f;
                    t.localRotation = Quaternion.Euler(90, jitter, 0);
                    centerTilesPool.Add(t);
                }
                float h = inStack * stepY;
                stackTop = new Vector3(sx, .761f + h, sz);
                Target(center, new(sx, .761f + h * .5f, sz), new(.090f, h + .008f, .118f), Spot.Stack, st);
            }

            // Deste bittiyse sıradaki oyuncunun eli kapatabilmesi için ortada tıklanacak boş yer kalır.
            if (v.count == 0) Target(center, new(0, .775f, .05f), new(.52f, .02f, .2f), Spot.Stack, 0);

            // Indicator tile (Gösterge) placed face-up clearly in front of the center stacks.
            float indZ = rows > 1 ? -.185f : -.115f;
            centerTilesPool.Add(Tiles.Make(center, new(0, .761f + .088f * Tiles.ThicknessRatio * .5f, indZ), v.indicator, .088f, true));

            // Melds: custom-positioned melds go to exact chosen (x, z); auto melds use clean per-seat lanes.
            meldTargets = new Vector3[v.table.Length];
            meldFrames.Clear();
            for (int j = 0; j < v.table.Length; j++)
            {
                var g = v.table[j];
                if (!g.hasPos) continue;
                var holder = Root(center, "SerbestPer", new(g.x, 0, g.z));
                holder.localRotation = seats[g.owner].localRotation * Quaternion.Euler(0, 90f * g.rotation, 0);
                const float w = .062f;
                float mh = w * .95f * Tiles.ThicknessRatio;
                float x0 = -(g.ids.Length - 1) * w * .5f;
                for (int ti = 0; ti < g.ids.Length; ti++)
                {
                    var p = new Vector3(x0 + ti * w, .761f + mh * .5f, 0);
                    bool flipped = (g.flippedMask & (1 << ti)) != 0;
                    var tObj = Tiles.Make(holder, p, flipped ? -1 : g.ids[ti], w * .95f, true);
                    if (flipped) tObj.localRotation = Quaternion.Euler(-90, 0, 0);
                    centerTilesPool.Add(tObj);
                    meldTile[g.ids[ti]] = tObj;
                    Target(holder, p, new(w, mh + .006f, w * 1.35f), Spot.Meld, j, ti);
                    meldTargets[j] = holder.TransformPoint(p);
                }
                meldFrames.Add(new MeldFrame(j, new Vector3(g.x, 0, g.z),
                    holder.localRotation * Vector3.right, holder.localRotation * Vector3.forward, g.ids.Length, w));
            }

            for (int i = 0; i < 4; i++)
            {
                var lane = Root(center, "Perler");
                lane.rotation = seats[i].rotation;
                var indices = Enumerable.Range(0, v.table.Length)
                    .Where(j => v.table[j].owner == i && !v.table[j].hasPos).ToArray();
                if (indices.Length == 0) continue;

                // Stack melds vertically (üstlü altlı) in tidy centered columns in front of each seat's rack.
                int rowsPerCol = indices.Length > 8 ? 5 : 4;
                int colCount = (indices.Length + rowsPerCol - 1) / rowsPerCol;
                var colMaxTiles = new int[colCount];
                for (int k = 0; k < indices.Length; k++)
                {
                    int col = k / rowsPerCol;
                    int len = v.table[indices[k]].ids.Length;
                    if (len > colMaxTiles[col]) colMaxTiles[col] = len;
                }

                const float baseW = .062f;
                const float colGapUnits = .85f;
                float totalUnits = colMaxTiles.Sum() + Mathf.Max(0, colCount - 1) * colGapUnits;
                float w = Mathf.Min(baseW, .92f / Mathf.Max(1f, totalUnits));
                float mh = w * .95f * Tiles.ThicknessRatio;
                float colGap = w * colGapUnits;
                float rowStep = w * 1.52f;
                float zStart = rowsPerCol > 4 ? -.80f : -.78f;

                float totalWidth = totalUnits * w;
                var colLeft = new float[colCount];
                float curX = -totalWidth * .5f;
                for (int c = 0; c < colCount; c++)
                {
                    colLeft[c] = curX;
                    curX += colMaxTiles[c] * w + colGap;
                }

                var laneRight = seats[i].localRotation * Vector3.right;
                var laneForward = seats[i].localRotation * Vector3.forward;
                for (int k = 0; k < indices.Length; k++)
                {
                    int j = indices[k];
                    var g = v.table[j];
                    int col = k / rowsPerCol;
                    int row = k % rowsPerCol;
                    float x0 = colLeft[col] + w * .5f;
                    float z = zStart + row * rowStep;
                    for (int ti = 0; ti < g.ids.Length; ti++)
                    {
                        var p = new Vector3(x0 + ti * w, .761f + mh * .5f, z);
                        bool flipped = (g.flippedMask & (1 << ti)) != 0;
                        var tObj = Tiles.Make(lane, p, flipped ? -1 : g.ids[ti], w * .95f, true);
                        if (flipped) tObj.localRotation = Quaternion.Euler(-90, 0, 0);
                        centerTilesPool.Add(tObj);
                        meldTile[g.ids[ti]] = tObj;
                        Target(lane, p, new(w, mh + .006f, w * 1.35f), Spot.Meld, j, ti);
                        meldTargets[j] = lane.TransformPoint(p);
                    }
                    var localMid = new Vector3(x0 + (g.ids.Length - 1) * w * .5f, 0, z);
                    var roomMid = room.InverseTransformPoint(lane.TransformPoint(localMid));
                    meldFrames.Add(new MeldFrame(j, roomMid, laneRight, laneForward, g.ids.Length, w));
                }
            }
        }

        public void StartDealAnimation()
        {
            if (cardMode || casinoMode || parlorMode || damaMode) return;
            // Deduplicate rapid double calls (Board ctor + initial Deal RPC) so audio never overlaps.
            if (Time.unscaledTime - lastDealStartedAt < 0.85f) return;
            lastDealStartedAt = Time.unscaledTime;
            StopDeal();
            if (!app || Application.isBatchMode) return;
            dealing = true;
            centerDealt = false;
            dealtTiles = 0;
            dealRoutine = app.StartCoroutine(DealShow());
        }

        public void ApplyAudioSettings()
        {
            var s = app?.settings;
            float sfx = s != null ? Mathf.Clamp01(s.sfxVolume) : 1f;
            if (sound) sound.volume = sfx;
            ambience?.ApplySettings(s);
            Cards?.SetVolumeScale(sfx);
            Dama?.SetVolumeScale(sfx);
        }

        public void DamaCue(int seat, int code, string message)
        {
            Dama?.Cue(seat, code, message);
            if ((uint)seat >= 4 || people[seat] == null) return;
            int targetSq = -1;
            if (!string.IsNullOrEmpty(message))
            {
                var parts = message.Split(';');
                if (parts.Length >= 2) int.TryParse(parts[1], out targetSq);
                else int.TryParse(parts[0], out targetSq);
            }
            var focusLocal = (uint)targetSq < 64 ? DamaTable.SquareWorldLocal(targetSq) : new Vector3(0, .82f, 0);
            Attention(room.TransformPoint(focusLocal), 1.2f);
            if (code is DamaHost.CueMove or DamaHost.CueCapture)
            {
                people[seat].Reach = seats[seat].InverseTransformPoint(room.TransformPoint(focusLocal + Vector3.up * .07f));
                people[seat].Until = Time.time + .55f;
            }
        }

        public void CasinoCue(int seat, int code) => Casino?.Cue(seat, code);
        // Koltuk 0'ın çevresinde (sağ, sol, sağ arka, sol arka) başka koltuklardan ve masadan en uzak yeri seçer.
        void PlaceRadio(float[] yaws, Vector3[] shifts, float edge)
        {
            Vector3 Chair(int i) => (shifts != null && i < shifts.Length ? shifts[i] : Vector3.zero) + Quaternion.Euler(0, yaws[i], 0) * new Vector3(0, 0, -1.87f);
            var rot0 = Quaternion.Euler(0, yaws[0], 0);
            var origin = shifts != null && shifts.Length > 0 ? shifts[0] : Vector3.zero;
            var candidates = new (Vector3 local, float yaw)[]
            {
                (Radio.TablePos, -94f), (new Vector3(-.82f, 0, -1.58f), 94f),
                (new Vector3(.78f, 0, -2.25f), -60f), (new Vector3(-.78f, 0, -2.25f), 60f),
                (new Vector3(.45f, 0, -2.6f), -25f), (new Vector3(-.45f, 0, -2.6f), 25f),
            };
            float best = float.MinValue;
            (Vector3 pos, Quaternion rot) pick = (origin + rot0 * Radio.TablePos, rot0 * Radio.TableRot);
            foreach (var (local, yaw) in candidates)
            {
                var p = origin + rot0 * local;
                float clear = float.MaxValue;
                for (int i = 1; i < yaws.Length; i++) clear = Mathf.Min(clear, Vector2.Distance(new Vector2(p.x, p.z), new Vector2(Chair(i).x, Chair(i).z)));
                // Masaya (merkezden ~1.45 m içi) girmesin.
                float fromCenter = new Vector2(p.x, p.z).magnitude;
                if (fromCenter < edge) clear -= 2f;
                if (clear > best) { best = clear; pick = (p, rot0 * Quaternion.Euler(0, yaw, 0)); }
            }
            Radio.Place(pick.pos, pick.rot);
        }

        public void ParlorCue(int seat, int code, string message)
        {
            Parlor?.Cue(seat, code, message);
            Sport?.Cue(seat, code, message);
        }
        public void PlayChatPop() => ambience?.PlayChatPop();
        public void PlayTurnCue() => ambience?.PlayTurnCue();
        public void PlayTimerTick() => ambience?.PlayTimerTick();
        public void CelebratePisti(int seat, int points)
        {
            bool jack = points >= 20;
            ambience?.PlayPistiCelebration(jack);
            Cards?.BurstPisti(jack);
        }

        readonly AudioSource[] voiceSources = new AudioSource[RoomRules.MaxSeats];

        // Söz sesini konuşan karakterin başından 3B olarak çalar; yeni söz eskisini keser.
        public void Speak(int s, AudioClip clip)
        {
            if (!clip || (uint)s >= seatCount || people[s] == null) return;
            var src = voiceSources[s];
            if (!src)
            {
                var go = new GameObject("Ses " + s);
                go.transform.SetParent(room, false);
                src = voiceSources[s] = go.AddComponent<AudioSource>();
                src.spatialBlend = 1f;
                src.minDistance = 1.2f;
                src.maxDistance = 9f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.dopplerLevel = 0f;
            }
            src.transform.position = HeadWorld(s);
            src.Stop();
            src.clip = clip;
            src.Play();
        }

        public Vector3 HeadWorld(int seat) => Sport != null ? Sport.HeadWorld(seat) :
            (uint)seat < seatCount && people[seat] != null ? people[seat].HeadWorld : Vector3.up * 1.8f;

        internal CemalDayiNpc Cemal => cemalDayi;
        public void RequestTea(int seat) => cemalDayi?.RequestServiceForSeat(seat);

        public Vector3 CemalHeadWorld => cemalDayi != null ? cemalDayi.HeadWorld : new Vector3(2.25f, 1.85f, 4.25f);

        public void FlickCigarette(int s, Vector3 roomTarget, bool wasLit)
        {
            if ((uint)s >= 4 || people[s] == null) return;
            var start = people[s].CigaretteWorld;
            var target = room.TransformPoint(roomTarget);
            var others = new List<Vector3>(6);
            for (int i = 0; i < 4; i++)
            {
                if (i == s || people[i] == null) continue;
                others.Add(people[i].TorsoWorld);
                others.Add(people[i].HeadWorld - Vector3.up * .18f);
            }
            Cigarette.LaunchFlick(app, room, start, target, wasLit, others.ToArray());
        }

        public bool LookingAtAshtray()
        {
            var ray = camera.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            var seat = seats[me];
            var localRay = new Ray(seat.InverseTransformPoint(ray.origin), seat.InverseTransformDirection(ray.direction));
            return Cigarette.Target.IntersectRay(localRay);
        }

        public Vector3 AimRoomTarget()
        {
            var ray = camera.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            // Check if aiming directly toward one of the other 3 players first so flicking at a friend hits accurately!
            float bestDist = 10f;
            Vector3 bestWorld = default;
            bool hitPlayer = false;
            for (int i = 0; i < 4; i++)
            {
                if (i == me || people[i] == null) continue;
                foreach (var pt in new[] { people[i].TorsoWorld, people[i].HeadWorld - Vector3.up * .18f })
                {
                    float along = Vector3.Dot(pt - ray.origin, ray.direction);
                    if (along <= .2f || along >= bestDist) continue;
                    float perp = Vector3.Distance(ray.origin + ray.direction * along, pt);
                    if (perp < .34f)
                    {
                        bestDist = along;
                        bestWorld = pt;
                        hitPlayer = true;
                    }
                }
            }
            if (hitPlayer) return room.InverseTransformPoint(bestWorld);
            if (Physics.Raycast(ray, out var hit, 9f)) return room.InverseTransformPoint(hit.point);
            var felt = new Plane(Vector3.up, room.TransformPoint(new Vector3(0, .761f, 0)));
            if (felt.Raycast(ray, out float enter) && enter > .1f && enter < 8f)
                return room.InverseTransformPoint(ray.GetPoint(enter));
            return room.InverseTransformPoint(ray.GetPoint(3.4f));
        }

        public void ReachTo(int s, float roomX, float roomZ)
        {
            if ((uint)s >= 4 || people[s] == null) return;
            var worldTarget = room.TransformPoint(new Vector3(roomX, .89f, roomZ));
            people[s].Reach = seats[s].InverseTransformPoint(worldTarget);
            people[s].Until = Time.time + .95f;
        }

        public Vector3 StackWorld => room ? room.TransformPoint(stackTop) : Vector3.zero;

        public Vector3 DiscardWorld(int seat)
        {
            if ((uint)seat >= 4 || !seats[seat]) return Vector3.zero;
            int count = old?.chairs != null && seat < old.chairs.Length && old.chairs[seat].discards != null
                ? Math.Max(0, old.chairs[seat].discards.Length - 1) : 0;
            return seats[seat].TransformPoint(DiscardStackedPos(count));
        }

        public bool IsTileAnimating => dealing || flights.Count > 0;

        public void Animate(EventKind kind, int s, int meld)
        {
            if (kind == EventKind.Deal)
            {
                StartDealAnimation();
                return;
            }
            if (s < 0 || kind is EventKind.Warning or EventKind.Penalty or EventKind.Confirm or EventKind.Emote or EventKind.Reach or EventKind.FlickCigarette) return;
            Remember(kind, s, meld);
            // Atılan ve serilen taşın sesi yere değince çalar (Land).
            bool landsLater = !Application.isBatchMode && kind is EventKind.Discard or EventKind.Open or EventKind.AddToMeld;
            if (!landsLater && sfxLimiter.TryAcquire(Time.unscaledTime))
            {
                var clip = tileAudio.PickClip(kind);
                sound.pitch = UnityEngine.Random.Range(.95f, 1.06f);
                sound.PlayOneShot(clip, UnityEngine.Random.Range(.76f, .92f));
            }
            var p = people[s];
            // A draw also emits Pick. Preserve the initial reach to the stack or pile.
            if (kind == EventKind.Pick)
            {
                picking[s] = p.Until <= Time.time;
                return;
            }
            Vector3 target;
            if ((kind == EventKind.TakeDiscard || kind == EventKind.Discard) && (uint)meld < 4)
            {
                target = seats[s].InverseTransformPoint(seats[meld].TransformPoint(Pile + Vector3.up * .08f));
            }
            else
            {
                target = kind switch
                {
                    EventKind.Draw => new Vector3(0, .96f, 0),
                    EventKind.TakeDiscard => new Vector3(-Pile.x, .92f, Pile.z),
                    EventKind.Discard => Pile + Vector3.up * .11f,
                    EventKind.Open or EventKind.Swap or EventKind.AddToMeld or EventKind.TakeFromMeld or EventKind.MoveMeld =>
                        (uint)meld < meldTargets.Length ? seats[s].InverseTransformPoint(meldTargets[meld]) + Vector3.up * .08f
                            : new Vector3(0, .84f, -.55f),
                    _ => new Vector3(.25f, 1.04f, -1.13f)
                };
            }
            p.Reach = target;
            float dist = Vector3.Distance(new Vector3(.35f, 1.15f, -1.65f), target);
            p.Until = Time.time + Mathf.Clamp(.48f + dist * .16f, .52f, .92f);
        }

        float dizzyStart, dizzyUntil;

        public void Exhale(int s, float intensity, bool dizzy)
        {
            if ((uint)s >= 4 || people[s] == null) return;
            people[s].Exhale(intensity);
            if (!dizzy || s != me) return;
            dizzyStart = Time.time;
            dizzyUntil = Time.time + 4.5f;
            app.Toast("Başın döndü! Biraz ara ver.");
        }

        public void SmokeRing(int s)
        {
            if ((uint)s < seatCount && people[s] != null) people[s].SmokeRing();
        }

        // Yalnızca yerel kamerayı sallar; ağdaki bakış yönü değişmez.
        float Dizziness => Time.time >= dizzyUntil ? 0f :
            Mathf.Clamp01((Time.time - dizzyStart) / .6f) * Mathf.Clamp01((dizzyUntil - Time.time) / 1.8f);

        void SetCamera(Vector2 look)
        {
            lastLook = look;
            if (Sport != null)
            {
                Sport.Apply(camera, shake);
                if (ShotPose.HasValue) camera.transform.SetPositionAndRotation(room.TransformPoint(ShotPose.Value.pos), room.rotation * ShotPose.Value.rot);
                return;
            }
            var seat = seats[me];
            Vector3 seatedPos = seat.TransformPoint(people[me].Eye + CameraLift);
            Quaternion seatedRot = seat.rotation * Quaternion.Euler(-look.y, look.x, 0);
            float dizzy = Dizziness;
            if (dizzy > 0)
            {
                float t = Time.time;
                seatedRot *= Quaternion.Euler(Mathf.Sin(t * 2.2f) * 3.5f * dizzy,
                    Mathf.Sin(t * 1.6f) * 5f * dizzy, Mathf.Sin(t * 1.3f + 1f) * 8f * dizzy);
            }
            if (shake > .01f)
            {
                float t = Time.time * 41f;
                seatedRot *= Quaternion.Euler(Mathf.Sin(t) * .42f * shake, Mathf.Sin(t * 1.27f + 1f) * .28f * shake, Mathf.Sin(t * .9f) * .3f * shake);
            }
            float closeUp = CloseUp(seatedPos, out var closeLook);
            if (closeUp > 0f) seatedRot = Quaternion.Slerp(seatedRot, closeLook, closeUp);
            // Position cleanly below the hanging lamp shade + hide lamp meshes in Top-Down so view is 100% unobstructed,
            // while framing the player's own rack/hand comfortably at the bottom of the screen.
            Vector3 topPos = seat.TransformPoint(new Vector3(0, 2.54f, -.52f));
            Quaternion topRot = seat.rotation * Quaternion.Euler(76f, 0, 0);
            camera.transform.SetPositionAndRotation(
                Vector3.Lerp(seatedPos, topPos, topDownBlend),
                Quaternion.Slerp(seatedRot, topRot, topDownBlend));
            if (ShotPose.HasValue)
                camera.transform.SetPositionAndRotation(room.TransformPoint(ShotPose.Value.pos),
                    room.rotation * ShotPose.Value.rot);
            bool showLamp = topDownBlend < .28f;
            for (int i = 0; i < centerLampMeshes.Length; i++)
                if (centerLampMeshes[i] && centerLampMeshes[i].enabled != showLamp)
                    centerLampMeshes[i].enabled = showLamp;
            float targetFov = TopDown
                ? (Zooming ? 36f : 68f)
                : (Zooming ? Mathf.Clamp(fov * .46f, 26f, 38f) : fov);
            targetFov = Mathf.Lerp(targetFov, 44f, closeUp * closeZoom);
            targetFov += Mathf.Sin(Time.time * 2.6f) * 4f * dizzy * (1f - topDownBlend);
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, targetFov, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }

        public void ClearHover()
        {
            hover.enabled = false;
            HidePreview();
        }

        public void HidePreview()
        {
            if (previewRoot) previewRoot.gameObject.SetActive(false);
        }

        public Vector3 SnapTablePoint(Vector3 rawRoomPos, int placeCount, int ignoreMeld, int quarterTurns, out bool snapped)
        {
            int owner = (uint)ignoreMeld < (old?.table?.Length ?? 0) ? old.table[ignoreMeld].owner : me;
            var rot = seats[owner].localRotation * Quaternion.Euler(0, 90f * quarterTurns, 0);
            return SnapPoint(rawRoomPos, rot * Vector3.right, rot * Vector3.forward,
                placeCount, meldFrames, ignoreMeld, out snapped);
        }

        internal static Vector3 SnapPoint(Vector3 raw, Vector3 myRight, Vector3 myForward,
            int placeCount, IReadOnlyList<MeldFrame> frames, int ignoreMeld, out bool snapped)
        {
            const float W = .062f;
            float myHalfW = Mathf.Max(1, placeCount) * W * .5f;
            float myHalfH = W * .95f * 1.34f * .5f;
            Vector3 clamped = new(Mathf.Clamp(raw.x, -1.16f, 1.16f), 0, Mathf.Clamp(raw.z, -1.16f, 1.16f));
            snapped = false;
            if (frames == null || frames.Count == 0) return clamped;

            bool Overlaps(Vector3 pos)
            {
                for (int i = 0; i < frames.Count; i++)
                {
                    var f = frames[i];
                    if (f.MeldIndex == ignoreMeld) continue;
                    bool parallel = Mathf.Abs(Vector3.Dot(f.Right, myRight)) > .5f;
                    float fHalfW = parallel ? f.HalfW : f.HalfH;
                    float fHalfH = parallel ? f.HalfH : f.HalfW;
                    Vector3 d = pos - f.Center;
                    if (Mathf.Abs(Vector3.Dot(d, myRight)) < fHalfW + myHalfW - .008f &&
                        Mathf.Abs(Vector3.Dot(d, myForward)) < fHalfH + myHalfH - .008f)
                        return true;
                }
                return false;
            }

            Vector3 ClampFelt(Vector3 p) => new(Mathf.Clamp(p.x, -1.16f, 1.16f), 0, Mathf.Clamp(p.z, -1.16f, 1.16f));

            // 1. Direct flush side-by-side snap on the exact same row (right or left of an existing tile/meld).
            float bestDist = float.MaxValue;
            Vector3 best = clamped;
            bool found = false;
            for (int i = 0; i < frames.Count; i++)
            {
                var f = frames[i];
                if (f.MeldIndex == ignoreMeld) continue;
                bool parallel = Mathf.Abs(Vector3.Dot(f.Right, myRight)) > .5f;
                float fHalfW = parallel ? f.HalfW : f.HalfH;
                Vector3 d = clamped - f.Center;
                float dx = Vector3.Dot(d, myRight);
                float dz = Vector3.Dot(d, myForward);
                if (Mathf.Abs(dz) > .075f) continue;

                float flush = fHalfW + myHalfW;
                foreach (float sideX in new[] { flush, -flush })
                {
                    if (Mathf.Abs(dx - sideX) > .070f) continue;
                    var cand = ClampFelt(f.Center + myRight * sideX);
                    if (Overlaps(cand)) continue;
                    float dist = Vector3.Distance(clamped, cand);
                    if (dist < bestDist) { bestDist = dist; best = cand; found = true; }
                }
            }
            if (found) { snapped = true; return best; }

            // 2. Clean stacked row directly above or below an existing meld, aligning edges or centers when close.
            for (int i = 0; i < frames.Count; i++)
            {
                var f = frames[i];
                if (f.MeldIndex == ignoreMeld) continue;
                bool parallel = Mathf.Abs(Vector3.Dot(f.Right, myRight)) > .5f;
                float fHalfW = parallel ? f.HalfW : f.HalfH;
                float fHalfH = parallel ? f.HalfH : f.HalfW;
                Vector3 d = clamped - f.Center;
                float dx = Vector3.Dot(d, myRight);
                float dz = Vector3.Dot(d, myForward);
                if (Mathf.Abs(dx) > fHalfW + myHalfW + .12f) continue;

                float rowPitch = fHalfH + myHalfH + .014f;
                foreach (float sideZ in new[] { rowPitch, -rowPitch })
                {
                    if (Mathf.Abs(dz - sideZ) > .042f) continue;
                    float targetX = dx;
                    float bestEdge = .045f;
                    foreach (float alignX in new[] { -fHalfW + myHalfW, fHalfW - myHalfW, 0f })
                    {
                        float err = Mathf.Abs(dx - alignX);
                        if (err < bestEdge) { bestEdge = err; targetX = alignX; }
                    }
                    var cand = ClampFelt(f.Center + myRight * targetX + myForward * sideZ);
                    if (Overlaps(cand)) continue;
                    float dist = Vector3.Distance(clamped, cand);
                    if (dist < bestDist) { bestDist = dist; best = cand; found = true; }
                }
            }
            if (found) { snapped = true; return best; }

            // 3. Same-row horizontal line alignment for separate melds placed next to each other with a gap.
            float bestRowErr = .052f;
            for (int i = 0; i < frames.Count; i++)
            {
                var f = frames[i];
                if (f.MeldIndex == ignoreMeld) continue;
                bool parallel = Mathf.Abs(Vector3.Dot(f.Right, myRight)) > .5f;
                float fHalfW = parallel ? f.HalfW : f.HalfH;
                Vector3 d = clamped - f.Center;
                float dx = Vector3.Dot(d, myRight);
                float dz = Vector3.Dot(d, myForward);
                float rowErr = Mathf.Abs(dz);
                if (rowErr >= bestRowErr || Mathf.Abs(dx) > fHalfW + myHalfW + .42f) continue;
                float minDx = fHalfW + myHalfW + .004f;
                float safeDx = Mathf.Abs(dx) < minDx ? (dx >= 0 ? minDx : -minDx) : dx;
                var cand = ClampFelt(f.Center + myRight * safeDx);
                if (Overlaps(cand)) continue;
                bestRowErr = rowErr;
                best = cand;
                found = true;
            }
            if (found) { snapped = true; return best; }

            return clamped;
        }

        public void ShowPreview(Vector3 roomPos, int tileCount, bool snapped = false, int ownerSeat = -1, int quarterTurns = 0)
        {
            if (tileCount <= 0) { HidePreview(); return; }
            if (!previewRoot || previewCount != tileCount)
            {
                if (previewRoot) Object.Destroy(previewRoot.gameObject);
                previewRoot = Root(room, "YerleştirmeÖnizleme");
                previewCount = tileCount;
                previewSnapped = false;
                const float w = .062f;
                int shown = Mathf.Min(tileCount, 12);
                float x0 = -(shown - 1) * w * .5f;
                previewRenderers = new MeshRenderer[shown];
                for (int i = 0; i < shown; i++)
                    previewRenderers[i] = Tiles.MakeGhost(previewRoot,
                        new Vector3(x0 + i * w, .761f + w * .95f * Tiles.ThicknessRatio * .5f + .003f, 0), w * .95f, true)
                        .GetComponent<MeshRenderer>();
            }
            if (previewSnapped != snapped)
            {
                previewSnapped = snapped;
                var mat = Tiles.GhostMaterial(snapped);
                for (int i = 0; i < previewRenderers.Length; i++)
                    if (previewRenderers[i]) previewRenderers[i].sharedMaterial = mat;
            }
            int seatIdx = (uint)ownerSeat < 4 ? ownerSeat : me;
            previewRoot.gameObject.SetActive(true);
            previewRoot.localPosition = new Vector3(Mathf.Clamp(roomPos.x, -1.16f, 1.16f), 0, Mathf.Clamp(roomPos.z, -1.16f, 1.16f));
            previewRoot.localRotation = seats[seatIdx].localRotation * Quaternion.Euler(0, 90f * quarterTurns, 0);
        }

        void Outline(Transform basis, Vector3 pos, Vector2 size, bool flat)
        {
            if (!hover.enabled) hover.enabled = true;
            hover.transform.SetPositionAndRotation(basis.TransformPoint(pos),
                basis.rotation * (flat ? Quaternion.Euler(90, 0, 0) : Quaternion.identity));
            hover.widthMultiplier = Mathf.Clamp(size.x * .04f, .003f, .009f);
            var half = size * .5f;
            hover.SetPosition(0, new(-half.x, -half.y, 0));
            hover.SetPosition(1, new(-half.x, half.y, 0));
            hover.SetPosition(2, new(half.x, half.y, 0));
            hover.SetPosition(3, new(half.x, -half.y, 0));
        }

        // Dünyadaki bir noktanın ekrandaki yeri; kameranın arkasındaysa boş.
        internal Vector2? WorldToScreen(Vector3 world)
        {
            if (!camera) return null;
            var p = camera.WorldToScreenPoint(world);
            return p.z > 0 ? new Vector2(p.x, p.y) : null;
        }

        // Kumar masasının kendi koordinatındaki bir noktanın ekrandaki yeri; kameranın arkasındaysa boş.
        internal Vector2? ScreenPoint(Vector3 casinoLocal)
        {
            if (Casino == null || !camera) return null;
            var p = camera.WorldToScreenPoint(Casino.WorldPoint(casinoLocal));
            return p.z > 0 ? new Vector2(p.x, p.y) : null;
        }

        PropState? LookedAtProp(Ray world, Chair myChair)
        {
            var seat = seats[me];
            var ray = new Ray(seat.InverseTransformPoint(world.origin), seat.InverseTransformDirection(world.direction));
            if (myChair.prop == PropState.CigaretteUnlit)
                return Cigarette.LighterTarget.IntersectRay(ray) ? PropState.CigaretteLighting : null;
            if (myChair.prop != PropState.Rest) return null;
            if (Tea.Target.IntersectRay(ray)) return myChair.sip >= Chair.Empty ? PropState.TeaClink : PropState.TeaHand;
            if (Rosary.Target.IntersectRay(ray)) return PropState.RosaryHand;
            if (Cigarette.PackTarget.IntersectRay(ray)) return PropState.CigaretteUnlit;
            if (Cigarette.LighterTarget.IntersectRay(ray)) return PropState.CigaretteLighting;
            if (Cigarette.Target.IntersectRay(ray)) return PropState.CigaretteHand;
            if (myChair.treat > 0 && myChair.bite > 0 && PlayerFigure.TreatTarget.IntersectRay(ray)) return PropState.Treat;
            return null;
        }

        public Hit Point(Vector2 look, Vector2? screenCursor, out Vector3 aim, out PropState? prop, out Vector3 tablePoint)
        {
            SetCamera(look);
            if (Sport != null)
            {
                // Ayakta oynanır: sehpa, çay, taş yoktur; nişanı Controls.Sport kurar.
                aim = new Vector3(.35f, 1, -1.18f);
                prop = null;
                tablePoint = default;
                ClearHover();
                return null;
            }
            // Kuş bakışında ve imleci açık masalarda (kumar/kart/zar) ışın fare imlecinden çıkar; yoksa ekran ortasından.
            var ray = screenCursor.HasValue
                ? camera.ScreenPointToRay(screenCursor.Value)
                : camera.ViewportPointToRay(new Vector3(.5f, .5f, 0));

            // Compute exact intersection with the felt plane for free table placement.
            var feltPlane = new Plane(Vector3.up, room.TransformPoint(new Vector3(0, .761f, 0)));
            tablePoint = feltPlane.Raycast(ray, out float enter)
                ? room.InverseTransformPoint(ray.GetPoint(enter))
                : default;

            prop = TopDown ? null : LookedAtProp(ray, old.chairs[me]);
            bool found = Physics.Raycast(ray, out var hit, 6f);
            aim = found ? seats[me].InverseTransformPoint(hit.point) : new Vector3(.35f, 1, -1.18f);
            aim = new Vector3(Mathf.Clamp(aim.x, -1.28f, 1.28f), Mathf.Clamp(aim.y, .75f, 1.8f), Mathf.Clamp(aim.z, -1.95f, 1.28f));
            Pose(me, look, aim);
            if (prop.HasValue)
            {
                var bounds = prop.Value switch
                {
                    PropState.TeaHand or PropState.TeaClink => Tea.Target,
                    PropState.RosaryHand => Rosary.Target,
                    PropState.CigaretteUnlit => Cigarette.PackTarget,
                    PropState.CigaretteLighting => Cigarette.LighterTarget,
                    PropState.Treat => PlayerFigure.TreatTarget,
                    _ => Cigarette.Target
                };
                Outline(seats[me], bounds.center, new(bounds.size.x, bounds.size.z), true);
                hoveredPile = -1;
                return null;
            }
            if (!found || !hit.collider.TryGetComponent<Hit>(out var target))
            {
                if (!Zooming) hoveredPile = -1;
                ClearHover();
                return null;
            }
            if (target.spot == Spot.Pile) hoveredPile = target.index;
            else if (!Zooming) hoveredPile = -1;

            var size = ((BoxCollider)hit.collider).size;
            bool hasPlacement = old.chairs[me].selected != 0 || ((TopDown || old.mode == RuleMode.Free) && old.held >= 0);
            if (target.spot == Spot.Center && !hasPlacement)
                ClearHover();
            else if (target.spot == Spot.Center && (TopDown || old.mode == RuleMode.Free))
                hover.enabled = false; // Show translucent tile ghost instead of huge felt rectangle.
            else if (target.spot == Spot.Slot)
                Outline(target.transform, Vector3.back * .011f, new(.077f, .103f), false);
            else if (target.spot is Spot.RadioVolume or Spot.RadioTune)
                Outline(target.transform, Vector3.forward * .026f, new(.066f, .066f), false);
            else if (target.spot == Spot.RadioSkip)
                Outline(target.transform, Vector3.forward * .026f, new(.102f, .032f), false);
            else if (target.spot == Spot.DamaSquare)
                Outline(target.transform, Vector3.up * .75f, new(DamaTable.SqSize * .84f, DamaTable.SqSize * .84f), true);
            else
                Outline(target.transform, Vector3.up * (size.y * .5f + .003f), new(size.x, size.z), true);
            return target;
        }

        public void Pose(int s, Vector2 look, Vector3 aim)
        {
            people[s].Look = look;
            people[s].Aim = aim;
        }

        public void Tick(Snapshot v)
        {
            float dt = Time.unscaledDeltaTime;
            ambience?.Tick();
            Radio?.Tick();
            topDownBlend = Mathf.Lerp(topDownBlend, TopDown ? 1f : 0f, 1f - Mathf.Exp(-10f * dt));
            Cards?.Tick(topDownBlend);
            Dama?.Tick(dt);
            Casino?.Tick(dt, topDownBlend);
            Parlor?.Tick(dt, topDownBlend);
            Sport?.Tick(dt, topDownBlend);
            cemalDayi?.Tick(dt, v);

            // In Top-Down view, tilt our own Okey rack toward the camera so every tile face stays clearly visible & usable.
            if (!cardMode && !damaMode && racks[me])
            {
                var rPos = Vector3.Lerp(RackSeatedPos, RackTopDownPos, topDownBlend);
                var rRot = Quaternion.Slerp(RackSeatedRot, RackTopDownRot, topDownBlend);
                racks[me].localPosition = rPos;
                racks[me].localRotation = rRot;
                var myRow = tiles[me] ? tiles[me].Find("Sıralar") : null;
                if (myRow)
                {
                    myRow.localPosition = rPos;
                    myRow.localRotation = rRot;
                }
            }

            TickMotion(v, dt);
            for (int i = 0; i < seatCount && !sportMode; i++)
            {
                people[i].Tick(v.chairs[i]);
                bool shouldFan = Zooming && (hoveredPile == i || TopDown) && discardHolders[i].Count > 1;
                float prev = fanBlend[i];
                fanBlend[i] = Mathf.Lerp(fanBlend[i], shouldFan ? 1f : 0f, 1f - Mathf.Exp(-14f * dt));
                if (Mathf.Abs(fanBlend[i] - prev) > .0005f)
                {
                    for (int k = 0; k < discardHolders[i].Count; k++)
                    {
                        var h = discardHolders[i][k];
                        if (!h) continue;
                        h.localPosition = Vector3.Lerp(DiscardStackedPos(k), DiscardFannedPos(k), fanBlend[i]);
                        if (old != null && k < old.chairs[i].discards.Length)
                            h.localRotation = Quaternion.Euler(0, DiscardYaw(old.chairs[i].discards[k]) * (1f - fanBlend[i]), 0);
                    }
                }
            }
            PlaceFlights();
            SetCamera(lastLook);
        }

        // Pişti olayları: kart sesi, oyuncu kol uzanma/süpürme animasyonu ve bot bakışı.
        public void CardEvent(EventKind kind, int s, int value)
        {
            Cards?.Animate(kind, s, value);
            if (kind == EventKind.CardDeal && (uint)s < 4 && people[s] != null)
            {
                Attention(people[s].HeadWorld + Vector3.down * .45f, 2.2f);
                return;
            }
            if ((uint)s >= 4 || people[s] == null || kind is not (EventKind.CardPlayed or EventKind.CardCaptured or EventKind.CardPisti)) return;
            var p = people[s];
            Attention(room.TransformPoint(new Vector3(0, .82f, 0)), kind == EventKind.CardPisti ? 1.8f : 1.0f);
            if (kind == EventKind.CardPlayed)
            {
                p.Reach = seats[s].InverseTransformPoint(room.TransformPoint(new Vector3(0, .86f, 0)));
                p.Until = Time.time + .55f;
            }
            else
            {
                // Toplama / Pişti: önce ortaya uzan, sonra yığını kendi önüne doğru süpür.
                p.Reach = seats[s].InverseTransformPoint(room.TransformPoint(new Vector3(0, .85f, 0)));
                p.Until = Time.time + .85f;
                if (kind == EventKind.CardPisti)
                {
                    p.Cheer(.22f, 1.55f);
                    for (int i = 0; i < 4; i++)
                        if (i != s && people[i] != null && people[i].RootObject.gameObject.activeSelf &&
                            (old?.pisti == null || old.pisti.Side(i) != old.pisti.Side(s)))
                            people[i].Sigh(.35f, 1.15f);
                }
            }
        }

        public void Dispose()
        {
            Cards?.Dispose();
            Dama?.Dispose();
            Casino?.Dispose();
            Parlor?.Dispose();
            Sport?.Dispose();
            StopDeal();
            for (int i = 0; i < 4; i++) Tiles.ReleaseList(seatTilesPool[i]);
            Tiles.ReleaseList(centerTilesPool);
            Radio?.Dispose();
            tileAudio?.Dispose();
            Object.Destroy(room.gameObject);
        }
    }
}
