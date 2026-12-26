using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>
    /// Evin düzeni: evin kendi parçaları (eskisi de yenisi de) ortak birer tutamağa bağlanır, taşınınca oturma yeri,
    /// kapağı ve üstündekilerle birlikte gider. Alınan süs eşyası ve seçilen yüzeyler de buradan kurulur.
    /// </summary>
    internal sealed class HomeDecor : MonoBehaviour
    {
        // Parçanın gövdeleri: hangi eşyayla gelir (-1: evin eskisi), adı ve evdeki ilk yeri.
        static readonly (int piece, int goods, string name, float x, float z)[] Members =
        {
            (HomePieces.Tv, -1, "Masa", -5.54f, -2.2f), (HomePieces.Tv, CareerGoods.Tv, "Televizyon", -5.60f, -2.2f),
            (HomePieces.Sofa, -1, "Kanepe", -1.6f, -2.2f), (HomePieces.Sofa, CareerGoods.Sofa, "Kanepe", -1.6f, -2.2f),
            (HomePieces.Armchair, -1, "Berjer", -3.93f, -3.74f), (HomePieces.Armchair, CareerGoods.Sofa, "Berjer", -3.86f, -3.70f),
            (HomePieces.Coffee, -1, "Masa", -2.5f, -2.2f), (HomePieces.Coffee, CareerGoods.Sofa, "Sehpa", -2.5f, -2.2f),
            (HomePieces.FloorLamp, CareerGoods.Sofa, "Lambader", -1.42f, -3.82f), (HomePieces.Palm, CareerGoods.Sofa, "Salon bitkisi", -5.62f, -4.08f),
            (HomePieces.Carpet, -1, "Halı", -3.23f, -2.15f), (HomePieces.Carpet, CareerGoods.Rug, "Halı", -3.22f, -2.2f),
            (HomePieces.Books, -1, "Kitaplık", -5.14f, -.087f), (HomePieces.Stereo, CareerGoods.Stereo, "Müzik seti", .88f, -3.1f),
            (HomePieces.Dining, -1, "Masa", 3.42f, -2.96f), (HomePieces.Dining, -1, "Sandalye", 2.59f, -2.96f), (HomePieces.Dining, -1, "Sandalye", 4.28f, -2.99f),
            (HomePieces.Dining, CareerGoods.Kitchen, "Yemek masası", 3.42f, -2.86f), (HomePieces.Dining, CareerGoods.Kitchen, null, 4.28f, -2.86f),
            (HomePieces.Dining, CareerGoods.Kitchen, null, 3.42f, -2.18f), (HomePieces.Dining, CareerGoods.Kitchen, null, 2.56f, -2.86f),
            (HomePieces.Bed, -1, "Çift kişilik yatak", -3, 3.4f), (HomePieces.Bed, CareerGoods.Bed, "Yatak", -3, 3.42f),
            (HomePieces.LeftStand, CareerGoods.Bed, "Komodin", -4.20f, 4.12f), (HomePieces.RightStand, CareerGoods.Bed, "Komodin", -1.80f, 4.12f), (HomePieces.RightStand, -1, "Masa", -1.79f, 3.93f),
            (HomePieces.Dresser, -1, "Şifonyer", -.37f, 3.57f), (HomePieces.Dresser, CareerGoods.Watch, "Saat kutusu", -.40f, 3.36f),
            (HomePieces.BigWardrobe, -1, "Gardırop", -5.6f, 2.61f), (HomePieces.SmallWardrobe, -1, "Gardırop", 5.59f, 2.14f),
            (HomePieces.IronBed, -1, "Karyola", 4.76f, 3.82f),
            (HomePieces.Desk, -1, "Masa", 2.59f, 4), (HomePieces.Desk, CareerGoods.Computer, "Bilgisayar", 2.59f, 4),
            (HomePieces.Chair, -1, "Sandalye", 2.84f, 3.13f)
        };

        // Eşya konunca altından toplanan yer çöpleri.
        static readonly string[] Litter = { "Salon dağınıklığı", "Yatak odası dağınıklığı", "Mutfak dağınıklığı", "Koliler" };

        HouseLayout layout;
        Transform home, goods, leaning;
        readonly Dictionary<int, DecorBody> pieces = new();
        readonly List<(Transform part, int goods, bool when)> shown = new();
        readonly List<Transform> drapes = new(), rags = new();
        internal readonly List<DecorBody> Bodies = new();
        static CareerState S => CareerMode.HomeState;

        internal static HomeDecor Create(Transform goods, HouseLayout layout)
        {
            var d = goods.gameObject.AddComponent<HomeDecor>();
            d.goods = goods;
            d.layout = layout;
            d.home = HouseMode.Root;
            for (int k = 0; k < HomePieces.All.Length; k++)
            {
                var anchor = Root(goods, "Yer: " + HomePieces.All[k].Good.Name);
                d.pieces[k] = DecorBody.Wrap(anchor, HomePieces.Default(k));
                // Tutamak hemen yerine konur: kayıttaki koltuk takımı, televizyonun yerine bakarak kurulur.
                Put(d.pieces[k]);
            }
            d.Gather(d.home, -1);
            d.leaning = d.home.Find("Dayalı kapı");
            // Koltuğun üstündeki çamaşır koltukla gider.
            var mess = d.home.Find(Litter[0]);
            foreach (Transform t in mess)
                if (t.name == "Çamaşır" && Near(t, -1.72f, -2.17f)) { d.Attach(HomePieces.Sofa, t); d.shown.Add((t, CareerGoods.Sofa, false)); break; }
            foreach (var (window, _) in layout.Windows) if (window.Find("Eski perde") is { } old) d.rags.Add(old);
            return d;
        }

        static bool Near(Transform t, float x, float z) => Mathf.Abs(t.localPosition.x - x) < .1f && Mathf.Abs(t.localPosition.z - z) < .1f;

        static List<Transform> Find(Transform parent, int goods, List<int> of = null)
        {
            var found = new List<Transform>();
            foreach (var m in Members)
            {
                if (m.goods != goods) continue;
                foreach (Transform t in parent)
                {
                    if (m.name != null && t.name != m.name || !Near(t, m.x, m.z) || found.Contains(t)) continue;
                    found.Add(t);
                    of?.Add(m.piece);
                    break;
                }
            }
            return found;
        }

        /// <summary>Yeni kurulan eşyanın taşınabilir parçaları ve perdeleri: bunlar tek örgüye katılmaz.</summary>
        internal static Transform[] Loose(Transform built, int id)
        {
            var list = Find(built, id);
            if (id == CareerGoods.Rug) foreach (Transform t in built) if (t.name == "Perde") list.Add(t);
            return list.ToArray();
        }

        /// <summary>Parçaları ilk yerlerindeyken tutamaklarına bağlar.</summary>
        internal void Gather(Transform parent, int id)
        {
            var of = new List<int>();
            var parts = Find(parent, id, of);
            for (int i = 0; i < parts.Count; i++)
            {
                Attach(of[i], parts[i]);
                if (id >= 0) shown.Add((parts[i], id, true));
            }
            if (id == CareerGoods.Rug) foreach (Transform t in parent) if (t.name == "Perde") drapes.Add(t);
        }

        void Attach(int piece, Transform part)
        {
            var anchor = pieces[piece].transform;
            var (at, turn) = (anchor.localPosition, anchor.localRotation);
            var p = HomePieces.All[piece];
            anchor.localPosition = new(p.X, 0, p.Z);
            anchor.localRotation = Quaternion.Euler(0, p.Yaw, 0);
            part.SetParent(anchor, true);
            anchor.localPosition = at;
            anchor.localRotation = turn;
        }

        /// <summary>Evin ilk düzenindeki bir noktanın, parça taşındıktan sonraki yeri.</summary>
        internal Vector3 Carry(int piece, Vector3 at)
        {
            var p = HomePieces.All[piece];
            var t = pieces[piece].transform;
            return t.localPosition + t.localRotation * (Quaternion.Euler(0, -p.Yaw, 0) * (at - new Vector3(p.X, 0, p.Z)));
        }
        internal bool Moved(int piece) => CareerState.Moved(pieces[piece].Item);
        internal Transform Anchor(int piece) => pieces[piece].transform;

        // ---------- Evi kayda eşitlemek ----------

        /// <summary>Parçaları ve alınan eşyayı kayıttaki yerlerine koyar.</summary>
        internal void Refresh()
        {
            var d = S.SyncHome();
            var gone = new List<DecorBody>();
            foreach (var b in Bodies) if (!HomePieces.Is(b.Item.id) && !d.items.Contains(b.Item)) gone.Add(b);
            foreach (var b in gone) Remove(b);
            Bodies.RemoveAll(b => HomePieces.Is(b.Item.id));
            foreach (var (part, id, when) in shown) if (part) part.gameObject.SetActive(S.Owns(id) == when);
            for (int k = 0; k < pieces.Count; k++)
            {
                var item = d.items.Find(i => i.id == HomePieces.First + k);
                pieces[k].gameObject.SetActive(item != null);
                if (item == null) continue;
                pieces[k].Hand(item);
                Put(pieces[k]);
                Bodies.Add(pieces[k]);
            }
            foreach (var i in d.items) if (!HomePieces.Is(i.id) && !Bodies.Exists(b => b.Item == i)) Add(i);
            foreach (DecorFace f in HomeSite.Skins)
            {
                int k = (int)f, style = d.style[k];
                if ((faces[k]?.Style ?? 0) != style) Build(f);
            }
            Drapes();
            Tidy();
        }

        internal static void Put(DecorBody body)
        {
            var i = body.Item;
            body.transform.localPosition = new(i.x, i.y, i.z);
            body.transform.localRotation = Quaternion.Euler(0, i.yaw, 0);
        }

        internal DecorBody Add(DecorItem item)
        {
            var body = DecorBody.Make(goods, item);
            Put(body);
            Bodies.Add(body);
            BackRoom.Current.Serve(body);
            return body;
        }

        internal void Remove(DecorBody body)
        {
            Bodies.Remove(body);
            Destroy(body.gameObject);
        }

        // Konan eşyanın altında kalan çöp toplanmış sayılır.
        internal void Tidy()
        {
            foreach (string name in Litter)
            {
                var g = home.Find(name);
                if (!g) continue;
                foreach (Transform t in g)
                {
                    var at = new Vector2(t.localPosition.x, t.localPosition.z);
                    bool under = false;
                    foreach (var b in Bodies) under |= Fresh(b.Item) && Over(b.Item, at, .16f);
                    t.gameObject.SetActive(!under);
                }
            }
            // Duvara dayalı sökük kapı: önüne eşya konunca ya da oraya bir şey asılınca kaldırılır.
            if (!leaning) return;
            bool taken = S.Owns(CareerGoods.Sofa);
            foreach (var b in Bodies)
            {
                var i = b.Item;
                if (DecorShop.Of(i.id).Mount == DecorMount.Wall) taken |= i.x is > .9f and < 1.2f && Mathf.Abs(i.z + 2.42f) < .43f + DecorShop.Of(i.id).Wide / 2;
                else if (Fresh(i)) for (int k = -1; k <= 1; k++) taken |= Over(i, new Vector2(.95f, -2.42f + k * .4f), .12f);
            }
            leaning.gameObject.SetActive(!taken);
        }

        // Evin ilk düzeninde olmayan eşya: alınmış ya da yeri değişmiş.
        static bool Fresh(DecorItem i) => DecorShop.Of(i.id).Mount == DecorMount.Floor && (!HomePieces.Is(i.id) || CareerState.Moved(i));

        static bool Over(DecorItem i, Vector2 at, float margin)
        {
            var g = DecorShop.Of(i.id);
            var p = Quaternion.Euler(0, -i.yaw, 0) * new Vector3(at.x - i.x, 0, at.y - i.z);
            return Mathf.Abs(p.x) < g.Wide / 2 + margin && Mathf.Abs(p.z) < g.Deep / 2 + margin;
        }

        /// <summary>Evcil hayvanların yolu: iki nokta arasına eşya konmuş mu?</summary>
        internal bool Open(Vector2 a, Vector2 b)
        {
            int n = Mathf.CeilToInt((b - a).magnitude / .12f);
            foreach (var body in Bodies)
            {
                if (!Fresh(body.Item)) continue;
                for (int i = 0; i <= n; i++) if (Over(body.Item, Vector2.Lerp(a, b, (float)i / Mathf.Max(1, n)), .14f)) return false;
            }
            return true;
        }

        /// <summary>Oturulan yerden televizyonun camı; başka odadaysa ya da arkada kalıyorsa boş.</summary>
        internal static Vector3? Watch(Vector3 eye, Vector3 forward, Vector3 screen)
        {
            var to = screen - eye;
            return to.magnitude < 6.5f && Vector3.Angle(new Vector3(forward.x, 0, forward.z), new Vector3(to.x, 0, to.z)) < 62 ? to : null;
        }

        // ---------- Yüzeyler ----------

        sealed class Skin { public Transform Root; public int Style; public readonly List<(Dye dye, int channel)> Paints = new(); }
        readonly Skin[] faces = new Skin[DecorShop.FaceCount];

        const float High = 2.69f, Off = .006f;

        // Odaların görünen duvar yüzleri: pencere ve kapı boşluklarıyla.
        static List<DecorSkin.Plane> Planes()
        {
            var list = new List<DecorSkin.Plane>();
            foreach (var r in HomePieces.Rooms)
                foreach (bool x in new[] { true, false })
                    foreach (int n in new[] { 1, -1 })
                    {
                        float at = x ? n > 0 ? r.Z0 : r.Z1 : n > 0 ? r.X0 : r.X1, from = x ? r.X0 : r.Z0, to = x ? r.X1 : r.Z1;
                        var holes = new List<(float, float, float, float)>();
                        foreach (var d in HomePieces.Doorways)
                        {
                            float mid = x ? (d.Z0 + d.Z1) / 2 : (d.X0 + d.X1) / 2, a = x ? d.X0 : d.Z0, b = x ? d.X1 : d.Z1;
                            bool across = (x ? d.Z1 - d.Z0 : d.X1 - d.X0) < .2f;
                            if (across && Mathf.Abs(mid - at) < .1f && b > from && a < to) holes.Add((a, b, 0, 2.1f));
                        }
                        if (x) foreach (var (side, wx, wide) in HomePieces.Windows) if (side == -n && Mathf.Abs(at) > 4 && wx > from && wx < to) holes.Add((wx - wide / 2, wx + wide / 2, .9f, 2.2f));
                        if (!x && (n > 0 ? at < -5 : at > 5) && r.Z0 is > .3f and < .4f) holes.Add((.4f, 1.4f, 0, 2.1f)); // dış kapı, arka odanın kapısı
                        list.Add(new DecorSkin.Plane { AlongX = x, At = at + n * Off, From = from, To = to, N = n, Y0 = 0, Y1 = High, Holes = holes.ToArray() });
                    }
            return list;
        }

        internal void Build(DecorFace which)
        {
            var d = S.Home;
            int k = (int)which, style = d.style[k];
            if (faces[k] is { } old)
            {
                Destroy(old.Root.gameObject);
                foreach (var (dye, _) in old.Paints) dye.Free();
            }
            faces[k] = null;
            if (which == DecorFace.Floor) foreach (var g in layout.Grounds) g.enabled = style == 0;
            if (style > 0)
            {
                var f = faces[k] = new Skin { Root = Root(goods, DecorShop.FaceNames[k]), Style = style };
                Material Paint(string pattern, int channel, float smooth = -1, float metal = 0)
                {
                    int a = DecorShop.HueOf(d, which), b = Mathf.Max(0, DecorShop.Hue2Of(d, which));
                    var dye = new Dye(pattern, OwnShop.First(channel, a, b), OwnShop.Second(channel, a, b), smooth, metal);
                    f.Paints.Add((dye, channel));
                    return dye.M;
                }
                switch (which)
                {
                    case DecorFace.Floor:
                        var (name, tile) = OwnShop.Floors[style];
                        PlaceKit.Floor(f.Root, -6, 6, -4.5f, 4.5f, 0, .02f, Paint(name, 0), tile, "Zemin");
                        foreach (var c in f.Root.GetComponentsInChildren<Collider>()) c.enabled = false; // eski döşemeninki yeter
                        break;
                    case DecorFace.Wall:
                        DecorSkin.Walls(f.Root, style, Planes(), (p, c, s) => Paint(p, c, s));
                        break;
                    case DecorFace.Ceiling: Ceiling(f.Root, style, Paint); break;
                    case DecorFace.Curtain:
                        var cloth = Paint(style == 5 ? "ahşap" : "kumaş", 1, style == 3 ? .22f : -1);
                        for (int i = 0; i < HomePieces.Windows.Length; i++)
                        {
                            var (side, x, wide) = HomePieces.Windows[i];
                            // Perde kodu duvarın iç yüzünü Inner'da, odayı −z yönünde bekler.
                            var w = Group(f.Root, "Pencere", new(x, 0, side * 4.44f - side * OwnShop.Inner), side < 0 ? 180 : 0);
                            // Kanatlar kaloriferin, tezgâhın, yatak başlığının ve masanın üstünde biter.
                            float down = new[] { .74f, .92f, 1.08f, .80f }[i];
                            OwnShop.Curtain(w, style, cloth, -wide / 2, wide / 2, .9f, 2.2f, down);
                        }
                        break;
                }
                foreach (var c in f.Root.GetComponentsInChildren<Collider>()) c.enabled = false;
                PlaceKit.Weld(f.Root, 4);
            }
            if (which == DecorFace.Curtain) Drapes();
        }

        static void Ceiling(Transform g, int style, System.Func<string, int, float, float, Material> paint)
        {
            var (name, tile) = style switch { 3 => ("teneke", 2.4f), 4 => ("lambri", .84f), _ => ("sıva", 2.6f) };
            var m = paint(name, 1, style == 4 ? .74f : -1, style == 3 ? .25f : 0);
            const float Y = High - .004f;
            foreach (var r in HomePieces.Rooms)
            {
                PlaceKit.Floor(g, r.X0, r.X1, r.Z0, r.Z1, Y + .02f, .02f, m, tile, "Tavan");
                if (style != 1 || r.Z1 - r.Z0 < 2) continue;
                var beam = paint("ahşap", 2, -1, 0);
                for (float z = r.Z1 - .55f; z > r.Z0 + .2f; z -= 1.12f)
                    StreetKit.Piece(g, new(r.X0, Y - .13f, z - .065f), new(r.X1, Y + .002f, z + .065f), beam, 1.4f, false, "Kiriş");
            }
            if (style != 2) return;
            foreach (var w in Planes())
            {
                var full = w;
                full.Holes = System.Array.Empty<(float, float, float, float)>();
                DecorSkin.Band(g, full, High - .13f, High, m, 1, .03f, "Pervaz");
                DecorSkin.Band(g, full, High - .09f, High, m, 1, .06f, "Pervaz");
                DecorSkin.Band(g, full, High - .04f, High, m, 1, .10f, "Pervaz");
            }
        }

        internal void Recolor(DecorFace which)
        {
            if (faces[(int)which] is not { } f) return;
            int a = DecorShop.HueOf(S.Home, which), b = Mathf.Max(0, DecorShop.Hue2Of(S.Home, which));
            foreach (var (dye, channel) in f.Paints) dye.Set(OwnShop.First(channel, a, b), OwnShop.Second(channel, a, b));
        }

        // Seçilen perde takılıyken evdeki perdeler (eskisi de yenisi de) kalkar.
        void Drapes()
        {
            bool mine = S.Home.style[(int)DecorFace.Curtain] > 0, own = S.Owns(CareerGoods.Rug);
            foreach (var t in rags) if (t) t.gameObject.SetActive(!mine && !own);
            foreach (var t in drapes) if (t) t.gameObject.SetActive(!mine && own);
        }

        void OnDestroy() { foreach (var f in faces) if (f != null) foreach (var (dye, _) in f.Paints) dye.Free(); }

        // ---------- Düzenleme ----------

        internal static bool Inside(Vector3 p) => Mathf.Abs(p.x) < 5.98f && Mathf.Abs(p.z) < 4.48f && p.y is > -.3f and < 2.6f || BackRoom.Holds(p);

        /// <summary>Düzenleme bitti: çöpler toplanır, eşyanın içinde kalan oyuncu boş yere çekilir.</summary>
        internal void Arranged()
        {
            Tidy();
            foreach (var pet in goods.GetComponentsInChildren<HomePet>()) pet.Rearranged();
            var eye = HouseMode.Eye.transform;
            var me = home.InverseTransformPoint(eye.position);
            var at = new Vector2(me.x, me.z);
            bool Clear(Vector2 p)
            {
                bool room = false;
                foreach (var r in HomePieces.Rooms) room |= p.x > r.X0 + .3f && p.x < r.X1 - .3f && p.y > r.Z0 + .3f && p.y < r.Z1 - .3f;
                var far = HomePieces.Back;
                room |= p.x > far.X0 + .3f && p.x < far.X1 - 1.2f && p.y > far.Z0 + .3f && p.y < far.Z1 - .3f;
                foreach (var b in Bodies) if (DecorShop.Of(b.Item.id).Mount == DecorMount.Floor && Over(b.Item, p, .28f)) return false;
                return room;
            }
            if (Clear(at)) return;
            bool stuck = false;
            foreach (var b in Bodies) stuck |= DecorShop.Of(b.Item.id).Mount == DecorMount.Floor && Over(b.Item, at, .12f);
            if (!stuck) return;
            for (float far = .3f; far < 6; far += .3f)
                for (int i = 0; i < 16; i++)
                {
                    var p = at + far * new Vector2(Mathf.Cos(i * Mathf.PI / 8), Mathf.Sin(i * Mathf.PI / 8));
                    if (!Clear(p)) continue;
                    HouseMode.Walker.TeleportView(home.TransformPoint(new(p.x, 1.62f, p.y)), eye.eulerAngles);
                    return;
                }
        }
    }

    internal sealed class HomeSite : DecorSite
    {
        internal static readonly DecorFace[] Skins = { DecorFace.Floor, DecorFace.Wall, DecorFace.Ceiling, DecorFace.Curtain };
        readonly HomeDecor home;
        internal HomeSite(HomeDecor home) => this.home = home;
        static CareerState S => CareerMode.HomeState;
        internal override string Title => "Evin";
        internal override Transform Root => home.transform;
        internal override DecorPlan Plan => HomePieces.Plan;
        internal override DecorData Data => S.Home;
        internal override List<DecorBody> Bodies => home.Bodies;
        internal override float Storey => 2.7f;
        internal override float Cut => 2.3f;
        internal override DecorFace[] Faces => Skins;
        internal override string First(DecorFace face) => "İlk hâli";
        // Arka oda aynı yüksekliktedir ama ayrı bakılır: büyük masalar yalnız oraya konur.
        internal override IReadOnlyList<int> Levels { get; } = new[] { 0, HomePieces.BackRoom };
        internal override string LevelName(int level) => level == 0 ? "Ev" : "Arka oda";
        internal override float Height(int level) => 0;
        internal override int Standing(float y) => BackRoom.Holds(HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position)) ? HomePieces.BackRoom : 0;
        internal override IReadOnlyList<Rect> Rooms(int level)
        {
            var list = new List<Rect>();
            if (level == HomePieces.BackRoom)
            {
                var b = HomePieces.Back;
                list.Add(Rect.MinMaxRect(b.X0, b.Z0, b.X1, b.Z1));
                return list;
            }
            foreach (var r in HomePieces.Rooms) list.Add(Rect.MinMaxRect(r.X0, r.Z0, r.X1, r.Z1));
            foreach (var r in HomePieces.Doorways) list.Add(Rect.MinMaxRect(r.X0 - .001f, r.Z0 - .001f, r.X1 + .001f, r.Z1 + .001f));
            return list;
        }
        internal override string Bars(DecorFace face, int style) =>
            face == DecorFace.Wall && style > 0 && !S.Owns(CareerGoods.Walls) ? "Önce katalogdan duvarları sıvat, rutubet geçsin." : null;
        internal override int Cost(int price) => S.Haggled(price);
        internal override bool CanBuy(int id, out string reason) => S.CanBuyHome(id, out reason);
        internal override bool Buy(DecorItem item, out string reason) => S.BuyHome(item, out reason);
        internal override bool Sell(DecorItem item, out string reason) => S.SellHome(item, out reason);
        internal override bool BuyFace(DecorFace face, int style, out string reason) => S.BuyHomeFace(face, style, out reason);
        internal override DecorBody Add(DecorItem item) => home.Add(item);
        internal override void Remove(DecorBody body) => home.Remove(body);
        internal override void Build(DecorFace face) => home.Build(face);
        internal override void Recolor(DecorFace face) => home.Recolor(face);
        internal override void Finish() => home.Arranged();
    }
}
