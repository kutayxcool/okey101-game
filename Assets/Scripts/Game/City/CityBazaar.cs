using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    /// <summary>
    /// Kapalı Çarşı: iki halkanın arasında, dört kapılı. Kuyumcu Narin altın alıp satar, Halıcı Şevket çay ısmarlar, Aktar Safiye ile
    /// Lokumcu Hamdi tezgâhtan satar, Antikacı Yakup kayıp okey taşlarını arar. Araçla girilmez.
    /// </summary>
    internal static partial class CityBazaar
    {
        const float X0 = RichCity.BazaarX, Z0 = RichCity.BazaarZ;
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        internal static Vector3 There(float x, float y, float z) => new(X0 + x, Apartman.StreetY + y, Z0 + z);
        internal static bool Over(Vector3 at)
        {
            float x = Mathf.Abs(at.x - X0), z = Mathf.Abs(at.z - Z0);
            return x < 28.4f && z < 9.6f || x < 9.6f && z < 22.4f;
        }
        internal static bool Indoors(Vector3 at) => Over(at) && at.y < Apartman.StreetY + 9;
        static CareerState S => CareerMode.State;

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner runner)
        {
            var at = P(X0 - StreetBuilder.Offset.x, 0, Z0);
            var live = Group(root, "Kapalı Çarşı canlı", at);
            Site(Group(statik, "Kapalı Çarşı", at), Group(lamps, "Çarşı ışıkları", at), Group(live, "İç ışıklar", default), new System.Random(143));
            var ui = runner.Ui;

            void Keeper(string name, Vector3 spot, float yaw, int style, int outfit, int hair, string prompt, System.Action<Bystander> talk)
            {
                var who = Stand(live, name, spot, yaw, style, outfit, 2, hair);
                if (!who) return;
                var act = who.gameObject.AddComponent<HouseInteractable>();
                act.Prompt = prompt;
                act.Use = () => { who.Speak(3.5f); talk(who); };
            }
            Keeper("Kuyumcu Narin", P(10.5f, .12f, 8.6f), 180, 2, 1, 2, "Kuyumcu Narin'le konuş", _ => ui.GoldPage());
            Keeper("Halıcı Şevket", P(12.4f, .12f, -8.95f), 0, 0, 5, 0, "Halıcı Şevket'le konuş", who => Rugs(runner, who));
            Keeper("Aktar Safiye", P(-10.5f, .12f, 8.6f), 180, 2, 4, 3, "Aktar Safiye'yle konuş", who => Herbs(runner, who));
            Keeper("Lokumcu Hamdi", P(-10.5f, .12f, -8.6f), 0, 1, 3, 0, "Lokumcu Hamdi'yle konuş", who => Sweets(runner, who));
            Keeper("Antikacı Yakup", P(-8.7f, .12f, 14.5f), 90, 3, 2, 0, "Antikacı Yakup'la konuş", who => Antiques(runner, who));
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
        }

        static System.Func<Vector3> Face(Bystander who) => () => who.transform.position + Vector3.up * 1.55f;

        // Aktar hem hazır ot satar hem ocağın katkılarını.
        static void Herbs(CareerRunner runner, Bystander who)
        {
            var ui = runner.Ui;
            string line = S.RecipeCount == 0 ? "Kendi harmanını yapanlar buradan alır. Naneyle limonu aynı kaba koy da gör, evdeki ocak yeter."
                : $"{Lang.T("Defterinde")} {S.RecipeCount} {Lang.T("tarif olmuş. Sırayı değiştir, aynı malzemeden başka şey çıkar.")}";
            ui.Talk("Aktar Safiye", "Kapalı Çarşı'nın şifacısı", new[] { line }, Face(who),
                new TalkOption("Ocak için katkı al", () => ui.ExtrasPage(null), "24563A"),
                new TalkOption("Çay ve ot al", () => ui.CounterPage("Aktar Safiye", "Neren ağrıyorsa onun otu bende. Aldığın çantana girer.", Dishes.Herbs, pack: true)),
                new TalkOption("Kolay gelsin", ui.CloseCareerPage));
        }

        // Lokumcu kendi tatlısını satar, bizim malı toptan alır.
        static void Sweets(CareerRunner runner, Bystander who)
        {
            var ui = runner.Ui;
            string line = S.CarryCount == 0 ? "Evde mal yapan bana getirsin, toptan alırım. Fiyatım düşüktür ama param peşindir."
                : $"{Lang.T("Duydum, elinde")} {S.CarryCount} {Lang.T("paket varmış. Getir, tartalım.")}";
            ui.Talk("Lokumcu Hamdi", "Tatlının toptancısı", new[] { line }, Face(who),
                new TalkOption("Malımı toptan sat", () => ui.StockPage(null, true), "24563A", off: S.CarryCount == 0),
                new TalkOption("Tatlı al", () => ui.CounterPage("Lokumcu Hamdi", "Tadına bakmadan geçmek yok. Aldığın çantana girer.", Dishes.Sweets, pack: true)),
                new TalkOption("Kolay gelsin", ui.CloseCareerPage));
        }

        static void Rugs(CareerRunner runner, Bystander who)
        {
            bool fresh = S.RugTea();
            if (fresh) { ScreenSound.Play("cay", .7f); CareerMode.Save(); }
            var lines = new List<string>
            {
                fresh ? "Buyur otur, çayın geldi. Halı bakmak bedava, çay ondan da bedava." : "Bugünkü çayını içtin ama sohbetin kapısı açık.",
                S.GoldRumour() ? "Çarşıda konuşuluyor: yarın altın yukarı dönermiş. Ben halıcıyım, günahı söyleyenin boynuna." : "Kuyumcular fısıldaşıyor: yarın altın düşermiş. Ben duyduğumu söylerim."
            };
            runner.Ui.Talk("Halıcı Şevket", "Üç kuşaktır aynı dükkânda", lines, Face(who), new TalkOption("Eyvallah usta", runner.Ui.CloseCareerPage));
        }

        static void Antiques(CareerRunner runner, Bystander who)
        {
            var ui = runner.Ui;
            int n = S.Stones, all = CareerState.StoneCount;
            var lines = new List<string>
            {
                n == 0 ? "Ustamın okey takımı bu şehre dağıldı: tam otuz taş. Köşede bucakta parlayan bir taş görürsen al, her birine para veririm."
                    : n == all ? "Otuz taş, bir masa! Ustam görse ağlardı. Bu takımın yanına senin adın yazıldı."
                    : $"{n} taş bulmuşsun, {all - n} tane kaldı. Her beşinci taşın ödülü büyür, takım tamam olunca {Interface.Cash(CareerState.StoneSet)} benden."
            };
            var options = new List<TalkOption>();
            if (n < all)
            {
                bool told = S.Bazaar.hint >= 0 && !S.HasStone(S.Bazaar.hint), pays = told || S.Money >= S.HintCost;
                options.Add(new TalkOption(told ? "Söylediğin taş neredeydi?" : S.HintCost == 0 ? "Birinin yerini söyle  ·  bedava" : $"Birinin yerini söyle  ·  {Interface.Cash(S.HintCost)}", () =>
                {
                    var me = HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);
                    int i = S.BuyHint(k => CityStones.Off(k, me));
                    if (i < 0) { ui.CloseCareerPage(); return; }
                    runner.MoneyChanged();
                    CareerMode.Save();
                    var spot = CityStones.Spots[i];
                    CityMap.Aim("Kayıp taş", spot.x, spot.z);
                    ui.Talk("Antikacı Yakup", "Eski okey takımlarının peşinde", new[] { $"{Lang.T(spot.Hint)} Haritana işaretledim, gerisi gözüne kalmış." }, Face(who), new TalkOption("Bakacağım", ui.CloseCareerPage));
                }, "24563A", off: !pays));
            }
            options.Add(new TalkOption("Kolay gelsin", ui.CloseCareerPage));
            ui.Talk("Antikacı Yakup", "Eski okey takımlarının peşinde", lines, Face(who), options.ToArray());
        }
    }

    /// <summary>
    /// Depolar: Altın Cadde'den araçla, çarşıdan yaya girilir. Hurdacı Zeliha çuvaldaki şişeleri tartıp öder.
    /// </summary>
    internal static partial class CityDepots
    {
        const float X0 = RichCity.DepotX, Z0 = RichCity.DepotZ;
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        internal static Vector3 There(float x, float y, float z) => new(X0 + x, Apartman.StreetY + y, Z0 + z);
        internal static bool Over(Vector3 at) => Mathf.Abs(at.x - X0) < 33.4f && Mathf.Abs(at.z - Z0) < 18.2f;
        static CareerState S => CareerMode.State;

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner runner)
        {
            var at = P(X0 - StreetBuilder.Offset.x, 0, Z0);
            var live = Group(root, "Depolar canlı", at);
            Site(Group(statik, "Depolar", at), Group(lamps, "Depo ışıkları", at), Group(live, "İç ışıklar", default), new System.Random(151));
            // Depo 2'nin kapısında baskül: dolu çuvallar burada tartılır.
            var scale = Group(live, "Baskül", P(3.3f, 0, 4.4f));
            Soft(scale, P(0, .07f, 0), P(1.1f, .14f, 1.1f), .02f, PlaceKit.Finish(0x4a5a60, .4f));
            HouseRoom.Line(scale, P(.42f, .1f, .42f), P(.42f, 1.3f, .42f), .06f, 0x3a4448);
            Shapes.Disc(scale, P(.42f, 1.42f, .40f), .38f, .08f, 0xf2efe4).localEulerAngles = P(90, 0, 0);
            Shapes.Box(scale, P(.42f, 1.48f, .352f), P(.02f, .14f, .006f), 0xc03028);
            foreach (var (x, z, c) in new[] { (-.2f, .1f, 0x4a7a4a), (.12f, -.2f, 0x3a5a8a) }) Shapes.Ball(scale, P(x, .42f, z), P(.52f, .62f, .5f), c);
            StreetKit.Blocker(scale, P(0, .5f, 0), P(1.1f, 1, 1.1f));
            var who = Stand(live, "Hurdacı Zeliha", P(4.4f, 0, 4.7f), 180, 2, 4, 2, 1);
            if (who)
            {
                var act = who.gameObject.AddComponent<HouseInteractable>();
                act.DynamicPrompt = () => S.Bazaar.bottles == 0 ? "Hurdacı Zeliha'yla konuş" : $"Çuvaldaki {S.Bazaar.bottles} şişeyi sat";
                act.Use = () =>
                {
                    who.Speak(3.5f);
                    int n = S.Bazaar.bottles, pay = S.SellBottles();
                    if (pay == 0) { runner.Ui.Toast($"Zeliha: “Sokaktaki boş şişeleri topla getir, tanesine {Interface.Cash(CareerState.BottlePay)}. Çuvalı doldurursan fazlasını veririm.”"); return; }
                    ScreenSound.Play("kasa", .7f);
                    runner.MoneyChanged();
                    CareerMode.Save();
                    runner.Ui.Toast($"Zeliha {n} şişeye {Interface.Cash(pay)} verdi.");
                };
            }
            // Yanındaki kasa: sopa, sapan ve atılacak şeyler.
            var crate = FightKit.Crate(live, P(5.9f, .62f, 4.6f), 180);
            foreach (int leg in new[] { -1, 1 }) Soft(live, P(5.9f + leg * .3f, .3f, 4.6f), P(.26f, .60f, .42f), .02f, PlaceKit.Finish(0x6a4a30, .3f));
            StreetKit.Blocker(live, P(5.9f, .35f, 4.6f), P(.95f, .7f, .55f));
            var gear = crate.gameObject.AddComponent<HouseInteractable>();
            gear.Prompt = "Zeliha'nın kasasına bak";
            gear.Use = runner.Ui.GearPage;
            var guard = Stand(live, "Bekçi Halit", P(26.2f, 0, -2.4f), 160, 4, 6, 1);
            if (guard)
            {
                var act = guard.gameObject.AddComponent<HouseInteractable>();
                act.Prompt = "Bekçi Halit'le konuş";
                act.Use = () =>
                {
                    guard.Speak(4);
                    runner.Ui.Toast(Lines[(S.Data.day + (int)(S.Data.minute / 45)) % Lines.Length]);
                };
            }
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
        }

        static readonly string[] Lines =
        {
            "Bekçi Halit: “Gece burada bir ben varım, bir de Pamuk. O da kedi.”", "Bekçi Halit: “Depo 1 satılığa çıktı. Kepenginin yanında levhası var, oku istersen.”",
            "Bekçi Halit: “Zeliha'ya şişe getiren çok, çuvalı doldurup getiren az.”", "Bekçi Halit: “Kafesi soran oluyor. Levhası üstünde, içinde ne pişer sormam.”"
        };
    }
}
