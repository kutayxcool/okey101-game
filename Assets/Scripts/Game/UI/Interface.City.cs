using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // RichCity'nin arayüzü: köşe haritası, yol tarifi, hız göstergesi ve Veysel Usta'nın defteri.
    public sealed partial class Interface
    {
        CityHud cityHud;
        internal CityHud City => cityHud;

        void BuildCity()
        {
            cityHud = CityHud.Create(this, careerRoot, careerRunner);
            JobCard = JobHud.Create(this, careerRoot);
            RaceHud.Create(this, careerRoot);
            TodoList = TodoHud.Create(this, careerRoot);
        }
        internal TodoHud TodoList { get; private set; }
        internal JobHud JobCard { get; private set; }

        internal static RectTransform CityRect(Transform p, float x, float y, float w, float h) => Rect(p, x, y, w, h);
        internal static RectTransform CitySurface(Transform p, float x, float y, float w, float h, string color, int radius, string rim) => Surface(p, x, y, w, h, color, radius, rim, gradient: .04f);
        internal Text CityLabel(Transform p, string text, float x, float y, int size, float w, string color, float h, FontStyle style = FontStyle.Normal) => Label(p, text, x, y, size, w, color, h, style);
        internal static Color CityColor(string hex) => ColorOf(hex);
        internal bool CityHidden => CareerMode.AtTable || finale || DecorEditor.Current || CityGarage.Current || !CareerMode.State.Running;

        // ---------- Açılış: şehir kurulurken ----------

        RectTransform cityLoad, cityBar;
        Text cityLine;
        readonly List<(CareerPlace place, RectTransform pin, Text name)> cityPins = new();

        /// <summary>Önce yükleme ekranı çizilir, uzun iş ondan sonra başlar.</summary>
        void Soon(System.Action go)
        {
            CityLoading(0, "Sokağın kuruluyor", _ => false);
            app.StartCoroutine(Wait());
            System.Collections.IEnumerator Wait()
            {
                for (int i = 0; i < 3; i++) yield return null;
                go();
            }
        }

        /// <summary>RichCity'nin haritası üstünde yükleme: kurulan semtlerin iğnesi yanar.</summary>
        internal void CityLoading(float part, string line, System.Predicate<CareerPlace> ready)
        {
            const float MapH = 640, BarW = 360;
            float mapW = MapH * CityMap.Wide / CityMap.Tall;
            if (!cityLoad)
            {
                cityPins.Clear();
                cityLoad = Box(canvas, 0, 0, 0, 0, "0B1118FF");
                Stretch(cityLoad);
                cityLoad.gameObject.name = "Şehir yükleniyor";
                cityLoad.GetComponent<Image>().raycastTarget = true;
                cityLoad.gameObject.AddComponent<CanvasGroup>();
                var frame = Surface(cityLoad, -230, 0, mapW + 14, MapH + 14, "05080CFF", radius: 14, rimHex: "FFFFFF22", gradient: 0);
                var pic = Rect(frame, 0, 0, mapW, MapH).gameObject.AddComponent<RawImage>();
                pic.texture = CityMap.Picture;
                pic.raycastTarget = false;
                foreach (var s in RichCity.Spots)
                {
                    var u = CityMap.At(s.X, s.Z);
                    var pin = Surface(pic.transform, (u.x - .5f) * mapW, (u.y - .5f) * MapH, 15, 15, s.Color.ToString("X6"), radius: 7, rimHex: "FFFFFFFF", gradient: 0);
                    bool left = u.x > .55f;
                    var name = Label(pic.transform, s.Name, (u.x - .5f) * mapW + (left ? -84 : 84), (u.y - .5f) * MapH, 15, 146, "FFFFFF", 22, FontStyle.Bold);
                    name.alignment = left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                    var dark = name.gameObject.AddComponent<Shadow>();
                    dark.effectColor = new Color(0, 0, 0, .8f);
                    dark.effectDistance = new Vector2(1.2f, -1.2f);
                    cityPins.Add((s.District, pin, name));
                }
                Label(cityLoad, "RichCity", 280, 92, 64, 440, "F2C14E", 80, FontStyle.Bold);
                var note = Label(cityLoad, "Bütün semtler tek şehirde. Yürü, motora bin ya da durağa in; mekânlar arasında ekran kararmaz.", 280, 14, 20, 440, "C9D2DA", 80);
                note.horizontalOverflow = HorizontalWrapMode.Wrap;
                cityLine = Label(cityLoad, "", 280, -62, 20, 400, "FFFFFF", 30, FontStyle.Bold);
                Box(cityLoad, 280, -92, BarW, 8, "FFFFFF22");
                cityBar = Box(cityLoad, 280, -92, 8, 8, "F2C14E");
            }
            cityLoad.SetAsLastSibling();
            cityLine.text = line;
            float w = Mathf.Max(8, BarW * part);
            cityBar.sizeDelta = new Vector2(w, 8);
            cityBar.anchoredPosition = new Vector2(280 - (BarW - w) / 2, -92);
            foreach (var (place, pin, name) in cityPins) { bool on = ready(place); pin.gameObject.SetActive(on); name.gameObject.SetActive(on); }
        }

        /// <summary>Şehir hazır: yükleme ekranı yumuşakça kalkar.</summary>
        internal System.Collections.IEnumerator CityLoaded()
        {
            if (!cityLoad) yield break;
            var group = cityLoad.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            for (float t = 1; t > 0; t -= Mathf.Min(Time.unscaledDeltaTime, .05f) / .7f)
            {
                if (!group) yield break;
                group.alpha = t;
                yield return null;
            }
            CityLoadGone();
        }
        internal void CityLoadGone() { if (cityLoad) UnityEngine.Object.Destroy(cityLoad.gameObject); cityLoad = null; }

        // ---------- Veysel Usta ve Altın Galeri ----------

        static readonly int[][] shelves = { new[] { 0, 1, 2 }, new[] { 3, 4 }, new[] { 5, 6 }, new[] { 7, 8, 9 } };
        static readonly string[] shelfNames = { "Motorlar", "Bisiklet ve scooter", "Arabalar" };

        /// <summary>Aracın hâli tek satırda: hasar, depo ya da pil, istenirse yaptığı yol.</summary>
        static string RideState(RideData own, bool road = false)
        {
            var m = CareerState.RideModels[own.model];
            int hurt = Mathf.RoundToInt(own.wear), left = Mathf.RoundToInt(CareerState.Fuel(own));
            string km = $"{own.metres / 1000:N1}";
            if (m.Range == 0) return road ? $"Hasar %{hurt}  ·  {km} km" : $"Hasar %{hurt}";
            if (m.Petrol) return road ? $"Hasar %{hurt}  ·  Depo %{left}  ·  {km} km" : $"Hasar %{hurt}  ·  Depo %{left}";
            return road ? $"Hasar %{hurt}  ·  Pil %{left}  ·  {km} km" : $"Hasar %{hurt}  ·  Pil %{left}";
        }

        /// <summary>Satıcının defteri: araçların fiyatı, alınmışlarsa tamiri ve geri satışı. Veysel Usta'da motor, hafif araç ve ikinci el araba
        /// sayfaları, Altın Galeri'de sıfır arabalar vardır. pick: önce gösterilecek araç; plain: yalnız sayfayı açar, işaretlemez.</summary>
        internal void YardPanel(int pick = -1, int sure = -1, bool plain = false)
        {
            var s = CareerMode.State;
            int shelf = pick < 0 ? 0 : System.Array.FindIndex(shelves, o => System.Array.IndexOf(o, pick) >= 0);
            bool lux = shelf == 3;
            if (plain) pick = -1;
            float high = lux ? 650 : 710, mid = lux ? -52 : -78, top = high / 2;
            var p = CareerPaper(900, high, lux ? "Altın Galeri" : "Veysel Usta", CloseCareerPage);
            CareerLine(p, lux ? "“Buyurun, kahveniz geliyor. Anahtarlar masada, dilediğinize oturun.”" : s.Rides.Count == 0 ? "“İlk motorun mu? Serçe'den şaşma, üstünde öğrenirsin.”" : "“Getir bir bakayım, sesi hoşuma gitmedi.”", top - 111, 20, 760, NotebookInk, FontStyle.Italic);
            CareerLine(p, $"Cebinde {Cash(s.Money)}", top - 141, 19, 760, NotebookGreen, FontStyle.Bold);
            if (!lux)
                for (int i = 0; i < shelfNames.Length; i++)
                {
                    int to = shelves[i][0];
                    Action(p, shelfNames[i], top - 184, () => YardPanel(to, -1, true), x: 14 + (i - 1) * 250, w: 236, bg: i == shelf ? Crimson : Walnut, h: 38, fontSize: 17);
                }
            var shown = shelves[shelf];
            for (int i = 0; i < shown.Length; i++)
            {
                int model = shown[i];
                var m = CareerState.RideModels[model];
                var own = s.RideOf(model);
                float x = 14 + (i - (shown.Length - 1) / 2f) * 270;
                var card = Surface(p, x, mid, 258, 424, model == pick ? "FFF3CF66" : "FFFFFF26", radius: 12, rimHex: model == pick ? "A8231B99" : "6B513866", gradient: .02f);
                var frame = Surface(card, 0, 134, 240, 142, "3A2716FF", radius: 8, rimHex: null, gradient: .06f);
                var pic = Rect(frame, 0, 0, 232, 134).gameObject.AddComponent<RawImage>();
                pic.texture = own == null ? MotorArt.Of(model) : MotorArt.Of(own);
                pic.uvRect = new UnityEngine.Rect(0, .065f, 1, .87f);
                pic.raycastTarget = false;
                NoteLabel(card, m.Name, 0, 46, 25, 236, NotebookRed, 34, FontStyle.Bold);
                var note = NoteLabel(card, m.Note, 0, 1, 16, 230, NotebookInk, 50, FontStyle.Italic);
                note.horizontalOverflow = HorizontalWrapMode.Wrap;
                note.verticalOverflow = VerticalWrapMode.Overflow;
                note.lineSpacing = .82f;
                NoteLabel(card, $"En çok {m.Kmh} km/sa", 0, -40, 18, 232, NotebookDeep, 26, FontStyle.Bold);
                // Hız çubuğu: bütün araçlar aynı ölçekte.
                const float Fastest = 48;
                Box(card, 0, -60, 200, 7, "6B513844");
                var bar = Box(card, 0, -60, 200 * m.Top / Fastest, 7, "A8231BCC");
                bar.anchoredPosition = new Vector2(-100 + 100 * m.Top / Fastest, -60);
                if (own == null)
                {
                    NoteLabel(card, Cash(s.RidePrice(model)), 0, -92, 28, 232, NotebookDeep, 36, FontStyle.Bold);
                    bool can = s.Money >= s.RidePrice(model);
                    NoteLabel(card, !can ? $"{Cash(s.RidePrice(model) - s.Money)} daha lazım" : lux ? "Kapının önünde hazır bekler" : "Kaldırımda hazır bekler", 0, -124, 16, 232, can ? NotebookGreen : NotebookRed, 24);
                    var buy = Action(card, "Satın Al", -168, () =>
                    {
                        var (hx, hz, yaw) = lux ? CityGallery.Handover(model) : CityYard.Handover(model);
                        if (!s.BuyRide(model, hx, hz, yaw, out var why)) { Toast(why); return; }
                        CityRides.Current.Refresh();
                        TownLife.Current?.LookChanged();
                        careerRunner.MoneyChanged();
                        CloseCareerPage();
                        Toast(lux ? $"{m.Name} artık senin. Kapının önünde bekliyor, E ile bin." : $"{m.Name} artık senin. Kaldırımda bekliyor, E ile bin.");
                    }, x: 0, w: 200, bg: Pine, h: 44, fontSize: 18);
                    buy.interactable = can;
                    continue;
                }
                int fix = CareerState.RepairPrice(own), back = CareerState.ResalePrice(own);
                NoteLabel(card, RideState(own, true), 0, -88, 17, 236, own.wear >= 40 ? NotebookRed : NotebookGreen, 26, FontStyle.Bold);
                var mend = Action(card, fix == 0 ? "Tamire gerek yok" : $"Tamir et  {Cash(fix)}", -128, () =>
                {
                    if (!s.RepairRide(own)) return;
                    careerRunner.MoneyChanged();
                    YardPanel(model);
                    Toast($"{m.Name} yeni gibi oldu.");
                }, x: 0, w: 216, bg: Pine, h: 42, fontSize: 17);
                mend.interactable = fix > 0 && s.Money >= fix;
                Action(card, sure == model ? $"Emin misin? {Cash(back)}" : $"Geri sat  {Cash(back)}", -178, () =>
                {
                    if (sure != model) { YardPanel(model, model); return; }
                    if (!s.SellRide(own)) return;
                    CityRides.Current.Refresh();
                    TownLife.Current?.LookChanged();
                    careerRunner.MoneyChanged();
                    YardPanel(model);
                }, x: 0, w: 216, bg: sure == model ? Crimson : Walnut, h: 42, fontSize: 17);
            }
            Action(p, "Kapat", 37 - top, CloseCareerPage, x: 14, w: 180, bg: Crimson, h: 40, fontSize: 17);
        }
    }

    /// <summary>Sol alttaki köşe haritası: yönümüze döner, hedefe giden yolu çizer; motordayken hızı, motorun sağlamlığını ve depoyu gösterir.</summary>
    internal sealed class CityHud : MonoBehaviour
    {
        const float W = 236, H = 190; // çizim ölçüsü; ekrandaki boyu Fit verir
        const float Small = .74f;
        Interface ui;
        CareerRunner runner;
        RectTransform panel, world, picture, me, goal, speed, wear, tank, tankBack;
        Text tankName;
        Text street, kmh, way;
        readonly List<Image> lines = new();
        readonly Dictionary<object, RectTransform> pins = new();
        readonly HashSet<object> used = new();
        readonly List<object> spare = new();
        static Sprite round, arrow;
        float zoom = 1.6f, nameAt;
        Transform beam;
        CareerState S => CareerMode.State;

        internal bool Shown => panel.gameObject.activeSelf;
        internal string Street => street.text;

        internal static CityHud Create(Interface ui, Transform root, CareerRunner runner)
        {
            var holder = Interface.CityRect(root, 0, 0, 0, 0);
            holder.gameObject.name = "Köşe haritası";
            holder.anchorMin = holder.anchorMax = Vector2.zero;
            var hud = holder.gameObject.AddComponent<CityHud>();
            (hud.ui, hud.runner) = (ui, runner);
            hud.Make(holder);
            return hud;
        }

        void OnDestroy() { if (beam) Destroy(beam.gameObject); CityMap.Forget(); }

        void Make(RectTransform holder)
        {
            panel = Interface.CitySurface(holder, 14 + W / 2, 14 + H / 2 + 28, W + 6, H + 6, "0A0E0C96", 14, "FFFFFF14");
            var window = Interface.CityRect(panel, 0, 0, W, H);
            var mask = window.gameObject.AddComponent<Image>();
            mask.sprite = MenuVisuals.RoundedFill(11, 0);
            mask.type = Image.Type.Sliced;
            mask.color = Interface.CityColor("26342EFF");
            mask.raycastTarget = false;
            window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            world = Interface.CityRect(window, 0, -34, 0, 0);
            picture = Interface.CityRect(world, 0, 0, 10, 10);
            var raw = picture.gameObject.AddComponent<RawImage>();
            raw.texture = CityMap.Picture;
            raw.raycastTarget = false;
            me = Pin(window, "FFFFFF", 26, null, Arrow);
            me.anchoredPosition = new Vector2(0, -34);
            goal = Pin(world, "F2B81C", 22, "", Round);
            goal.gameObject.SetActive(false);
            // Sokak adı şeridi.
            var strip = Interface.CitySurface(holder, 14 + W / 2, 14 + 11, W + 6, 24, "0A0E0C96", 9, "FFFFFF14");
            street = ui.CityLabel(strip, "", 0, 0, 13, W - 12, "EEE9E0", 22, FontStyle.Bold);
            street.alignment = TextAnchor.MiddleLeft;
            way = ui.CityLabel(strip, "", 0, 0, 13, W - 12, "F2C84A", 22, FontStyle.Bold);
            way.alignment = TextAnchor.MiddleRight;
            // Hız kartı haritanın üstünde; alttaki tuş yazısına değmez.
            speed = Interface.CitySurface(holder, 14 + 60, 14 + 28 + H + 8 + 6 + 50, 120, 100, "0A0E0C96", 12, "FFFFFF14");
            kmh = ui.CityLabel(speed, "0", 0, 26, 34, 112, "FFFFFF", 42, FontStyle.Bold);
            kmh.alignment = TextAnchor.MiddleCenter;
            var unit = ui.CityLabel(speed, "km/sa", 0, 2, 12, 112, "B5AEA2", 18);
            unit.alignment = TextAnchor.MiddleCenter;
            foreach (var (name, y) in new[] { ("Gövde", WearY), ("Yakıt", TankY) })
            {
                var t = ui.CityLabel(speed, name, -32, y, 11, 44, "D8D2C6", 16, FontStyle.Bold);
                t.alignment = TextAnchor.MiddleLeft;
                (tankBack, tankName) = (Bar(speed, y, "FFFFFF26"), t); // son dönen yakıtın satırı
            }
            wear = Bar(speed, WearY, "5BC46B");
            tank = Bar(speed, TankY, "5BC46B");
            holder.SetAsFirstSibling();
        }

        const float WearY = -19, TankY = -35, BarX = 23, BarW = 58;
        static RectTransform Bar(Transform p, float y, string color)
        {
            var r = Interface.CityRect(p, BarX, y, BarW, 6);
            var i = r.gameObject.AddComponent<Image>();
            i.color = Interface.CityColor(color);
            i.raycastTarget = false;
            return r;
        }

        static Sprite Round => round ? round : round = Draw((x, y) => Mathf.Clamp01((.47f - Mathf.Sqrt(x * x + y * y)) * 64));
        // Yön oku: ucu yukarıda, arkası içe girik.
        static Sprite Arrow => arrow ? arrow : arrow = Draw((x, y) =>
        {
            float half = (.46f - y) * .42f, notch = -.42f + Mathf.Max(0, .22f - Mathf.Abs(x)) * .75f;
            return Mathf.Clamp01(Mathf.Min(half - Mathf.Abs(x), y - notch) * 64);
        });

        static Sprite Draw(System.Func<float, float, float> alpha)
        {
            const int N = 64;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) t.SetPixel(x, y, new Color(1, 1, 1, alpha((x + .5f) / N - .5f, (y + .5f) / N - .5f)));
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(.5f, .5f));
        }

        // Beyaz çerçeveli iğne; letter null ise yalnız şekil.
        RectTransform Pin(Transform p, string color, float size, string letter, Sprite shape)
        {
            var r = Interface.CityRect(p, 0, 0, size, size);
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = shape;
            i.raycastTarget = false;
            if (letter == null)
            {
                i.color = Interface.CityColor(color);
                var edge = r.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color(0, 0, 0, .75f);
                edge.effectDistance = new Vector2(1.4f, 1.4f);
                return r;
            }
            var fill = Interface.CityRect(r, 0, 0, size - 4, size - 4).gameObject.AddComponent<Image>();
            fill.sprite = shape;
            fill.color = Interface.CityColor(color);
            fill.raycastTarget = false;
            var t = ui.CityLabel(r, letter, 0, 0, Mathf.RoundToInt(size * .56f), size + 6, "FFFFFF", size, FontStyle.Bold);
            t.alignment = TextAnchor.MiddleCenter;
            return r;
        }

        Vector2 Px(float x, float z) => new((x - CityMap.X0) * zoom, (z - CityMap.Z0) * zoom);

        void LateUpdate()
        {
            transform.localScale = Vector3.one * (Small * GraphicsLook.HudScale);
            bool riding = CityRides.Riding != null;
            var root = HouseMode.Root;
            bool on = root && runner.Places != null && runner.Places.Joined && !ui.CityHidden && (riding || !CareerRunner.InFlat) && Outdoors();
            if (panel.gameObject.activeSelf != on)
            {
                panel.gameObject.SetActive(on);
                street.transform.parent.gameObject.SetActive(on);
            }
            if (speed.gameObject.activeSelf != (on && riding)) speed.gameObject.SetActive(on && riding);
            Beam(on);
            if (!on) return;
            var p = root.InverseTransformPoint(HouseMode.Walker.transform.position);
            float heading = riding ? CityRides.Current.Heading : HouseMode.Eye.transform.eulerAngles.y;
            float fast = riding ? Mathf.InverseLerp(3, 24, Mathf.Abs(CityRides.Current.Speed)) : 0;
            zoom = Mathf.Lerp(zoom, Mathf.Lerp(1.75f, 1.15f, fast), 1 - Mathf.Exp(-Time.unscaledDeltaTime * 2));
            world.localEulerAngles = new Vector3(0, 0, heading);
            var here = Px(p.x, p.z);
            picture.sizeDelta = new Vector2(CityMap.Wide, CityMap.Tall) * zoom;
            picture.anchoredPosition = picture.sizeDelta / 2 - here;
            if (CityMap.Track(p) && !CityJobs.Owns && !CityRace.On)
            {
                ui.Toast($"Geldin: {CityMap.GoalName}");
                CityMap.Forget();
            }
            Route(here);
            Pins(here, heading);
            if (Time.unscaledTime > nameAt)
            {
                nameAt = Time.unscaledTime + .25f;
                street.text = CityBazaar.Over(p) ? "Kapalı Çarşı" : CityDepots.Over(p) ? "Depolar" : CityHill.Over(p) && RichCity.NameAt(p.x, p.z) == null ? "Eski Yokuş" : CityStation.Over(p) ? "Benzinlik" : CityWorks.Over(p) ? "Sanayi Sitesi" : CityHospital.Over(p) ? "Hastane" : CityGallery.Over(p) ? "Altın Galeri" : CityHarbour.Over(p) ? "Balıkçı Limanı" : CityTaxi.Over(p) ? "Fener Taksi" : CityEstate.Over(p) ? "RichCity Emlak" : CityHomes.Over(p, out var home) ? CareerState.Homes[(int)home].Name : RichCity.NameAt(p.x, p.z) ?? runner.Places.Current switch { CareerPlace.Meydan => "Çınaraltı Meydanı", CareerPlace.Beylerbeyi => "Beylerbeyi", CareerPlace.RiskRich => "Risk - Rich", CareerPlace.Fener => "Fener Burnu", _ => "Bizim Sokak" };
                way.text = CityMap.GoalName == null ? "" : CityMap.Left >= 1000 ? $"{CityMap.Left / 1000:N1} km" : $"{Mathf.RoundToInt(CityMap.Left / 10) * 10} m";
            }
            if (!riding) return;
            kmh.text = Mathf.RoundToInt(CityRides.Current.Kmh).ToString();
            Level(wear, WearY, 1 - CityRides.Riding.wear / 100, .6f, .3f);
            // Bisiklette yakıt satırı yoktur, scooter'da pil yazar.
            var spec = CityRides.Current.Machine.Spec;
            bool drinks = spec.Range > 0;
            if (tank.gameObject.activeSelf != drinks) foreach (var o in new Component[] { tank, tankBack, tankName }) o.gameObject.SetActive(drinks);
            if (!drinks) return;
            string says = Lang.T(spec.Petrol ? "Yakıt" : "Pil");
            if (tankName.text != says) tankName.text = says;
            Level(tank, TankY, CityStation.Gauge(CityRides.Riding) / 100, .3f, CareerState.LowFuel / 100);
        }

        static void Level(RectTransform bar, float y, float part, float good, float low)
        {
            part = Mathf.Clamp01(part);
            bar.sizeDelta = new Vector2(BarW * part, 6);
            bar.anchoredPosition = new Vector2(BarX - BarW / 2 + BarW / 2 * part, y);
            bar.GetComponent<Image>().color = Interface.CityColor(part > good ? "5BC46B" : part > low ? "E8B23A" : "E0523E");
        }

        float outAt;
        bool outside = true;
        // Bir mekânın içindeyken harita kapanır; saniyede birkaç kez bakmak yeter.
        bool Outdoors()
        {
            if (Time.unscaledTime < outAt) return outside;
            outAt = Time.unscaledTime + .3f;
            var eye = HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position);
            return outside = runner.Places.Scene.Sky.Zone(eye) == SkyZone.Outside;
        }

        void Route(Vector2 here)
        {
            var path = CityMap.GoalName == null ? null : CityMap.Way;
            int n = path == null ? 0 : path.Count - 1;
            while (lines.Count < n)
            {
                var r = Interface.CityRect(world, 0, 0, 5, 5);
                r.SetSiblingIndex(1);
                var i = r.gameObject.AddComponent<Image>();
                i.color = Interface.CityColor("F2B81CFF");
                i.raycastTarget = false;
                lines.Add(i);
            }
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].enabled != i < n) lines[i].enabled = i < n;
                if (i >= n) continue;
                Vector2 a = Px(path[i].x, path[i].z) - here, b = Px(path[i + 1].x, path[i + 1].z) - here, d = b - a;
                var r = lines[i].rectTransform;
                r.anchoredPosition = (a + b) / 2;
                r.sizeDelta = new Vector2(5.5f, d.magnitude + 5);
                r.localEulerAngles = new Vector3(0, 0, -Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
            }
        }

        static readonly string[] letters = { "E", "B", "Ç", "V", "M", "K", "R", "F", "Y", "S", "H", "A", "L", "T", "O", "1", "2", "3", "P", "Ş", "D", "Z", "N", "C" };

        void Pins(Vector2 here, float heading)
        {
            used.Clear();
            void Put(object key, float x, float z, string color, string letter, float size, bool edge)
            {
                if (!pins.TryGetValue(key, out var r) || !r) pins[key] = r = Pin(world, color, size, letter, Round);
                used.Add(key);
                Set(r, Px(x, z) - here, heading, edge);
            }
            for (int i = 0; i < RichCity.Spots.Length; i++)
            {
                var s = RichCity.Spots[i];
                if (CityMap.GoalName == s.Name) continue;
                Put(letters[i], s.X, s.Z, s.Color.ToString("X6"), letters[i], 20, false);
            }
            foreach (var d in S.Rides) if (d != CityRides.Riding) Put(d, d.x, d.z, "2A2E34", "●", 16, false);
            if (TownLife.On)
                foreach (int m in TownLife.Current.Friends)
                    if (TownLife.Current.Person(m) is { } a && RichCity.Joined((CareerPlace)a.Pose.Place)) Put(m, a.Pose.At.x, a.Pose.At.z, "3AA0F0", TownLife.Current.NameOf(m)[..1], 20, true);
            // Yapılacak işlerin yeri ve Siyah İnci'nin açık tezgâhları.
            foreach (var t in TodoHud.Now)
            {
                if (!t.Placed || CityMap.GoalName == t.Goal) continue;
                var (mark, edge) = TodoHud.MarkOf(t);
                Put((t.Kind, t.Goal), t.X, t.Z, t.Color.ToString("X6"), mark, 20, edge);
            }
            if (S.PearlOn)
                for (int q = 0; q < CareerState.QuarterCount; q++)
                    if (S.StandOpen((Quarter)q)) Put(CareerState.PearlMen[q].Name, CareerState.PearlMen[q].X, CareerState.PearlMen[q].Z, "7A3AB0", "◆", 17, false);
            spare.Clear();
            foreach (var (k, r) in pins) if (!used.Contains(k)) spare.Add(k);
            foreach (var k in spare) { if (pins[k]) Destroy(pins[k].gameObject); pins.Remove(k); }
            bool aim = CityMap.GoalName != null;
            if (goal.gameObject.activeSelf != aim) { goal.gameObject.SetActive(aim); goal.SetAsLastSibling(); }
            if (aim) Set(goal, Px(CityMap.Goal.x, CityMap.Goal.y) - here, heading, true);
        }

        // edge: haritanın dışında kalan iğne kenarda bekler.
        static void Set(RectTransform r, Vector2 at, float heading, bool edge)
        {
            var turn = Quaternion.Euler(0, 0, heading);
            if (edge)
            {
                Vector2 seen = turn * at;
                float k = 1;
                if (Mathf.Abs(seen.x) > W / 2 - 13) k = Mathf.Min(k, (W / 2 - 13) / Mathf.Abs(seen.x));
                float up = H / 2 + 34 - 13, down = H / 2 - 34 - 13;
                if (seen.y > up) k = Mathf.Min(k, up / seen.y);
                if (seen.y < -down) k = Mathf.Min(k, down / -seen.y);
                at *= k;
            }
            r.anchoredPosition = at;
            r.localRotation = Quaternion.Inverse(turn);
        }

        // Hedefin üstünde dönen altın ok; uzaktan da seçilir.
        void Beam(bool on)
        {
            bool show = on && CityMap.GoalName != null;
            if (!show) { if (beam && beam.gameObject.activeSelf) beam.gameObject.SetActive(false); return; }
            if (!beam)
            {
                beam = Shapes.Root(HouseMode.Root, "Hedef oku");
                var gold = Shapes.Paint(0xffc030, true);
                PlaceKit.Put(beam, "Uç", PlaceKit.Turned(new Vector2(0, 0), new Vector2(170, 0), new Vector2(0, -270)), gold);
                PlaceKit.Soft(beam, new Vector3(0, .15f, 0), new Vector3(.13f, .30f, .13f), .02f, gold);
                foreach (var c in beam.GetComponentsInChildren<Collider>()) Destroy(c);
                StreetBuilder.SetLayer(beam, StreetBuilder.Outside);
            }
            if (!beam.gameObject.activeSelf) beam.gameObject.SetActive(true);
            var at = new Vector3(CityMap.Goal.x, Apartman.StreetY + .12f, CityMap.Goal.y);
            float far = Vector3.Distance(HouseMode.Eye.transform.position, HouseMode.Root.TransformPoint(at));
            beam.localPosition = at + Vector3.up * (2.5f + .12f * Mathf.Sin(Time.time * 3) + Mathf.Clamp(far - 8, 0, 90) * .04f);
            beam.localRotation = Quaternion.Euler(0, Time.time * 70, 0);
            beam.localScale = Vector3.one * Mathf.Clamp(far / 11, .9f, 7);
        }
    }
}
