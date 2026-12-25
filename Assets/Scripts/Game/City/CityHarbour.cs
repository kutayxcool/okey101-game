using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Balıkçı Limanı: evin sokağının ucunda. İskelede üç oltacı yeri vardır; tutulan balık kovaya girer, Balıkçı Hacer alır,
    /// Dursun Reis o saatte neyin vurduğunu söyler. Teknelerin üçü suda sallanır.
    /// </summary>
    internal sealed partial class CityHarbour : MonoBehaviour
    {
        internal static CityHarbour Current { get; private set; }

        // Yerel eksenler: +X doğu, +Z deniz. Köken rıhtım duvarının üstü.
        const float Edge = RichCity.Coast + 9;
        /// <summary>Oltacı yerleri: iskelenin kuzey kenarında, yüzü denize.</summary>
        internal static readonly float[] Posts = { -3.5f, 2, 7.5f };
        internal const float PostZ = 21;

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        /// <summary>Limanın yerelinden evin köküne.</summary>
        internal static Vector3 There(float x, float y, float z) => new(RichCity.HarbourX + x, Apartman.StreetY + y, Edge + z);
        internal static bool Over(Vector3 at) => Mathf.Abs(at.x - RichCity.HarbourX) < RichCity.HarbourHalf && at.z > Edge - .3f && at.z < Edge + 23;

        CareerRunner runner;
        Bystander fishwife, skipper;
        CareerState S => CareerMode.State;

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner owner)
        {
            var at = P(RichCity.HarbourX - StreetBuilder.Offset.x, 0, Edge);
            var g = Group(statik, "Balıkçı Limanı", at);
            var night = Group(lamps, "Liman ışıkları", at);
            var live = Group(root, "Liman canlı", at);
            var me = live.gameObject.AddComponent<CityHarbour>();
            me.runner = owner;
            var r = new System.Random(97);
            Site(g, night, r);
            // Rıhtımın iki ucunda kalan dar aralık.
            foreach (int s in new[] { -1, 1 }) StreetKit.Blocker(g, P(s * 13.9f, .9f, 0), P(.9f, 2.2f, .5f));
            me.Boats(live, r);
            me.People(live);
            me.Spots(live);
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            Current = me;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void Boats(Transform live, System.Random r)
        {
            int look = 0;
            foreach (var (x, z, yaw) in new[] { (-9.4f, 10.7f, 0f), (-1.6f, 10.7f, 180f), (2.6f, 15.9f, 4f) })
            {
                // Kökü suyun yüzündedir; dalga onu kaldırıp yatırır.
                var boat = Group(live, "Taka", P(x, -1.03f, z), yaw);
                Taka(boat, look++, r);
                Weld(boat, 0);
                if (CityCoast.Sea) CityCoast.Sea.Float(boat);
            }
        }

        void People(Transform live)
        {
            fishwife = Stand(live, "Balıkçı Hacer", P(-9.4f, .12f, 5.0f), 180, 2, 3, 2, 3);
            if (fishwife)
            {
                var act = fishwife.gameObject.AddComponent<HouseInteractable>();
                act.DynamicPrompt = () => S.Jobs.creel.Count == 0 ? "Balıkçı Hacer'le konuş" : $"Kovadaki {S.Jobs.creel.Count} balığı sat  ·  {Interface.Cash(S.CreelWorth)}";
                act.Use = Sell;
            }
            skipper = Stand(live, "Dursun Reis", P(5.6f, .12f, 3.2f), 180, 3, 2, 0, 0);
            if (!skipper) return;
            var ask = skipper.gameObject.AddComponent<HouseInteractable>();
            ask.Prompt = "Dursun Reis'e ne vurduğunu sor";
            ask.Use = () => { skipper.Speak(4); runner.Ui.Toast(Hint()); };
        }

        void Sell()
        {
            fishwife.Speak(3);
            if (S.Jobs.creel.Count == 0) { runner.Ui.Toast("Hacer: “Kovan boş. İskelenin ucunda olta hazır, tut da gel, hepsini alırım.”"); return; }
            int n = S.Jobs.creel.Count;
            var (paid, rank) = S.SellFish();
            ScreenSound.Play("kasa", .7f);
            runner.MoneyChanged();
            CareerMode.Save();
            runner.Ui.Toast(rank != null ? $"Hacer {n} balığa {Interface.Cash(paid)} verdi. Balıkçılıkta ustalığın: {Lang.T(rank)}" : $"Hacer {n} balığa {Interface.Cash(paid)} verdi: “Ellerine sağlık, yarın da getir.”");
        }

        /// <summary>O saatte en çok vuran üç balıktan ikisi.</summary>
        string Hint()
        {
            float hour = S.Data.minute / 60 % 24;
            var best = new List<(float w, string name)>();
            foreach (var f in FishBook.All)
                if (!f.Junk && FishBook.Awake(f, hour)) best.Add((f.Weight * f.PerKilo * (f.Least + f.Most) / 2f * (f.Rain ? 1 + CityWeather.Wet : 1), f.Name));
            best.Sort((a, b) => b.w.CompareTo(a.w));
            string a = Lang.T(best[0].name), b = Lang.T(best[Mathf.Min(1, best.Count - 1)].name);
            return CityWeather.Wet > .3f ? $"Dursun Reis: “Yağmurda balık kudurur. Şimdi {a} ile {b} vurur, uzağa at.”" : $"Dursun Reis: “Bu saatte {a} ile {b} vurur. Uzağa at, iri gelir.”";
        }

        void Spots(Transform live)
        {
            for (int i = 0; i < Posts.Length; i++)
            {
                int n = i;
                var spot = Root(live, "Oltacı yeri", P(Posts[i], .95f, PostZ - .55f));
                var hit = spot.gameObject.AddComponent<BoxCollider>();
                hit.size = P(1.5f, 1.9f, .9f);
                hit.isTrigger = true;
                var act = spot.gameObject.AddComponent<HouseInteractable>();
                act.DynamicPrompt = () => S.Jobs.creel.Count == 0 ? "Oltayı al, balık tut" : $"Oltayı al, balık tut  ·  kova {S.Jobs.creel.Count}/{CareerState.CreelLimit}";
                act.Blocked = () => S.Jobs.creel.Count >= CareerState.CreelLimit ? "Kovan doldu, Balıkçı Hacer'e sat" : S.Weak ? "Açlıktan elin titriyor, önce bir şeyler ye" : null;
                act.Use = () => CityFishing.Open(n, runner);
            }
        }
    }
}
