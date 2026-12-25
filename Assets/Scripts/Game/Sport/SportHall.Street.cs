using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Salonun mahalledeki yeri: batı sırasında, boş arsanın bitişiğindeki üç katlı binanın zemini.
    internal static partial class SportHall
    {
        static readonly Vector3 Lot = new(-17f - HalfZ - .2f, .12f, -22.5f); // mahallenin uzayında
        const float Turn = 90;
        internal static readonly Vector3 Center = StreetBuilder.Offset + Lot;  // evin uzayında
        static Hall street;

        /// <summary>Ev uzayındaki nokta salonun içinde mi?</summary>
        internal static bool Holds(Vector3 p)
        {
            var k = Quaternion.Euler(0, -Turn, 0) * (p - Center);
            return Mathf.Abs(k.x) < HalfX && Mathf.Abs(k.z) < HalfZ && k.y > -.5f && k.y < Height + .3f;
        }

        internal static void InStreet(Transform world, Transform statik, HouseLayout d)
        {
            var home = Group(world, "Bilardo Salonu", Lot, Turn);
            street = Build(home);
            for (int i = 0; i < Spots.Length; i++)
            {
                // Masaya ya da tahtaya bakınca oturma sorusu çıkar; gövde yürüyeni durdurur.
                var hit = street.Stations[i].gameObject.AddComponent<BoxCollider>();
                if (Spots[i].game == RoomRules.Bilardo)
                {
                    var spec = Spots[i].variant == 1 ? Core.Sport.PoolSpec.Carom : Core.Sport.PoolSpec.Eight;
                    var size = SportKit.Out(spec) * 2;
                    hit.size = new(size.x, SportKit.Height + .06f, size.z);
                    hit.center = new(0, hit.size.y / 2, 0);
                }
                else
                {
                    hit.size = new(1.1f, 1.1f, .12f);
                    hit.center = new(0, SportKit.BoardHeight, SportKit.Oche - .04f);
                }
            }
            Front(statik, home, d);
        }

        internal static void AddTables(CareerRunner runner)
        {
            for (int i = 0; i < Spots.Length; i++)
            {
                int spot = i;
                runner.Add(new CareerTable
                {
                    Game = Spots[i].game, Variant = Spots[i].game == RoomRules.Dart ? i - 2 : Spots[i].variant,
                    Venue = CareerVenue.Salon, Spot = street.Stations[i],
                    At = Center + Quaternion.Euler(0, Turn, 0) * P(Spots[i].at.x, 0, Spots[i].at.y), Yaw = Turn + Spots[i].yaw,
                    Clear = seated => street.Stations[spot].gameObject.SetActive(!seated)
                });
            }
            var hall = street.Root;
            HouseInteractable Touch(string name, Vector3 at, Vector3 size, System.Func<string> prompt, System.Action use)
            {
                var t = Root(hall, name, at);
                var box = t.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = size;
                var it = t.gameObject.AddComponent<HouseInteractable>();
                it.DynamicPrompt = prompt;
                it.Use = () => { if (!runner.Busy) use(); };
                return it;
            }
            // Bar: tezgâhın üstündeki boşluk barmene seslenir.
            Touch("Bar", P(2.85f, 1.45f, -2.86f), P(2.9f, .70f, .30f), () => CareerMode.State.IsOpen(CareerVenue.Salon) ? "Bardan bir şey al" : "Bar kapalı",
                () =>
                {
                    if (!CareerMode.State.IsOpen(CareerVenue.Salon)) return;
                    var barman = street.People ? street.People.Barman : null;
                    if (barman != null) barman.Talking = true;
                    runner.Ui.CounterPage("Salonun Barı", "Ne alırsın? Biran soğuk, tostun sıcak.", Dishes.Bar);
                });
            Touch("Müzik dolabı", P(-4.43f, .95f, -4.54f), P(.95f, 1.5f, .34f), () => Jukebox.Song < 0 ? "Müzik dolabından parça seç" : $"Müzik dolabı: {Jukebox.Songs[Jukebox.Song].name}", runner.Ui.JukeboxPage).transform.localRotation = Quaternion.Euler(0, 22, 0);
            OpenBoard.Create(hall, runner);
        }

        // Sokak cephesi: sıva, kapı, neon tabela, vitrin yazıları.
        static void Front(Transform statik, Transform home, HouseLayout d)
        {
            const float T = .2f, H = Height;
            float f = HalfZ + T;
            var k = Group(statik, "Bilardo Salonu cephesi", Lot, Turn);
            var skin = Plaster(0xd7c7b0);
            Building(k, "Salon binası", P(0, -.12f, f + .1f), 0, 11, 11.2f, 3, 0xd7c7b0, new System.Random(808), Ground.Skip, H + .24f, false);
            // Kapı ve pencere boşlukları açık kalacak biçimde dış sıva.
            void Skin(float a, float b, float y0, float y1) => Slab(k, P((a + b) / 2, (y0 + y1) / 2, f + .05f), P(b - a, y1 - y0, .10f), skin, 3, true, "Dış sıva");
            float e = 5.5f, top = H + .12f;
            Skin(-e, Windows[0].a, -.12f, top);
            Skin(Windows[0].b, Windows[1].a, -.12f, top);
            Skin(Windows[1].b, DoorA, -.12f, top);
            Skin(DoorB, e, -.12f, top);
            foreach (var (a, b) in Windows) { Skin(a, b, -.12f, .95f); Skin(a, b, 2.55f, top); }
            Skin(DoorA, DoorB, 2.42f, top);
            foreach (int side in new[] { -1, 1 }) Slab(k, P(side * (HalfX + T + .05f), H / 2, 0), P(.10f, H + .24f, 2 * f), skin, 3, true, "Dış sıva");
            Slab(k, P(0, H / 2, -f - .05f), P(2 * e, H + .24f, .10f), skin, 3, true, "Dış sıva");
            // Koyu mozaik etek ve kapı eşiği.
            foreach (var (a, b) in new[] { (-e, DoorA - .04f), (DoorB + .04f, e) }) Box(k, P((a + b) / 2, .28f, f + .115f), P(b - a, .56f, .03f), 0x1f3a3c);
            Box(k, P((DoorA + DoorB) / 2, .005f, f), P(DoorB - DoorA - .06f, .03f, .42f), 0x6e6658);
            // Tabela: lacivert pano, neon yazı, yanında sekiz top.
            var live = Group(home, "Tabela", P(0, 0, f));
            Box(k, P(-1.1f, 3.02f, f + .17f), P(7.6f, .66f, .12f), 0x141c2e);
            foreach (float y in new[] { 2.70f, 3.34f }) Box(live, P(-1.1f, y, .235f), P(7.6f, .022f, .012f), 0x46c8ff, true);
            Sign(live, "BİLARDO SALONU", P(-1.35f, 3.02f, .245f), .40f, new Color(1, .56f, .40f), 180);
            Shapes.Ball(live, P(-4.45f, 3.02f, .27f), Vector3.one * .46f, 0x101012);
            Disc(live, P(-4.45f, 3.02f, .495f), .24f, .012f, 0xf4efe2, true).localRotation = Quaternion.Euler(90, 0, 0);
            Sign(live, "8", P(-4.45f, 3.02f, .505f), .20f, new Color(.05f, .05f, .06f), 180);
            Sign(live, "SEKİZ TOP · ÜÇ BANT", P((Windows[0].a + Windows[0].b) / 2, 2.36f, -.09f), .12f, new Color(.95f, .92f, .82f), 180);
            Sign(live, "DART · BAR", P((Windows[1].a + Windows[1].b) / 2, 2.36f, -.09f), .12f, new Color(.95f, .92f, .82f), 180);
            // Çalışma saatleri: pencere ile kapı arasındaki duvarda pirinç çerçeveli levha.
            float px = (Windows[1].b + DoorA) / 2;
            Box(k, P(px, 1.62f, f + .11f), P(.74f, .50f, .02f), 0xb98d45);
            Box(k, P(px, 1.62f, f + .117f), P(.70f, .46f, .02f), 0x141c2e);
            Sign(live, "HER GÜN AÇIK", P(px, 1.73f, .131f), .075f, new Color(1, .80f, .42f), 180);
            Sign(live, "10.00 – 02.00", P(px, 1.56f, .131f), .10f, new Color(.95f, .92f, .82f), 180);
            Lamp(live, P(-1.1f, 2.5f, .9f), 1.5f, new Color(1, .56f, .42f), 4.6f);
            // Kapı: kasanın yerel +Z yönü salona bakar, kanatlar oyuncudan uzağa açılır.
            var frame = Group(home, "Salon kapısı", P((DoorA + DoorB) / 2, 0, HalfZ + T / 2), 180);
            Kiraathane.DoorLeaf(Root(frame, "Sol menteşe", P(-.655f, 0, 0)), 1);
            Kiraathane.DoorLeaf(Root(frame, "Sağ menteşe", P(.655f, 0, 0)), -1);
            d.SwingDoors.Add(frame);

            d.Shots.Add(("bilardo_onu", StreetBuilder.Offset + new Vector3(-9.6f, 1.75f, -19.6f), new(2, 252, 0)));
            d.Shots.Add(("bilardo_ic", Center + Quaternion.Euler(0, Turn, 0) * P(4.4f, 1.8f, 4.6f), new(14, 305, 0)));
            d.Shots.Add(("bilardo_bar", Center + Quaternion.Euler(0, Turn, 0) * P(-3.9f, 1.75f, 1.0f), new(8, 215, 0)));
        }
    }
}
