using System.Collections;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Açlık, susuzluk ve sarhoşluğun oyundaki yüzü: yürüyüş hızı, sallanan kamera, uyarılar, gelen kurye, bayılma ve sızma.
    /// Hesap CareerState.Needs.cs'tedir.
    /// </summary>
    internal sealed class CareerNeeds : MonoBehaviour
    {
        internal static CareerNeeds Current { get; private set; }
        /// <summary>0 ayık – 1 sızmak üzere. Nişan, yürüyüş ve kamera buna göre sallanır.</summary>
        internal static float Reel => Current ? Current.reel : 0;

        CareerRunner runner;
        static CareerState S => CareerMode.State;
        float reel, checkAt;
        int warnedFood, warnedWater, stage = -1;
        Volume haze;
        ChromaticAberration split;
        LensDistortion bend;
        Vignette dim;
        DepthOfField blur;
        bool down;

        internal void Init(CareerRunner owner, HouseLayout home)
        {
            Current = this;
            runner = owner;
            Kitchen(home);
            // Görüntü yalnız sarhoşken bozulur; ağırlık 0 iken hiçbir şey çizilmez.
            haze = Root(transform, "Baş dönmesi").gameObject.AddComponent<Volume>();
            haze.isGlobal = true;
            haze.priority = 50;
            haze.weight = 0;
            haze.enabled = false;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            haze.profile = profile;
            split = profile.Add<ChromaticAberration>(true);
            bend = profile.Add<LensDistortion>(true);
            dim = profile.Add<Vignette>(true);
            blur = profile.Add<DepthOfField>(true);
            blur.mode.value = DepthOfFieldMode.Gaussian;
            blur.gaussianStart.value = 0;
            RenderPipelineManager.beginCameraRendering += Tip;
            RenderPipelineManager.endCameraRendering += Untip;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Tip;
            RenderPipelineManager.endCameraRendering -= Untip;
            if (haze && haze.profile) Destroy(haze.profile);
            HouseWalker.Pace = 1;
            HouseWalker.Stagger = 0;
            if (Current == this) Current = null;
        }

        // ---------- Mutfak: musluk ve dolaptaki yemek ----------

        void Kitchen(HouseLayout home)
        {
            var tap = home.Tap;
            if (tap)
            {
                var drink = Root(tap, "Musluktan içme", new(0, .10f, .16f));
                var box = drink.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                sink = box;
                var it = drink.gameObject.AddComponent<HouseInteractable>();
                it.Prompt = "Musluktan su iç";
                it.Use = () =>
                {
                    if (S.Thirst > 97) { runner.Ui.Toast("Suya doydun."); return; }
                    S.DrinkTap();
                    HouseVices.Current?.Gulp();
                    runner.Ui.CareerHud();
                };
            }
            if (tap) CraftCorner.Build(tap.parent, new(5.56f, .905f, -3.34f), -90, runner);
            if (tap) GrowCorner.Window(tap.parent, new(-3.14f, 0, -4.12f), 0, runner);
            var fridge = home.FridgeDoor ? home.FridgeDoor.parent : null;
            if (!fridge) return;
            // Üst rafta annenin bıraktığı köfte tabağı: her sabah yenilenir.
            var plate = Root(fridge, "Köfte tabağı", new(.13f, 1.262f, .13f));
            var white = Paint(0xf2eee4);
            Disc(plate, new(0, .008f, 0), .21f, .014f, 0xf2eee4);
            Disc(plate, new(0, .017f, 0), .17f, .006f, 0xe2dccc);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.047f;
                Ball(plate, new(Mathf.Cos(a) * .052f, .032f, Mathf.Sin(a) * .052f), new(.052f, .026f, .044f), i % 2 == 0 ? 0x7a4320 : 0x6b3818);
            }
            Ball(plate, new(0, .034f, 0), new(.040f, .030f, .040f), 0xc93a22);
            var hit = plate.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new(0, .05f, 0);
            hit.size = new(.24f, .12f, .24f);
            meal = plate;
            var eat = plate.gameObject.AddComponent<HouseInteractable>();
            eat.Prompt = "Köfteyi ye";
            eat.Available = () => Mathf.Abs(Mathf.DeltaAngle(0, home.FridgeDoor.localEulerAngles.y)) > 35;
            eat.Use = () =>
            {
                if (!S.EatLeftovers()) return;
                Sound(Dishes.Tost);
                runner.Ui.Toast("Ev köftesi gibisi yok. Dolaba yarın yenisi konur.");
                runner.MoneyChanged();
            };
        }
        Transform meal;
        BoxCollider sink;
        int plumbed = -1;

        // Eski musluğun önü tümüyle su içmek içindir; onarılan musluk ayrıca açılıp kapandığı için yalnız lavabonun içi.
        void Reach()
        {
            int now = S.Owns(CareerGoods.Plumbing) ? 1 : 0;
            if (!sink || now == plumbed) return;
            plumbed = now;
            sink.center = new(0, now == 1 ? -.03f : .12f, now == 1 ? 0 : -.10f);
            sink.size = new(.56f, now == 1 ? .16f : .46f, now == 1 ? .20f : .28f);
        }

        // ---------- Çanta ----------

        internal void Use(int dish)
        {
            var ui = runner.Ui;
            var vices = HouseVices.Current;
            if (dish == Dishes.Beer || dish == Dishes.Cigarettes)
            {
                bool beer = dish == Dishes.Beer;
                if (!vices || (beer ? vices.HasBeer : vices.HasCigarette)) { ui.BagPage(beer ? "Elinde zaten bir şişe var." : "Elinde zaten bir sigara var."); return; }
                if (beer ? !S.TakeBeer() : !S.TakeSmoke()) return;
                ui.CloseCareerPage();
                if (beer) vices.OpenBeer(); else vices.LightCigarette();
                return;
            }
            string said = S.Use(dish);
            if (said == null) return;
            Sound(dish);
            runner.MoneyChanged();
            ui.BagPage(said);
        }

        internal void Sound(int dish)
        {
            var d = Dishes.All[dish];
            if (d.Food > 0) ScreenSound.Play("isir", .7f);
            else if (d.Water > 0 && dish != Dishes.Beer) HouseVices.Current?.Gulp();
            else ScreenSound.Play("klik", .6f);
        }

        // ---------- Döngü ----------

        void Update()
        {
            if (S == null) return;
            float to = S.Running ? Mathf.Clamp01((S.Drunk - 10) / 82) : 0;
            reel = Mathf.MoveTowards(reel, to, Time.deltaTime * .12f);
            HouseWalker.Pace = S.WalkSpeed;
            HouseWalker.Stagger = reel;
            Haze();
            if (meal && meal.gameObject.activeSelf != S.LeftoversReady) meal.gameObject.SetActive(S.LeftoversReady);
            if (Time.unscaledTime < checkAt) return;
            checkAt = Time.unscaledTime + .5f;
            if (!S.Running) return;
            Reach();
            Speak();
            if (runner.Table >= 0) runner.Ui.CareerHud();
            if (runner.Busy || runner.Table >= 0 || down || runner.AtWork) return;
            if (HouseHud.Paused && !runner.Phone.IsOpen) return; // sayfa okurken kurye de bayılma da bekler
            Deliver();
            var trouble = S.InTrouble;
            if (trouble != Trouble.None) StartCoroutine(Fall(trouble));
        }

        // Eşikler aşağı inerken birer kez hatırlatılır.
        void Speak()
        {
            static int Mark(float v) => v < 1 ? 3 : v < CareerState.DireNeed ? 2 : v < CareerState.LowNeed ? 1 : 0;
            int f = Mark(S.Food), w = Mark(S.Thirst), d = S.DrunkStage;
            string say = null;
            if (f > warnedFood) say = f == 1 ? "Karnın acıktı." : f == 2 ? "Açlıktan dizlerin titriyor, yavaşladın." : "Midende hiçbir şey kalmadı. Bir şeyler yemezsen bayılırsın.";
            if (w > warnedWater) say = w == 1 ? "Susadın." : w == 2 ? "Dilin damağın kurudu, yavaşladın." : "Susuzluktan başın dönüyor. Su içmezsen bayılırsın.";
            if (stage >= 0 && d > stage) say = d switch { 1 => "Çakırkeyif oldun, dünya güzel.", 2 => "Sarhoş oldun. Ayağını denk al.", 3 => "Küfelik oldun! Duvarlar yer değiştiriyor.", _ => "Bir yudum daha içersen sızarsın!" };
            warnedFood = f;
            warnedWater = w;
            stage = d;
            if (say != null) runner.Ui.Toast(say);
        }

        void Deliver()
        {
            var o = S.ArrivedFood();
            if (o == null) return;
            runner.MoneyChanged();
            ScreenSound.Play("zil", .55f);
            bool gift = System.Array.IndexOf(o.items, Dishes.Baklava) >= 0, only = gift && o.items.Length == 1;
            runner.Ui.Toast(only ? "Baklavalar komşulara dağıtıldı, apartman seni konuşuyor." : $"Kapıda geldi: {Phone.Listed(o.items)}. {(gift ? "Komşuların baklavası dağıtıldı. " : "")}Çantanı C ile aç.");
        }

        IEnumerator Fall(Trouble t)
        {
            down = true;
            yield return runner.Collapse(t);
            down = false;
            warnedFood = warnedWater = 0;
        }

        // ---------- Sarhoş gözü ----------

        void Haze()
        {
            bool on = reel > .02f;
            if (haze.enabled != on) haze.enabled = on;
            if (!on) return;
            float wave = Mathf.Sin(Time.time * .9f) * .5f + .5f;
            haze.weight = 1;
            split.intensity.value = Mathf.Lerp(0, .85f, reel);
            bend.intensity.value = Mathf.Sin(Time.time * .7f) * .30f * reel;
            bend.scale.value = 1 + .05f * reel;
            dim.intensity.value = Mathf.Lerp(.12f, .42f, reel) * (.85f + .15f * wave);
            // Uzağı görüş gelip gider.
            float soft = Mathf.Clamp01((reel - .35f) / .65f);
            blur.active = soft > 0;
            blur.gaussianEnd.value = Mathf.Lerp(40, 5 + 7 * wave, soft);
            blur.gaussianMaxRadius.value = Mathf.Lerp(.5f, 1.4f, soft);
        }

        Quaternion straight;
        float field;
        Camera tipped;

        // Kamera yalnız çizilirken eğilir: yürüyüş, nişan ve etkileşim düz bakışla hesaplanır.
        void Tip(ScriptableRenderContext _, Camera cam)
        {
            if (reel < .02f || cam != HouseMode.View || cam.targetTexture) return;
            tipped = cam;
            straight = cam.transform.rotation;
            field = cam.fieldOfView;
            float t = Time.time, k = reel;
            cam.transform.rotation = straight * Quaternion.Euler(Mathf.Sin(t * .83f) * 1.3f * k, Mathf.Sin(t * .61f + 1) * 1.6f * k, (Mathf.Sin(t * .52f) * 6.5f + Mathf.Sin(t * 1.31f) * 2f) * k);
            cam.fieldOfView = field + Mathf.Sin(t * .7f + 2) * 4 * k;
        }

        void Untip(ScriptableRenderContext _, Camera cam)
        {
            if (cam != tipped) return;
            cam.transform.rotation = straight;
            cam.fieldOfView = field;
            tipped = null;
        }
    }
}
