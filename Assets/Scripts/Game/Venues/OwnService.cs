using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Oyuncunun kendi eliyle çalışması: demler, doldurur, tepsiyle götürür, masayı toplar, süpürür, kasayı boşaltır.
    internal sealed class OwnService : MonoBehaviour
    {
        OwnShop shop;
        CareerRunner runner;
        Venue V => shop.V;
        Interface Ui => runner.Ui;
        AudioSource sound;

        internal static OwnService Begin(OwnShop shop, CareerRunner runner)
        {
            var s = shop.gameObject.AddComponent<OwnService>();
            s.shop = shop;
            s.runner = runner;
            s.sound = HouseSounds.Source(Root(shop.Live, "Tezgâh sesi", new(shop.S + 3, 1.2f, -9.6f)));
            shop.Life.Asked = who =>
            {
                var hit = who.gameObject.AddComponent<CapsuleCollider>();
                hit.isTrigger = true;
                hit.center = new Vector3(0, .95f, 0);
                hit.height = 1.9f;
                hit.radius = .30f;
                var talk = who.gameObject.AddComponent<HouseInteractable>();
                talk.Prompt = "Konuş";
                talk.Blocked = () => s.V.Asking ? null : s.V.Troubled(VenueTrouble.Inspector) ? "Zabıta denetliyor" : "";
                talk.Use = () => s.Ui.VenueAsk(s.V);
            };
            s.Bind();
            return s;
        }

        // ---------- Bağlama ----------

        HouseInteractable Make(Transform t, System.Func<string> prompt, System.Action use, System.Func<string> blocked = null, System.Func<float> hold = null)
        {
            var a = t.GetComponent<HouseInteractable>();
            if (!a) a = t.gameObject.AddComponent<HouseInteractable>();
            a.DynamicPrompt = prompt;
            a.Use = use;
            a.Blocked = blocked;
            a.Hold = hold;
            return a;
        }

        readonly Dictionary<HouseInteractable, int> posts = new();

        /// <summary>Dükkân kurulunca ya da eşya değişince bakılan yerleri bağlar.</summary>
        internal void Bind()
        {
            posts.Clear();
            for (int i = 0; i < shop.Posts.Length; i++)
            {
                var post = shop.Posts[i];
                if (post == null) continue;
                int item = i;
                posts[Make(post.Spot, () => Verb(item) + Left(item), () => Fill(item), () => V.CanFill(item, out var why) ? null : why, () => VenueMenu.All[item].Hold)] = item;
            }
            Make(shop.Kettle.Spot, () => $"Çay demle ({Mathf.Min(V.D.stock[VenueMenu.Tea], VenueMenu.PotCups)} bardak)", Brew, KettleSays, () => 1.7f);
            Make(shop.Sink.Spot, () => "Tepsiyi boşalt", () => { V.Spill(); HouseSounds.Play(sound, HouseSounds.Cue.Scrape, .2f); }, () => V.Tray.Count == 0 ? "Evye" : null, () => .8f);
            Make(shop.Pass.Spot, () => $"Hazır olanları al ({Waiting()})", Collect, () => Waiting() == 0 ? "Hazırlananlar buraya konur" : V.Tray.Count >= Venue.TrayRoom ? "Tepsi dolu" : null);
            Make(shop.Till.Spot, () => $"Kasayı boşalt: {Interface.Cash(V.D.till)}", Till, () => V.D.till == 0 ? "Kasa boş" : null);
            if (!shop.Plate.GetComponent<BoxCollider>())
            {
                foreach (float z in new[] { .06f, OwnShop.Inner - .06f })
                {
                    var box = shop.Plate.gameObject.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    box.center = new Vector3(0, 1.58f, z);
                    box.size = new Vector3(.36f, .34f, .16f);
                }
            }
            Make(shop.Plate.transform, () => V.D.open ? "Dükkânı kapat" : "Dükkânı aç", Flip);
            foreach (var body in shop.Bodies) if (DecorShop.IsTable(body.Item.id)) BindTable(body);
        }

        void BindTable(DecorBody body)
        {
            VenueTable T() { foreach (var t in V.Tables) if (t.Item == body.Item) return t; return null; }
            Make(body.transform, () => TablePrompt(T()), () => UseTable(T(), body), () => TableSays(T()), () => TableHold(T()));
        }

        // ---------- Tezgâh ----------

        static string Verb(int item) => VenueMenu.All[item].Name + (item == VenueMenu.Doner ? " kes" : VenueMenu.All[item].At switch
        {
            Station.Fridge or Station.Case or Station.Sweets => " al",
            Station.Kitchen or Station.Hookah => " hazırla",
            Station.Oven or Station.Grill => " pişir",
            _ => item == VenueMenu.Coffee ? " pişir" : item == VenueMenu.Orange ? " sık" : " doldur"
        });

        string Left(int item)
        {
            int left = item == VenueMenu.Tea ? V.D.pot : V.D.stock[item], want = V.Asked(item);
            foreach (int i in V.Tray) if (i == item) want--;
            return $"  ·  {left} kaldı" + (want > 0 ? $"  ·  {want} kişi bekliyor" : "");
        }

        void Fill(int item)
        {
            if (!V.Fill(item)) return;
            var clip = SoundBank.Pick("Sounds/Ambience", "cay_");
            if (clip) sound.PlayOneShot(clip, .55f);
        }

        string KettleSays() => V.Brewing ? $"Çay demleniyor, %{Mathf.RoundToInt(100 * (1 - (V.D.brewAt - V.D.clock) / VenueMenu.BrewMinutes))}"
            : V.D.stock[VenueMenu.Tea] == 0 ? V.PotReady ? $"Demlikte {V.D.pot} bardak çay var, kuru çay bitti" : "Kuru çay bitti. Toptancıya sipariş ver."
            : V.D.pot > VenueMenu.PotCups / 2 && !V.PotStale ? $"Demlikte {V.D.pot} bardak taze çay var" : null;

        void Brew()
        {
            if (!V.Brew(out var why)) { Ui.Toast(why); return; }
            HouseSounds.Play(sound, HouseSounds.Cue.Seal, .5f);
        }

        int Waiting() { int n = 0; foreach (int r in V.Ready) n += r; return n; }

        void Collect()
        {
            int n = 0;
            while (V.TakeReady() >= 0) n++;
            if (n == 0) return;
            var clip = SoundBank.Pick("Sounds/Ambience", "cay_");
            if (clip) sound.PlayOneShot(clip, .5f);
        }

        void Till()
        {
            long got = V.EmptyTill();
            if (got == 0) return;
            runner.MoneyChanged();
            ScreenSound.Play("para", .6f);
            Ui.Toast($"Kasadan {Interface.Cash(got)} aldın.");
        }

        void Flip()
        {
            if (!V.Flip(out var why)) { Ui.Toast(why); return; }
            HouseSounds.Play(HouseSounds.Source(shop.Plate.transform), HouseSounds.Cue.Jingle, .3f);
            shop.Plate.Show(V.D.open);
            Ui.Toast(V.D.open ? V.RunsAlone ? $"{V.Name} açıldı." : $"{V.Name} açıldı. İşçin yok, ocak da tepsi de sende." : "Dükkânı kapattın. İçeridekiler bitirip kalkar.");
            CareerMode.Save();
        }

        // ---------- Masa ----------

        int Servable(VenueTable t)
        {
            if (t?.Guests == null || t.Guests.Leaving) return 0;
            int n = 0;
            var left = new List<int>(V.Tray);
            foreach (var g in t.Guests.Guests) if (g.Waits && left.Remove(g.Item)) n++;
            return n;
        }

        string TablePrompt(VenueTable t) => t == null ? "" : t.Guests is { Fighting: true } ? "Kavgayı ayır"
            : V.Dark && !V.Candles ? "Mumları yak"
            : Servable(t) is > 0 and var n ? n == 1 ? "Siparişi bırak" : $"{n} siparişi bırak"
            : t.Dirty || t.Cash > 0 ? t.Cash > 0 ? $"Masayı topla  ·  {Interface.Cash(t.Cash)} hesap" : "Masayı topla"
            : "Masaya otur, oyun kur";

        float TableHold(VenueTable t) => t == null ? 0 : t.Guests is { Fighting: true } ? 1.8f : V.Dark && !V.Candles ? 1.1f : Servable(t) > 0 ? 0 : t.Dirty || t.Cash > 0 ? V.HasGear(VenueGear.Washer) ? .6f : 1.1f : 0;

        string TableSays(VenueTable t)
        {
            if (t == null) return "";
            if (t.Guests is { Fighting: true } || V.Dark && !V.Candles || Servable(t) > 0 || t.Dirty || t.Cash > 0 || t.Guests == null) return null;
            var want = new SortedDictionary<int, int>();
            bool sits = false;
            foreach (var g in t.Guests.Guests)
            {
                if (g.Waits) want[g.Item] = want.TryGetValue(g.Item, out int k) ? k + 1 : 1;
                sits |= g.Step != GuestStep.Walking;
            }
            if (want.Count == 0) return !sits ? "Bu masaya müşteri geliyor" : t.Guests.Guests.Exists(g => g.Step == GuestStep.Deciding) ? "Ne içeceklerine karar veriyorlar" : "Keyifleri yerinde";
            var text = new List<string>();
            foreach (var (item, count) in want) text.Add($"{count} {VenueMenu.All[item].Name.ToLower(ScreenKit.Turkish)}");
            return "İstedikleri: " + string.Join(", ", text);
        }

        void UseTable(VenueTable t, DecorBody body)
        {
            if (t == null) return;
            if (t.Guests is { Fighting: true }) { V.Calm(); return; }
            if (V.Dark && !V.Candles) { V.LightCandles(); Ui.Toast("Mumları yaktın. İçerisi loş ama huzurlu."); return; }
            if (Servable(t) > 0)
            {
                V.Serve(t);
                var clip = SoundBank.Pick("Sounds/Ambience", "cay_");
                if (clip) shop.Life.Clink(clip);
                return;
            }
            if (t.Dirty || t.Cash > 0)
            {
                long cash = V.Clear(t);
                HouseSounds.Play(sound, HouseSounds.Cue.Scrape, .18f);
                if (cash > 0) { ScreenSound.Play("para", .45f); Rise(body.transform.position + Vector3.up * 1.05f, "+" + Interface.Cash(cash)); }
                return;
            }
            Ui.OwnGames(body);
        }

        // Yükselip sönen yazı.
        void Rise(Vector3 at, string text)
        {
            var t = StreetKit.Sign(shop.Live, text, Vector3.zero, .12f, new Color(1, .86f, .42f), 0);
            t.transform.position = at;
            StartCoroutine(Go());

            System.Collections.IEnumerator Go()
            {
                for (float k = 0; k < 1; k += Time.deltaTime / 1.6f)
                {
                    if (!t) yield break;
                    t.transform.position = at + Vector3.up * (.35f * ScreenKit.Out(k));
                    t.transform.rotation = Quaternion.LookRotation(t.transform.position - HouseMode.Eye.transform.position);
                    var c = t.color;
                    c.a = Mathf.Clamp01((1 - k) * 2.5f);
                    t.color = c;
                    yield return null;
                }
                if (t) Destroy(t.gameObject);
            }
        }

        // ---------- Kir ----------

        internal void Dirty(Transform spot)
        {
            var box = spot.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0, .06f, 0);
            box.size = new Vector3(.75f, .14f, .75f);
            brooms.Add(Make(spot, () => "Süpür", () => { brooms.RemoveWhere(b => !b); shop.Life.Swept(spot); V.Sweep(); }, null, () => 1.3f));
        }
        readonly HashSet<HouseInteractable> brooms = new();

        // ---------- Eldekiler ----------

        Transform hand, tray, broom, filling;
        string shown = "";
        int fillItem = -1, fillLevel;
        float sway;
        Vector3 last;

        void LateUpdate()
        {
            var eye = HouseMode.Eye;
            if (!eye || !eye.gameObject.activeInHierarchy) { if (hand) hand.gameObject.SetActive(false); HouseHud.LiftPrompt(false); return; }
            if (!hand) hand = Root(eye.transform, "Eldeki tepsi");
            var act = HouseInteraction.Instance;
            bool free = act && !act.Busy && !HouseHud.Paused && !CareerMode.AtTable && V.Present;
            float part = 0;
            var work = free ? act.Working(out part) : null;
            bool sweeps = work && brooms.Contains(work);
            int makes = work && posts.TryGetValue(work, out int item) ? item : -1;
            hand.gameObject.SetActive(free && (V.Tray.Count > 0 || sweeps || makes >= 0));
            HouseHud.LiftPrompt(hand.gameObject.activeSelf && !sweeps);
            if (!hand.gameObject.activeSelf) return;

            string now = string.Join(",", V.Tray);
            if (now != shown || !tray)
            {
                shown = now;
                if (tray) Destroy(tray.gameObject);
                tray = OwnLife.Tray(hand, V.Tray);
                filling = null;
            }
            var at = shop.transform.InverseTransformPoint(eye.transform.position);
            float speed = Mathf.Min(3, (at - last).magnitude / Mathf.Max(.001f, Time.deltaTime));
            last = at;
            sway += Time.deltaTime * (1 + speed * 2.4f);
            tray.gameObject.SetActive(!sweeps);
            tray.localPosition = new Vector3(.03f + .006f * Mathf.Sin(sway * 1.1f), -.335f + .006f * Mathf.Sin(sway * 2.2f) * Mathf.Min(1, speed), .50f);
            tray.localRotation = Quaternion.Euler(-8 - Mathf.DeltaAngle(0, eye.transform.eulerAngles.x) * .55f, 0, 0);

            // Hazırlanan, basılı tuttukça dolar.
            int level = makes < 0 ? -1 : part < .35f ? 0 : part < .8f ? 1 : 2;
            if (makes != fillItem || level != fillLevel || !filling)
            {
                if (filling) Destroy(filling.gameObject);
                filling = null;
                (fillItem, fillLevel) = (makes, level);
                if (makes >= 0)
                {
                    filling = VenueProps.Put(makes, level, tray, new Vector3(0, .006f, V.Tray.Count == 0 ? 0 : .005f), 30);
                    filling.localScale = Vector3.one * (makes == VenueMenu.Hookah ? .5f : .86f);
                }
            }

            if (sweeps && !broom) broom = OwnLife.Broom(hand);
            if (broom)
            {
                broom.gameObject.SetActive(sweeps);
                var top = eye.transform.position + eye.transform.rotation * new Vector3(.22f, -.18f, .34f);
                if (sweeps)
                {
                    var foot = work.transform.position + eye.transform.right * (.26f * Mathf.Sin(Time.time * 7)) + Vector3.up * .02f;
                    broom.position = foot;
                    broom.rotation = Quaternion.FromToRotation(Vector3.up, top - foot) * Quaternion.Euler(0, eye.transform.eulerAngles.y, 0);
                }
            }
        }

        void OnDestroy() { if (hand) Destroy(hand.gameObject); HouseHud.LiftPrompt(false); }

        // ---------- Mumlar ----------

        readonly List<(Transform flame, Light light)> candles = new();
        Transform wax;
        internal void Update()
        {
            bool lit = V.Dark && V.Candles;
            if (lit != wax)
            {
                if (!lit) { Destroy(wax.gameObject); wax = null; candles.Clear(); }
                else
                {
                    wax = Root(shop.Live, "Mumlar");
                    int n = 0;
                    foreach (var b in shop.Bodies) if (DecorShop.IsTable(b.Item.id)) Candle(b.transform.localPosition + Vector3.up * b.Top, n++ < 9);
                    for (int i = 0; i < 3; i++) Candle(new Vector3(shop.S + 2.0f + i * 1.2f, OwnShop.BarTop, OwnShop.BarFront - .06f), i != 1);
                }
            }
            foreach (var (flame, light) in candles)
            {
                float f = .8f + .2f * Mathf.PerlinNoise(Time.time * 6, flame.position.x * 9 + flame.position.z);
                flame.localScale = new Vector3(.013f, .034f * f, .013f);
                if (light) light.intensity = 1.5f * f;
            }
        }

        void Candle(Vector3 at, bool glows)
        {
            var c = Root(wax, "Mum", at);
            Disc(c, new(0, .005f, 0), .085f, .010f, 0xb98d45);
            Disc(c, new(0, .055f, 0), .022f, .10f, 0xf4ecd8);
            var flame = Ball(c, new(0, .124f, 0), new(.013f, .034f, .013f), 0xffb040, true);
            candles.Add((flame, glows ? HouseRoom.Lamp(c, new(0, .20f, 0), 1.5f, new Color(1, .68f, .34f), 3.6f) : null));
        }
    }
}
