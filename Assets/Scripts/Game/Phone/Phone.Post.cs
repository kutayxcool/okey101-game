using System;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Mekânlarım'ın paket servis sayfası: hattı aç kapa, bekleyen ve yoldaki siparişler, günün sayıları.
    internal sealed partial class Phone
    {
        static string PostNote(Venue v)
        {
            if (!v.HasPost) return "Mahalleye çay, tost gönder";
            if (v.Post.off) return "Hat kapalı";
            int wait = 0, road = 0;
            foreach (var d in v.Post.drops) if (d.step == (int)DropStep.Asked) wait++; else road++;
            return wait + road == 0 ? v.PostOpen ? "Telefon bekleniyor" : "Şu an sipariş alınmıyor" : $"{wait} bekliyor, {road} yolda";
        }

        static int LatePosts(Venue v)
        {
            int n = 0;
            if (v.HasPost) foreach (var d in v.Post.drops) if (d.step == (int)DropStep.Asked && d.until - v.D.clock < 14) n++;
            return n;
        }

        void PostPage(Venue v, Action back)
        {
            Action again = () => PostPage(v, back);
            var c = App("Paket Servis", "C8501E", back, note: v.HasPost ? "Mahalle arar, sen gönderirsin" : "Mahalle ayağına çay istiyor");
            if (!v.HasPost)
            {
                var g = VenueGear.All[VenueGear.Courier];
                var pitch = c.Card(196, ScreenKit.Hex("3A2014"));
                ScreenKit.Rim(pitch, new Color(1, .7f, .4f, .4f), 18);
                ScreenKit.Txt(pitch, "Eve servis başlasın", 0, 62, c.Wide - 40, 36, 25, Color.white, heavy: true);
                ScreenKit.Txt(pitch, "Tezgâha sipariş telefonu, kapıya elektrikli bir scooter gelir. Paketi bir kurye götürür ya da kendin elinle taşırsın.", 0, 8, c.Wide - 50, 76, 17, soft);
                ScreenKit.Btn(pitch, 0, -64, c.Wide - 60, 50, $"Kur   {ScreenKit.Cash(g.Price)}", S.Money >= g.Price ? leaf : dull, () =>
                {
                    if (!v.BuyGear(VenueGear.Courier, out var why)) { Snack(why, true); return; }
                    Spent();
                    ScreenSound.Play("para");
                    Runner.Venues.Rebuilt(v);
                    again();
                    Snack("Telefon bağlandı, scooter kapıda.");
                }, 20, 17);
                c.Line($"Her paketten hesaba ek {ScreenKit.Cash(Venue.DeliveryFee)} yol ücreti alırsın.", 44, 16, soft, TextAnchor.MiddleCenter);
                return;
            }
            var post = v.Post;
            var top = c.Card(150, ScreenKit.Hex("3A2014"));
            ScreenKit.Rim(top, new Color(1, .7f, .4f, .3f), 18);
            void Part(string name, string n, int col, Color ink)
            {
                float x = (col - 1) * c.Wide / 3.1f;
                ScreenKit.Txt(top, n, x, 48, c.Wide / 3, 40, 28, ink, heavy: true);
                ScreenKit.Txt(top, name, x, 20, c.Wide / 3, 22, 15, soft);
            }
            Part("teslim", post.done.ToString(), 0, green);
            Part("kaçan", post.lost.ToString(), 1, post.lost > 0 ? red : Color.white);
            Part("bugün ciro", ScreenKit.Cash(post.sales), 2, amber);
            ScreenKit.Btn(top, 0, -38, c.Wide - 40, 48, post.off ? "Hattı aç" : "Hattı kapat", post.off ? leaf : wine, () => { post.off = !post.off; Runner.Touched(); again(); }, 19, 16);

            int riders = v.Couriers;
            var crew = c.Card(76, card, () => StaffPage(v, again, riders == 0), 8);
            ScreenKit.Txt(crew, riders == 0 ? "Kuryen yok" : $"{riders} kurye çalışıyor", -20, 14, c.Wide - 90, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(crew, riders == 0 ? "Paketleri sen götürürsün. Dükkânda değilsen hat susar." : $"Aynı anda {v.PostRoom} sipariş alabilirsin.", -20, -14, c.Wide - 90, 24, 15, riders == 0 ? amber : soft, TextAnchor.MiddleLeft);
            ScreenKit.Txt(crew, "›", c.Wide / 2 - 18, 1, 20, 34, 26, soft);

            c.Title("Siparişler");
            if (post.drops.Count == 0) c.Line(post.off ? "Hat kapalıyken kimse arayamaz." : v.PostOpen ? "Şu an bekleyen yok. Telefon her an çalabilir." : !v.D.open ? "Dükkân kapalıyken sipariş gelmez." : "Kapanışa yakın sipariş alınmaz.", 56, 16, soft, TextAnchor.MiddleCenter);
            var bars = new System.Collections.Generic.List<Action>();
            foreach (var it in post.drops)
            {
                var d = it;
                var row = c.Card(98, card);
                ScreenKit.Txt(row, v.Doors[d.door].Name, -34, 28, c.Wide - 110, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, ScreenKit.Cash(d.bill), c.Wide / 2 - 60, 28, 92, 28, 18, amber, TextAnchor.MiddleRight, true);
                ScreenKit.Txt(row, Venue.DropText(d), -34, 2, c.Wide - 110, 24, 16, soft, TextAnchor.MiddleLeft);
                var state = ScreenKit.Txt(row, "", 0, -26, c.Wide - 42, 24, 15, soft, TextAnchor.MiddleLeft);
                bars.Add(() =>
                {
                    int left = Mathf.CeilToInt(d.until - v.D.clock);
                    string wait = left > 0 ? $"{left} dakikası var" : "gecikti";
                    state.text = (DropStep)d.step switch
                    {
                        DropStep.Packing => "Paketleniyor  ·  " + wait,
                        DropStep.Road => $"Yolda, {Mathf.Max(1, Mathf.CeilToInt(d.at - v.D.clock))} dakikaya kapıda",
                        DropStep.Held => "Sende, kapıya götür  ·  " + wait,
                        _ => (v.CanPack(d, out var why) ? "Sırada  ·  " : why + "  ·  ") + wait
                    };
                    state.color = d.step == (int)DropStep.Road ? green : left < 10 ? red : left < 18 ? amber : soft;
                });
            }
            c.Line($"Paketi kendin götürürsen bahşiş cebine kalır. Bugüne dek {post.total} paket gitti.", 46, 16, soft, TextAnchor.MiddleCenter);
            var changed = Watch(() =>
            {
                int key = post.done * 31 + post.lost * 7 + riders;
                foreach (var d in post.drops) key = key * 17 + d.id * 5 + d.step;
                return key;
            }, again);
            tick = () => { foreach (var b in bars) b(); changed(); };
            foreach (var b in bars) b();
        }

        /// <summary>Deneme: sayfanın dolu, boş ve donanımsız hâli.</summary>
        internal System.Collections.IEnumerator PostTour(Venue v, Func<string, System.Collections.IEnumerator> shot)
        {
            S.Data.phone.model = 2;
            Toggle();
            yield return new WaitForSecondsRealtime(.8f);
            foreach (var (name, open) in new (string, Action)[]
            {
                ("mekan", () => VenuePage(v, VenuesApp)), ("sayfa", () => PostPage(v, VenuesApp)),
                ("bos", () => { v.Post.off = true; v.Post.drops.Clear(); PostPage(v, VenuesApp); }), ("yok", () => { v.D.gear &= ~(1 << VenueGear.Courier); PostPage(v, VenuesApp); })
            })
            {
                open();
                yield return new WaitForSecondsRealtime(.5f);
                yield return shot("pt_" + name);
            }
            v.D.gear |= 1 << VenueGear.Courier;
            v.Post.off = false;
            Close(true);
        }
    }
}
