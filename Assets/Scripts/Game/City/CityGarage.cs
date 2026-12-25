using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Kadir Usta'nın atölye ekranı: araç döner tablada durur, sağda boya, şerit (arabada jant), plaka, neon ve tamir sayfaları vardır.
    /// Her seçim araçta hemen görünür; "Yaptır" denince ödenir, vazgeçilince araç eski hâliyle çıkar.
    /// </summary>
    internal sealed class CityGarage : MonoBehaviour
    {
        internal static CityGarage Current { get; private set; }

        const float PageW = 540, PageH = 980;
        static readonly Color ink = ScreenKit.Hex("14161CF2"), tile = ScreenKit.Hex("262A34"), gold = ScreenKit.Hex("F2C14E"), soft = ScreenKit.Hex("A9B0BC"), good = ScreenKit.Hex("6FD08A"), bad = ScreenKit.Hex("F07A6A"), chosen = ScreenKit.Hex("7A4AD8");
        static readonly string[] tabs = { "Boya", "Şerit", "Plaka", "Neon", "Tamir" };

        CareerRunner runner;
        RideData ride;
        bool back;                          // araçla girildi: çıkınca yine binilir
        RideLook look;
        Vehicle shown;
        Transform lights;
        RectTransform canvas, page, body, foot;
        Text say;
        float sayUntil, turn = -52, rise = 9, far = 3.3f, spin, buildAt, handAt;
        bool stale, working;
        int tab;
        CareerState S => CareerMode.State;

        internal RideLook Look => look;
        internal bool Working => working;
        internal Vehicle Shown => shown;
        RideModel Model => CareerState.RideModels[ride.model];
        bool Car => Model.Car;

        internal static void Open(RideData d, CareerRunner runner)
        {
            var works = CityWorks.Current;
            if (Current || !works || runner.Table >= 0) return;
            bool riding = CityRides.Riding == d;
            if (CityRides.Riding != null) CityRides.Current.Dismount();
            if (runner.Busy) return;
            if (!CityWorks.Here(d)) works.Bring(d);
            var g = new GameObject("Atölye").AddComponent<CityGarage>();
            Current = g;
            (g.runner, g.ride, g.back, g.look) = (runner, d, riding, new RideLook(d));
            runner.Hold(true);
            runner.Ui.CareerHud();
            HouseMode.Mounted(true);
            HouseInteraction.Idle = true;
            HouseHud.OpenModal(g.Leave);
            CityRides.Current.Show(d, false);
            CityWorks.Current.Broad = g.Car ? 1.56f : 1;
            g.Rest();
            g.Lights();
            g.Build();
            g.BuildUi();
            g.Aim();
        }

        /// <summary>Çıkar: yapılmayan seçimler silinir, motor kapının önünde bekler.</summary>
        internal void Leave()
        {
            if (working || this != Current) return;
            Current = null;
            HouseHud.CloseModal();
            HouseInteraction.Idle = false;
            if (canvas) Destroy(canvas.gameObject);
            if (shown != null) Destroy(shown.Root.gameObject);
            if (lights) Destroy(lights.gameObject);
            CityWorks.Current.Broad = 1;
            CityWorks.Current.Out(ride);
            CityRides.Current.Refresh();
            CityRides.Current.Show(ride, true);
            runner.Hold(false);
            HouseMode.Mounted(false);
            var door = HouseMode.Root.TransformPoint(CityWorks.There(2.2f, 1.76f, -7.8f));
            HouseMode.Walker.TeleportView(door, new Vector3(12, 90 - 58, 0));
            Physics.SyncTransforms();
            runner.MoneyChanged();
            runner.Ui.CareerHud();
            if (back) CityRides.Current.Mount(ride);
            CareerMode.Save();
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Current != this) return;
            // Sahne kapanıyor: kilitleri bırak.
            Current = null;
            HouseInteraction.Idle = false;
            if (canvas) Destroy(canvas.gameObject);
        }

        // ---------- Sahne ----------

        // Kabinin çalışma ışıkları yalnız ekran açıkken yanar.
        void Lights()
        {
            lights = Shapes.Root(CityWorks.Current.Bay, "Çalışma ışıkları");
            foreach (var (at, power, tone) in new[] { (new Vector3(2.4f, 2.9f, -10.9f), 7f, new Color(1, .96f, .88f)), (new Vector3(-2.6f, 2.6f, -11.6f), 5f, new Color(.82f, .90f, 1)), (new Vector3(.4f, 3.2f, -15.8f), 5f, new Color(.95f, .95f, 1)) })
            {
                var l = Shapes.Root(lights, "Işık", at).gameObject.AddLight();
                l.type = LightType.Point;
                l.color = tone;
                l.intensity = power;
                l.range = 7;
                l.shadows = LightShadows.None;
                l.Only(1 << StreetBuilder.Outside | 1);
            }
        }

        void Build()
        {
            stale = false;
            if (shown != null) Destroy(shown.Root.gameObject);
            shown = Vehicle.Make(CityWorks.Current.Table, ride.model, look);
            shown.Root.localPosition = new Vector3(0, .05f, 0);
            float k = 1 / CityWorks.Current.Broad;
            shown.Root.localScale = new Vector3(k, 1, k);
            shown.Neon(true);
            shown.Lamp(false);
        }

        // Bakışın dinlenme yeri. Arabanın çevresinde dolaşmaya kabin dar gelir: kamera kapıda durur, tabla döner.
        void Rest()
        {
            if (Car) (turn, rise, far) = (-9, 9, 6.7f);
            else (turn, rise, far) = (-52, 9, 3.3f);
        }

        void Aim()
        {
            var table = CityWorks.Current.Table;
            var eye = HouseMode.Eye;
            var q = Quaternion.Euler(rise, 90 + 180 + turn, 0);
            var focus = table.position + Vector3.up * (Car ? .66f : .58f);
            // Sayfa sağı örttüğü için araç kadrajın solunda durur.
            float side = far * Mathf.Tan(21 * Mathf.Deg2Rad) * eye.aspect * .27f;
            eye.fieldOfView = 42;
            eye.transform.SetPositionAndRotation(focus + q * new Vector3(side, .06f, -far), q);
        }

        /// <summary>Sınama: bakış açısı, yükseklik ve uzaklık.</summary>
        internal void View(float around, float up, float distance) => (turn, rise, far, handAt) = (around, up, distance, Time.unscaledTime + 60);

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) { Leave(); if (this != Current) return; }
            var mouse = Mouse.current;
            bool over = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            if (mouse != null && !over)
            {
                if (mouse.leftButton.isPressed || mouse.rightButton.isPressed)
                {
                    var d = mouse.delta.ReadValue();
                    if (Car) CityWorks.Current.Table.Rotate(0, d.x * -.28f, 0, Space.Self);
                    else turn += d.x * .28f;
                    rise = Mathf.Clamp(rise - d.y * .16f, 1, 38);
                    handAt = Time.unscaledTime + 4;
                }
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0) far = Mathf.Clamp(far - Mathf.Sign(wheel) * (Car ? .5f : .25f), Car ? 4.2f : 2.2f, Car ? 7.6f : 3.6f);
            }
            // Kendi hâline bırakılınca tabla ağır ağır döner.
            spin = Mathf.MoveTowards(spin, Time.unscaledTime > handAt && tab != 2 ? 9 : 0, Time.unscaledDeltaTime * 12);
            CityWorks.Current.Table.Rotate(0, spin * Time.unscaledDeltaTime, 0, Space.Self);
            if (stale && Time.unscaledTime > buildAt) Build();
            if (say && say.transform.parent.gameObject.activeSelf && Time.unscaledTime > sayUntil) say.transform.parent.gameObject.SetActive(false);
        }

        void LateUpdate() { if (this == Current) Aim(); }

        // ---------- Sayfa ----------

        static void Anchor(RectTransform r, float ax, float ay, float x, float y)
        {
            r.anchorMin = r.anchorMax = new Vector2(ax, ay);
            r.anchoredPosition = new Vector2(x, y);
        }

        void BuildUi()
        {
            canvas = BigScreen.Canvas("Atölye ekranı", 240);
            var line = ScreenKit.Plate(canvas, 0, 0, 780, 52, ScreenKit.Hex("0E1016E6"), 18);
            Anchor(line.rectTransform, .5f, 0, -270, 128);
            ScreenKit.Rim(line.transform, new Color(1, 1, 1, .14f), 18, 1.5f);
            say = ScreenKit.Txt(line.transform, "", 0, 0, 744, 46, 23, Color.white, heavy: true);
            line.gameObject.SetActive(false);
            var hint = ScreenKit.Plate(canvas, 0, 0, 780, 50, ink, 18);
            Anchor(hint.rectTransform, .5f, 0, -270, 58);
            ScreenKit.Txt(hint.transform, "Fareyi basılı tutup çevir   ·   Tekerlek: yaklaş   ·   Esc: çık", 0, 0, 750, 44, 20, Color.white);
            var sheet = ScreenKit.Plate(canvas, 0, 0, PageW, PageH, ink, 24);
            sheet.raycastTarget = true;
            page = sheet.rectTransform;
            Anchor(page, 1, .5f, -PageW / 2 - 34, 0);
            ScreenKit.Rim(page, new Color(1, 1, 1, .14f), 24, 1.5f);
            var m = CareerState.RideModels[ride.model];
            ScreenKit.Plate(page, -PageW / 2 + 34, PageH / 2 - 60, 6, 56, chosen, 3);
            ScreenKit.Txt(page, "Kadir Usta'nın atölyesi", 24, PageH / 2 - 46, PageW - 96, 34, 27, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(page, m.Name, 24, PageH / 2 - 78, PageW - 96, 26, 20, soft, TextAnchor.MiddleLeft, true);
            Show(0);
        }

        /// <summary>Sayfa değiştirir: 0 boya, 1 şerit, 2 plaka, 3 neon, 4 tamir.</summary>
        internal void Show(int to)
        {
            int was = tab;
            tab = to;
            if (tab == 2)
            {
                // Plakaya yakından bakılır; arabada tabla arkasını döner.
                if (Car) (rise, far) = (7, 4.4f);
                else (turn, rise, far) = (157, 10, 2.35f);
                CityWorks.Current.Table.localRotation = Quaternion.Euler(0, Car ? 171 : 0, 0);
            }
            else if (was == 2) Rest();
            Draw();
        }

        void Draw()
        {
            if (body) { body.gameObject.SetActive(false); Destroy(body.gameObject); }
            body = ScreenKit.Node(page, 0, 0, PageW, PageH, "Sayfa");
            const float bw = 94;
            for (int i = 0; i < tabs.Length; i++)
            {
                int to = i;
                // Bisiklette ve scooter'da plaka yoktur.
                if (i == 2 && !Model.Plated) continue;
                float x = Model.Plated ? (i - 2) * (bw + 6) : ((i > 2 ? i - 1 : i) - 1.5f) * (bw + 6);
                ScreenKit.Btn(body, x, PageH / 2 - 134, bw, 50, i == 1 && Car ? "Jant" : tabs[i], i == tab ? chosen : tile, () => Show(to), 19, 14);
            }
            float top = PageH / 2 - 190;
            if (tab == 0) Swatches(top, "Gövde boyası", CareerState.RidePaints, look.Paint, CareerState.PaintPrice(ride.model), Motor.PaintOf(ride.model, default), "Fabrika rengi", i => look.Paint = i);
            else if (tab == 1) Swatches(top, Car ? "Jant rengi" : "Şerit rengi", CareerState.RidePaints, look.Stripe, CareerState.StripePrice(ride.model), Motor.StripeOf(ride.model, default), Car ? "Fabrika jantı" : "Fabrika şeridi", i => look.Stripe = i);
            else if (tab == 2) PlatePage(top);
            else if (tab == 3) Swatches(top, "Alttan neon", CareerState.RideNeons, look.Neon, CareerState.NeonPrice(ride.model), 0x3A3F48, "Neon yok", i => look.Neon = i, "Gece yere renkli ışık vurur. Sökmesi bedava.");
            else MendPage(top);
            Foot();
        }

        // Renk kareleri: ilki fabrika hâli, seçilenin çevresi parlar.
        void Swatches(float top, string title, (string Name, int Rgb)[] list, int now, int price, int factory, string none, Action<int> set, string note = null)
        {
            ScreenKit.Txt(body, title, -90, top - 6, PageW - 250, 32, 24, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(body, ScreenKit.Cash(price), 150, top - 6, 180, 32, 24, gold, TextAnchor.MiddleRight, true);
            const int columns = 4;
            const float w = 112, h = 82, stepX = 122, stepY = 112;
            for (int i = 0; i <= list.Length; i++)
            {
                int pick = i;
                float x = (i % columns - 1.5f) * stepX, y = top - 76 - i / columns * stepY;
                int rgb = i == 0 ? factory : list[i - 1].Rgb;
                bool on = i == now;
                var c = StreetKit.Rgb(rgb);
                var b = ScreenKit.Plate(body, x, y, w, h, c, 16, .25f);
                b.raycastTarget = true;
                ScreenKit.Rim(b.transform, on ? Color.white : new Color(1, 1, 1, .22f), 16, on ? 4 : 1.5f);
                if (on)
                {
                    var mark = ScreenKit.Plate(b.transform, w / 2 - 16, h / 2 - 16, 26, 26, good, 13);
                    ScreenKit.Txt(mark.transform, "✓", 0, 0, 26, 26, 17, new Color(.05f, .16f, .08f), heavy: true);
                }
                if (i == 0) ScreenKit.Txt(b.transform, "Fabrika", 0, 0, w - 10, 26, 17, c.grayscale > .55f ? new Color(.1f, .1f, .12f) : Color.white, heavy: true);
                Tap.On(b, () => { set(pick); Changed(); }, null);
                ScreenKit.Txt(body, i == 0 ? none : list[i - 1].Name, x, y - h / 2 - 13, stepX - 4, 22, 15, on ? Color.white : soft, heavy: on);
            }
            if (note != null) ScreenKit.Txt(body, note, 0, top - 76 - (list.Length / columns + 1) * stepY + 14, PageW - 70, 28, 18, soft);
        }

        void PlatePage(float top)
        {
            string factory = CareerState.RideModels[ride.model].Plate;
            ScreenKit.Txt(body, "Plaka yazısı", -90, top - 6, PageW - 250, 32, 24, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(body, ScreenKit.Cash(CareerState.PlatePrice), 150, top - 6, 180, 32, 24, gold, TextAnchor.MiddleRight, true);
            var plate = ScreenKit.Plate(body, 0, top - 104, 440, 112, new Color(.95f, .95f, .93f), 14);
            ScreenKit.Rim(plate.transform, new Color(.08f, .08f, .10f), 14, 4);
            var blue = ScreenKit.Plate(plate.transform, -198, 0, 36, 100, ScreenKit.Hex("1D4AA8"), 6);
            ScreenKit.Txt(blue.transform, "RC", 0, -30, 34, 24, 17, Color.white, heavy: true);
            var big = ScreenKit.Txt(plate.transform, CareerState.CleanPlate(look.Plate) ?? factory, 18, 0, 376, 96, 62, new Color(.07f, .07f, .09f), heavy: true).Plain();
            // Yazı alanı: harfler yazıldıkça levha ve araç değişir.
            var box = ScreenKit.Plate(body, 0, top - 212, 440, 60, tile, 14);
            box.raycastTarget = true;
            ScreenKit.Rim(box.transform, new Color(1, 1, 1, .3f), 14, 1.5f);
            var typed = ScreenKit.Txt(box.transform, "", 0, 0, 410, 50, 27, Color.white, heavy: true, fit: false).Plain();
            var field = box.gameObject.AddComponent<InputField>();
            field.targetGraphic = box;
            field.textComponent = typed;
            field.placeholder = ScreenKit.Txt(box.transform, "Buraya yaz", 0, 0, 410, 50, 22, soft);
            field.characterLimit = CareerState.PlateLength;
            field.customCaretColor = true;
            field.caretColor = Color.white;
            field.text = string.IsNullOrEmpty(look.Plate) ? "" : look.Plate;
            field.onValueChanged.AddListener(text =>
            {
                look.Plate = CareerState.CleanPlate(text);
                if (look.Plate == factory) look.Plate = null;
                big.text = look.Plate ?? factory;
                Changed(false);
            });
            ScreenKit.Txt(body, $"En az 2, en çok {CareerState.PlateLength} harf ve rakam", 0, top - 262, 440, 28, 18, soft);
            ScreenKit.Btn(body, -114, top - 318, 212, 54, "Rastgele", tile, () => { field.text = Chance(); }, 20, 14);
            ScreenKit.Btn(body, 114, top - 318, 212, 54, "Fabrika plakası", tile, () => { field.text = ""; }, 20, 14);
        }

        // Şans plakası: il kodu, iki üç harf ve sayı.
        static string Chance()
        {
            const string letters = "ABCDEFGHJKLMNPRSTUVYZ";
            string mid = "";
            int n = UnityEngine.Random.Range(2, 4);
            for (int i = 0; i < n; i++) mid += letters[UnityEngine.Random.Range(0, letters.Length)];
            return $"{UnityEngine.Random.Range(1, 82):00} {mid} {(n == 3 ? UnityEngine.Random.Range(10, 99) : UnityEngine.Random.Range(100, 999))}"[..CareerState.PlateLength].TrimEnd();
        }

        void MendPage(float top)
        {
            int price = CareerState.RepairPrice(ride);
            float whole = 1 - ride.wear / 100;
            ScreenKit.Txt(body, $"{Model.Name}: sağlamlığı", 0, top - 6, PageW - 70, 32, 24, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Plate(body, 0, top - 56, 460, 30, new Color(1, 1, 1, .10f), 10);
            if (whole > .03f) ScreenKit.Plate(body, -230 + 230 * whole, top - 56, 460 * whole, 30, whole > .6f ? ScreenKit.Hex("5BC46B") : whole > .3f ? ScreenKit.Hex("E8B23A") : ScreenKit.Hex("E0523E"), 10);
            ScreenKit.Txt(body, $"%{Mathf.RoundToInt(whole * 100)}", 0, top - 56, 200, 28, 19, Color.white, heavy: true);
            ScreenKit.Txt(body, Model.Range == 0 ? $"{ride.metres / 1000:N1} km yaptı" : Model.Petrol ? $"Depo %{Mathf.RoundToInt(CareerState.Fuel(ride))}   ·   {ride.metres / 1000:N1} km yaptı" : $"Pil %{Mathf.RoundToInt(CareerState.Fuel(ride))}   ·   {ride.metres / 1000:N1} km yaptı", 0, top - 100, 460, 28, 19, soft);
            ScreenKit.Btn(body, 0, top - 164, 460, 62, price == 0 ? "Tamire gerek yok" : $"Tamir et   {ScreenKit.Cash(price)}", ScreenKit.Hex("2F7A4A"), () =>
            {
                if (!S.RepairRide(ride)) { Tell("Paran tamire yetmiyor.", true); return; }
                CityWorks.Current.Play(CitySounds.Wrench, .5f);
                runner.MoneyChanged();
                CareerMode.Save();
                Tell($"{Model.Name} yeni gibi oldu.");
                Draw();
            }, 23, 16).Enabled = price > 0;
        }

        // Alt: seçilen işler, toplam ve iki düğme.
        void Foot()
        {
            if (foot) { foot.gameObject.SetActive(false); Destroy(foot.gameObject); }
            foot = ScreenKit.Node(page, 0, -PageH / 2 + 104, PageW, 200, "Toplam");
            var was = new RideLook(ride);
            var jobs = new List<string>();
            if (look.Paint != was.Paint) jobs.Add("boya");
            if (look.Stripe != was.Stripe) jobs.Add(Car ? "jant" : "şerit");
            if ((look.Plate ?? "") != (was.Plate ?? "")) jobs.Add("plaka");
            if (look.Neon != was.Neon) jobs.Add(look.Neon == 0 ? "neon sökme" : "neon");
            int price = CareerState.WorkshopPrice(ride, look);
            bool can = jobs.Count > 0 && S.Money >= price;
            ScreenKit.Plate(foot, 0, 84, PageW - 60, 2, new Color(1, 1, 1, .12f), 0);
            for (int i = 0; i < jobs.Count; i++) jobs[i] = Lang.T(jobs[i]);
            string list = string.Join(", ", jobs);
            ScreenKit.Txt(foot, jobs.Count == 0 ? "Bir şey seçmedin" : char.ToUpper(list[0]) + list[1..], -70, 56, PageW - 210, 28, 20, jobs.Count == 0 ? soft : Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(foot, ScreenKit.Cash(price), 164, 56, 150, 30, 25, S.Money >= price ? gold : bad, TextAnchor.MiddleRight, true);
            ScreenKit.Txt(foot, "Cebinde " + ScreenKit.Cash(S.Money), 0, 26, PageW - 70, 24, 18, soft, TextAnchor.MiddleLeft);
            ScreenKit.Btn(foot, -80, -34, 300, 64, jobs.Count > 0 && S.Money < price ? "Paran yetmiyor" : "Yaptır", ScreenKit.Hex("2F7A4A"), Do, 25, 18).Enabled = can;
            ScreenKit.Btn(foot, 158, -34, 160, 64, "Çık", ScreenKit.Hex("5A3038"), Leave, 23, 18);
        }

        // Seçim değişti: araç yeniden kurulur. sheet: karelerin işareti de yenilenir (yazı yazılırken alan bozulmasın).
        void Changed(bool sheet = true)
        {
            stale = true;
            buildAt = Time.unscaledTime + (sheet ? 0 : .15f);
            if (sheet) Draw(); else Foot();
        }

        /// <summary>Sınama: görünüşü doğrudan verir.</summary>
        internal void Try(RideLook to) { look = to; Changed(); }

        void Tell(string text, bool wrong = false)
        {
            say.transform.parent.gameObject.SetActive(true);
            say.text = text;
            say.color = wrong ? bad : Color.white;
            sayUntil = Time.unscaledTime + 3.2f;
            if (wrong) ScreenSound.Play("hata", .5f);
        }

        // ---------- İş ----------

        internal void Do() { if (!working) StartCoroutine(Work()); }

        IEnumerator Work()
        {
            var was = new RideLook(ride);
            int price = CareerState.WorkshopPrice(ride, look);
            if (!S.Restyle(ride, look)) { Tell(S.Money < price ? "Paran yetmiyor." : "Önce bir şey seç.", true); yield break; }
            look = new RideLook(ride);
            working = true;
            runner.MoneyChanged();
            var veil = canvas.gameObject.AddComponent<CanvasGroup>();
            veil.interactable = false;
            // Boya: araç eski rengiyle görünür, sis içinde yenisi çıkar.
            if (look.Paint != was.Paint || look.Stripe != was.Stripe)
            {
                var now = look;
                look = new RideLook { Paint = was.Paint, Stripe = was.Stripe, Neon = was.Neon, Plate = was.Plate };
                Build();
                CityWorks.Current.Play(CitySounds.Spray, .5f);
                var mist = Mist(Motor.PaintOf(ride.model, now));
                yield return new WaitForSecondsRealtime(.95f);
                look = now;
                look.Neon = was.Neon;
                Build();
                yield return new WaitForSecondsRealtime(.9f);
                look = now;
                Destroy(mist.gameObject, 2);
            }
            Build();
            if (look.Neon != was.Neon && look.Neon > 0)
            {
                CityWorks.Current.Play(CitySounds.Zap, .5f);
                foreach (float wait in new[] { .08f, .09f, .07f, .12f }) { shown.Neon(false); yield return new WaitForSecondsRealtime(wait); shown.Neon(true); yield return new WaitForSecondsRealtime(wait); }
            }
            if (!string.Equals(look.Plate ?? "", was.Plate ?? "")) CityWorks.Current.Play(CitySounds.Clunk, .7f);
            working = false;
            Destroy(veil);
            TownLife.Current?.LookChanged();
            CareerMode.Save();
            Tell("Kadir Usta: “Hayırlı olsun, tertemiz oldu.”");
            Draw();
        }

        // Aracın çevresinde boya sisi.
        Transform Mist(int rgb)
        {
            var root = Shapes.Root(CityWorks.Current.Table.parent, "Boya sisi", new Vector3(0, .65f, 0));
            root.gameObject.layer = StreetBuilder.Outside;
            var p = root.gameObject.AddComponent<ParticleSystem>();
            p.Stop();
            var main = p.main;
            main.duration = 1.5f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.1f, .5f);
            main.startSize = new ParticleSystem.MinMaxCurve(.45f, 1.0f);
            main.startColor = new Color(1, 1, 1, .55f);
            main.maxParticles = Car ? 340 : 160;
            var emission = p.emission;
            emission.rateOverTime = Car ? 200 : 85;
            var shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = Car ? new Vector3(2.2f, 1.0f, 4.6f) : new Vector3(1.0f, .7f, 1.9f);
            var fade = p.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(0, 1) });
            fade.color = g;
            var r = p.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Motor.Pool(rgb);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p.Play();
            return root;
        }
    }
}
