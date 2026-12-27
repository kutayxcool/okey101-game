using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Koridorun ucundaki arka oda: oyun masaları buraya kurulur, eğlencesine oynanır. Satın alınan evlerin arka oda kapısı da
    /// aynı odaya açılır; oradan gelen oyuncuya odanın kapısı geldiği eve döner.
    /// </summary>
    internal sealed class BackRoom : MonoBehaviour
    {
        /// <summary>Batı duvarının iç yüzü (ev kökünün x'i), odanın eni ve dart atış çizgisinin eşyanın ortasına uzaklığı.</summary>
        internal const float X = 6.18f, Wide = 7.8f, ThrowLine = -.87f;
        const string Live = "Oyun yeri";        // masada oynanırken gizlenen parça; adı taşımayan parça yerinde kalır
        static readonly Vector3 Inside = new(X + 1, 0, .9f);

        internal static BackRoom Current { get; private set; }
        internal static bool Holds(Vector3 p) => p.x > 6.1f && p.x < X + Wide + .05f && Mathf.Abs(p.z) < 4.55f && p.y is > -.6f and < 2.7f;

        // ---------- Oda ----------

        internal static void Build(Transform root, HouseLayout d)
        {
            var kit = BackRoomKit.Build(root);
            kit.Root.localPosition = new(X, 0, 0);
            kit.Root.localScale = new(1, 1, .985f); // dış yüzü dairenin sıvasıyla aynı hizada kalır
            var room = Current = kit.Root.gameObject.AddComponent<BackRoom>();
            Solid(root, new(6.09f, -.01f, .9f), new(.3f, .022f, 1), 0x6e5a46); // eşik
            foreach (var bench in kit.Benches) BackRoomKit.Bench(bench, 1.5f);
            room.benches = kit.Benches;

            // Kapı kolu kodu kanadı menteşenin yerel −X'inde bekler.
            var frame = Group(kit.Root, "Arka oda kapısı", kit.Door.localPosition, 90);
            var hinge = room.hinge = Root(frame, "Menteşe");
            kit.Door.SetParent(hinge, true);
            d.RoomDoors.Add(hinge);
            d.RoomDoorOpenAngles.Add(96);
            foreach (var seat in kit.Seats)
            {
                var hit = seat.gameObject.AddComponent<BoxCollider>();
                hit.isTrigger = true;
                hit.center = new(0, -.45f, .05f);
                hit.size = new(.6f, .6f, .75f);
                d.Seats.Add(HouseFurniture.SpotAt(seat, seat.position, seat.position + new Vector3(4, -.5f, -2)));
            }
            PlaceKit.Weld(kit.Root, 4.4f, hinge);
            PlaceKit.Weld(kit.Door, 0);
            d.Shots.Add(("arka_oda_kapidan", new(X + .55f, 1.62f, 1.1f), new(9, 118, 0)));
            d.Shots.Add(("arka_oda_kose", new(X + 7.1f, 1.7f, -4.1f), new(10, 312, 0)));
        }

        Transform hinge;
        List<Transform> benches;
        CareerRunner runner;
        HomeDecor decor;

        internal void Init(CareerRunner owner, HomeDecor home)
        {
            (runner, decor) = (owner, home);
            for (int i = 0; i < 3; i++) GrowCorner.Bench(benches[i], 1 + i * 3, owner);
            PackingBench(benches[3]);
            var act = hinge.GetComponent<HouseInteractable>();
            var (swing, say) = (act.Use, act.DynamicPrompt);
            act.Use = () => { if (Away) Leave(); else swing(); };
            act.DynamicPrompt = () => Away ? $"Eve dön: {CareerState.Homes[(int)from].Name}" : say();
            close = () => { if (Mathf.Abs(Mathf.DeltaAngle(0, hinge.localEulerAngles.y)) > 1) swing(); };
        }
        System.Action close;

        // Dördüncü tezgâh: terazi, boş kaplar ve bahçe defteri. İş üstündeki eşya kalkınca aynı yere kurulur.
        void PackingBench(Transform bench)
        {
            var g = Root(bench, "Paketleme tezgâhı", new(0, .9f, 0));
            g.localRotation = Quaternion.Euler(0, 180, 0);
            GrowKit.Scale(g, out _, out _).localPosition = new(-.42f, 0, -.04f);
            for (int i = 0; i < 3; i++) GrowKit.Pack(g, 1, new[] { 0x8d9549, 0xbb7241, 0x55728d }[i], 1, out _).localPosition = new(.24f + i * .15f, 0, -.16f);
            for (int i = 0; i < 2; i++) GrowKit.Pack(g, 2, i == 0 ? 0xc49462 : 0x267d78, 1, out _).localPosition = new(.30f + i * .20f, 0, .08f);
            var book = Root(g, "Bahçe defteri", new(-.02f, .012f, .10f));
            book.localRotation = Quaternion.Euler(0, 12, 0);
            PlaceKit.Soft(book, Vector3.zero, new(.24f, .024f, .32f), .006f, PlaceKit.Finish(0x9a3a2a, .3f));
            PlaceKit.Soft(book, new(.004f, .004f, 0), new(.228f, .024f, .306f), .004f, PlaceKit.Finish(0xf6ecd2, .1f));
            Box(book, new(0, .0165f, 0), new(.15f, .001f, .05f), 0x267d78);
            // Terazi yazısı gibi her parça oyuncuya (yerel +Z) bakar.
            foreach (Transform t in g) if (t != book) t.localRotation = Quaternion.Euler(0, 180, 0);
            var hit = Root(g, "Paketle", new(0, .16f, .02f));
            var box = hit.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new(1.4f, .5f, .66f);
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Bahçe defteri ve paketleme";
            act.Use = () => { (HandWork.Surface, HandWork.Clear) = (g, true); runner.Ui.GardenPage(null); };
        }

        // ---------- Öbür evlerin kapısı ----------

        HomeKind from;                          // Flat: odaya eski dairenin koridorundan girildi
        Vector3 back;
        float backYaw;
        CareerPlace backPlace;
        internal bool Away => from != HomeKind.Flat;

        /// <summary>Satın alınan evin arka oda kapısından geçer.</summary>
        internal void Come(HomeKind kind, Vector3 door, float yaw)
        {
            if (!runner || runner.Busy) return;
            (from, back, backYaw, backPlace) = (kind, door, yaw, CareerMode.State.Place);
            close();
            runner.Pass(CareerPlace.Home, Inside, 90);
        }

        void Leave()
        {
            if (runner.Busy) return;
            runner.Pass(backPlace, back, backYaw);
            from = HomeKind.Flat;
        }

        void Update()
        {
            // Oda başka yoldan bırakıldıysa (H tuşu, sabah) kapı yine koridora açılır.
            if (Away && !runner.Busy && !CareerMode.AtTable && !Holds(HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position))) from = HomeKind.Flat;
        }

        // ---------- Oyun masaları ----------

        int index = -1;
        CareerTable table;
        DecorBody seat;
        readonly List<GameObject> hidden = new();

        static (Vector3 at, float yaw) Spot(DecorBody body)
        {
            var turn = Quaternion.Inverse(HouseMode.Root.rotation) * body.transform.rotation;
            var at = HouseMode.Root.InverseTransformPoint(body.transform.position);
            return (body.Item.id == DecorShop.Dartboard ? at + turn * new Vector3(0, 0, ThrowLine) : at, turn.eulerAngles.y);
        }

        /// <summary>Eve konan her oyun masasında arkadaşlarla ya da bilgisayara karşı eğlencesine oynanır.</summary>
        internal void Serve(DecorBody body)
        {
            int only = DecorShop.GameOf(body.Item.id);
            if (only < -1) return;
            var good = DecorShop.Of(body.Item.id);
            bool dart = body.Item.id == DecorShop.Dartboard;
            var hit = Root(body.transform, "Oyun kur", dart ? new(0, 1.55f, 1.35f) : new(0, .9f, 0)).gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = dart ? new(1.1f, 1.5f, .4f) : new(good.Wide * .62f, .4f, good.Deep * .58f);
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            string label = only < 0 ? "Oyun kur" : RoomRules.GameNames[only] + " oyna";
            act.Available = () => runner && !DecorEditor.Current;
            act.DynamicPrompt = () => TownLife.On && TownLife.Current.At(CareerPlace.Home, Spot(body).at) is { } open
                ? $"{TownLife.Current.NameOf(open.owner)} seni {RoomRules.GameNames[open.game]} masasına bekliyor" : label;
            act.Use = () =>
            {
                if (runner.Busy) return;
                Put(body, Mathf.Max(only, RoomRules.Okey), 0, Spot(body));
                if (only < 0) runner.Ui.FunGames(index); else runner.Ui.FunPanel(index, only);
            };
        }

        void Put(DecorBody body, int game, int variant, (Vector3 at, float yaw) spot)
        {
            if (index < 0) index = runner.Place(table = new CareerTable { Venue = CareerVenue.Ev, Spot = Root(transform, "Evdeki masa"), Clear = Clear });
            seat = body;
            (table.Game, table.Variant, table.At, table.Yaw) = (game, variant, spot.at, spot.yaw);
        }

        /// <summary>Arkadaşın evde kurduğu masa: aynı yerdeki eşya bulunur; mutfak masası için -1.</summary>
        internal int Guest(TownTable t)
        {
            DecorBody found = null;
            float best = .3f;
            foreach (var body in decor.Bodies)
                if (DecorShop.GameOf(body.Item.id) > -2 && (Spot(body).at - t.at).sqrMagnitude is var far && far < best) (best, found) = (far, body);
            if (!found) return -1;
            Put(found, t.game, t.variant, (t.at, t.yaw));
            return index;
        }

        // Oynanan masa kurulurken yerindeki eşya çekilir; odalardaki masada dibindeki eşya da.
        void Clear(bool seated)
        {
            foreach (var g in hidden) if (g) g.SetActive(true);
            hidden.Clear();
            if (!seated || !seat) return;
            void Hide(GameObject g) { if (g.activeSelf) { hidden.Add(g); g.SetActive(false); } }
            Hide(seat.transform.Find(Live) is { } part ? part.gameObject : seat.gameObject);
            if (Holds(table.At)) return;
            foreach (var body in decor.Bodies)
            {
                var off = HouseMode.Root.InverseTransformPoint(body.transform.position) - table.At;
                if (Mathf.Abs(off.y) < 1.2f && new Vector2(off.x, off.z).magnitude < 1.95f) Hide(body.gameObject);
            }
        }

        /// <summary>Dart köşesinin oynanırken gizlenen parçası.</summary>
        internal static Transform Station(Transform g) => Root(g, Live, new(0, 0, ThrowLine));
    }
}
