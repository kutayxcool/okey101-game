using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    /// <summary>
    /// RichCity Sanayi Sitesi: Fener Yolu'nun batısında üç göz. Rıfat Usta tamir eder, Kadir Usta boyar, plaka ve neon takar,
    /// garaja uzaktaki motorlar bedava çekilir. Motorla sarı çerçeveye yanaşıp R'ye basmak yeter.
    /// Yerel çerçeve: köken kaldırımın kenarı, +Z yola bakar, arsa -Z yönünde on sekiz metre derindir; +X güneydir.
    /// Durağan görünüm CityWorks.Site.cs'tedir.
    /// </summary>
    internal sealed partial class CityWorks : MonoBehaviour
    {
        internal static CityWorks Current { get; private set; }
        const float Half = (RichCity.WorksTo - RichCity.WorksFrom) / 2, Deep = 18, Edge = RichCity.East - 5.5f, Mid = (RichCity.WorksFrom + RichCity.WorksTo) / 2;
        const float Front = -9.6f, MendX = -9.2f, SpotZ = -6.4f;
        static readonly Vector3 centre = new(0, .12f, -13.4f);

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static Vector2 Local(float x, float z) => new(Mid - z, x - Edge);
        /// <summary>Sanayinin arsasında mı?</summary>
        internal static bool Over(Vector3 at) { var p = Local(at.x, at.z); return Mathf.Abs(p.x) < Half && p.y < .5f && p.y > -Deep; }
        /// <summary>Arsadaki nokta, evin kökünün uzayında.</summary>
        internal static Vector3 There(float x, float y, float z) => new(Edge + z, Apartman.StreetY + y, Mid - x);

        CareerRunner runner;
        Transform live;
        AudioSource sound;
        Bystander rifat, kadir;
        /// <summary>Boya kabininin döner tablası: atölye ekranı motoru buna koyar.</summary>
        internal Transform Table { get; private set; }
        internal Transform Bay => live;
        CareerState S => CareerMode.State;

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner owner)
        {
            var at = P(Edge - StreetBuilder.Offset.x, 0, Mid);
            var g = Group(statik, "Sanayi", at, 90);
            var night = Group(lamps, "Sanayi ışıkları", at, 90);
            var live = Group(root, "Sanayi canlı", at, 90);
            var me = live.gameObject.AddComponent<CityWorks>();
            (me.runner, me.live) = (owner, live);
            Site(g, night, new System.Random(47));
            me.Turntable();
            me.People();
            me.Keys();
            me.sound = KiraathanePeople.Source(live.gameObject, 30);
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            Current = me;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        // Döner tabla: çelik kasnak, baklavalı sac ve kenarında ince ışık.
        void Turntable()
        {
            var g = Group(live, "Döner tabla", centre);
            Disc(g, P(0, .045f, 0), 3.05f, .09f, 0x2c3036);
            Put(g, "Işık halkası", Tube(RiskRich.Hoop(P(0, .096f, 0), 1.50f, 48), .012f, 6, true), Paint(0x9ad8ff, true));
            Table = Group(g, "Tabla", P(0, .09f, 0));
            Disc(Table, P(0, .022f, 0), 2.86f, .044f, 0x8a9098);
            Disc(Table, P(0, .047f, 0), 2.60f, .006f, 0x6c727a);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15 * Mathf.Deg2Rad;
                Box(Table, P(Mathf.Cos(a) * 1.365f, .046f, Mathf.Sin(a) * 1.365f), P(.09f, .006f, .03f), i % 2 == 0 ? 0xe8c23a : 0x1c1c1e).localEulerAngles = P(0, -i * 15, 0);
            }
            var hit = g.gameObject.AddComponent<BoxCollider>();
            hit.center = P(0, .07f, 0);
            hit.size = P(2.2f, .14f, 2.2f);
        }

        void People()
        {
            rifat = Stand(live, "Rıfat Usta", P(-6.1f, .12f, -10.9f), 0, 4, 2, 2);
            if (rifat)
            {
                var act = rifat.gameObject.AddComponent<HouseInteractable>();
                act.DynamicPrompt = () => Worn() is { } d ? $"Tamir ettir: {CareerState.RideModels[d.model].Name}  ·  {Interface.Cash(CareerState.RepairPrice(d))}" : "Rıfat Usta'yla konuş";
                act.Use = () =>
                {
                    rifat.Speak(3);
                    if (Worn() is { } d) { Mend(d); return; }
                    runner.Ui.Toast(S.Rides.Count == 0 ? "Rıfat Usta: “Motorun yoksa Veysel'e uğra, ben burada tamir ederim.”" : "Rıfat Usta: “Yıpranınca sarı çizgiye çek, R'ye bas. Gerisi bende.”");
                };
            }
            kadir = Stand(live, "Kadir Usta", P(3.35f, .12f, -10.8f), 0, 2, 5, 1, 2);
            if (kadir)
            {
                var act = kadir.gameObject.AddComponent<HouseInteractable>();
                act.Prompt = "Kadir Usta'yla konuş: boya, plaka, neon";
                act.Use = () => { kadir.Speak(3); runner.Ui.GaragePage(); };
            }
        }

        // Garajın anahtar dolabı.
        void Keys()
        {
            var g = Group(live, "Anahtar dolabı", P(4.7f, 1.5f, -9.30f));
            var hit = g.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = P(.7f, .8f, .30f);
            var act = g.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Garaj: motorunu buraya getirt";
            act.Use = () => runner.Ui.GaragePage();
        }

        // ---------- Yerler ----------

        /// <summary>Tamirhanenin ve boya kabininin içi: motorla girilmez, ustalar kapıda alır. Garaja sürerek girilir.</summary>
        internal static bool Indoors(Vector3 at)
        {
            var p = Local(at.x, at.z);
            return p.x > -Half && p.x < 4.5f && p.y < Front + .35f && p.y > -Deep;
        }

        /// <summary>Motor sanayinin arsasında mı duruyor?</summary>
        internal static bool Here(RideData d)
        {
            return Over(new Vector3(d.x, 0, d.z));
        }

        // Arsadaki en yıpranmış motor.
        RideData Worn()
        {
            RideData worst = null;
            foreach (var d in S.Rides) if (Here(d) && CareerState.RepairPrice(d) > 0 && (worst == null || d.wear > worst.wear)) worst = d;
            return worst;
        }

        /// <summary>Garajdaki yeri: her modelin kendi gözü vardır, burnu yola bakar.</summary>
        static (float x, float z, float yaw) Slot(int model)
        {
            var p = There(6.4f + model * 2.75f, 0, -13.4f);
            return (p.x, p.z, 90);
        }

        /// <summary>Uzaktaki motoru garaja çeker; bedavadır.</summary>
        internal bool Bring(RideData d)
        {
            var (x, z, yaw) = Slot(d.model);
            if (Here(d) || !S.FetchRide(d, x, z, yaw, true)) return false;
            CityRides.Current.Refresh();
            runner.MoneyChanged();
            return true;
        }

        /// <summary>Atölyeden çıkan motor sarı çerçevede bekler; orası doluysa yanında.</summary>
        internal void Out(RideData d)
        {
            float x = 0;
            foreach (var o in S.Rides)
            {
                if (o == d) continue;
                var p = Local(o.x, o.z);
                if (Mathf.Abs(p.y - SpotZ) < 2 && Mathf.Abs(p.x - x) < 1) x = 1.5f;
            }
            var at = There(x, 0, SpotZ);
            (d.x, d.z, d.yaw) = (at.x, at.z, 90);
        }

        // ---------- Motorun üstündeyken R ----------

        internal (string prompt, System.Action go)? Serve(RideData d)
        {
            var p = Local(d.x, d.z);
            if (mending != null || p.y < Front || p.y > -2.6f) return null;
            if (Mathf.Abs(p.x) < 2.4f) return ("Atölyeye gir: boya, plaka, neon", () => CityGarage.Open(d, runner));
            if (Mathf.Abs(p.x - MendX) > 2.4f) return null;
            int price = CareerState.RepairPrice(d);
            return price == 0 ? null : ($"Tamir ettir  {Interface.Cash(price)}", () => Mend(d));
        }

        // ---------- Tamir ----------

        RideData mending;
        internal bool Holding(RideData d) => mending == d;

        internal void Mend(RideData d)
        {
            if (mending != null) return;
            int price = CareerState.RepairPrice(d);
            if (S.Money < price) { runner.Ui.Toast($"Rıfat Usta: “Tamiri {Interface.Cash(price)} tutar. Paran çıkışınca gel.”"); return; }
            StartCoroutine(Mending(d));
        }

        System.Collections.IEnumerator Mending(RideData d)
        {
            mending = d;
            CityRides.Current.Still(d);
            if (rifat) rifat.Speak(3);
            Play(CitySounds.Wrench, .55f);
            yield return new WaitForSeconds(1.7f);
            Play(CitySounds.Clunk, .7f);
            yield return new WaitForSeconds(.4f);
            mending = null;
            if (!S.Rides.Contains(d) || !S.RepairRide(d)) yield break;
            runner.MoneyChanged();
            runner.Ui.Toast($"{CareerState.RideModels[d.model].Name} yeni gibi oldu.");
            CareerMode.Save();
        }

        internal void Play(AudioClip clip, float volume)
        {
            sound.mute = KiraathanePeople.Quiet;
            sound.PlayOneShot(clip, volume * KiraathanePeople.Volume);
        }
    }
}
