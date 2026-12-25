using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // İşler uygulaması: paket servis teklifleri, taksi mesaisi, balık albümü. Her işin "geç" tuşu burada: çırak yapar, yarısı gelir.
    internal sealed partial class Phone
    {
        static readonly string[] jobHues = { "C8281E", "E0A018", "1F7FA8" };

        /// <summary>Uygulamayı dışarıdan açar (kâhya, deneme turu).</summary>
        internal void ShowJobs(int tab) { if (!IsOpen) Open(); JobsApp(tab); }

        void JobsApp(int tab = 0)
        {
            var jobs = CityJobs.Current;
            string[] names = { "Paket", "Taksi", "Balık" };
            var c = App("İşler", jobHues[tab], Home, note: string.Format(Lang.T("Bugün geçme hakkı: {0}"), S.SkipsLeft));
            var tabs = c.Card(56, new Color(1, 1, 1, .05f));
            for (int i = 0; i < 3; i++)
            {
                int to = i;
                float w = (c.Wide - 24) / 3;
                ScreenKit.Btn(tabs, (i - 1) * (w + 4), 0, w - 4, 42, names[i], i == tab ? ScreenKit.Hex(jobHues[i]) : new Color(1, 1, 1, .10f), () => JobsApp(to), 18, 14);
            }
            if (!jobs) { c.Card(80, card); return; }
            var kind = (JobKind)tab;
            var top = c.Card(92, card);
            ScreenKit.Txt(top, Interface.RankLine(S, kind), 0, 22, c.Wide - 36, 30, 19, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(top, $"{S.Jobs.done[tab]} iş  ·  toplam {ScreenKit.Cash(S.Jobs.earned[tab])}", 0, -14, c.Wide - 36, 26, 16, soft, TextAnchor.MiddleLeft);
            if (tab == 0) Parcels(c, jobs);
            else if (tab == 1) Cabs(c, jobs);
            else Creel(c, jobs);
        }

        // Birine yaptırılan iş: saat ilerler, paranın yarısı gelir.
        void SkipRow(Column c, CityJobs jobs, JobKind kind, string text)
        {
            int full = jobs.Usual(kind);
            var it = c.Card(116, card);
            ScreenKit.Txt(it, text, 0, 28, c.Wide - 36, 46, 16, soft, TextAnchor.MiddleLeft);
            Skip1(it, jobs, kind, full, 0, -26, c.Wide - 28, () => JobsApp((int)kind));
        }

        void Skip1(Transform p, CityJobs jobs, JobKind kind, int full, float x, float y, float w, System.Action then)
        {
            int half = Mathf.Max(5, (int)(full * CareerState.SkipShare) / 5 * 5);
            ScreenKit.Btn(p, x, y, w, 46, string.Format(Lang.T("Geç, {0} al"), ScreenKit.Cash(half)), ScreenKit.Hex("4A5068"), () =>
            {
                bool can = S.CanSkip(out _);
                string said = jobs.Skip(kind, full);
                then();
                Snack(said, !can);
            }, 18, 14).Enabled = S.SkipsLeft > 0;
        }

        void Parcels(Column c, CityJobs jobs)
        {
            if (jobs.Parcel is { } mine)
            {
                var it = c.Card(170, card);
                ScreenKit.Txt(it, "Elindeki iş", 0, 58, c.Wide - 36, 26, 16, ScreenKit.Hex("F2B81C"), TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(it, mine.Cargo.Name, 0, 28, c.Wide - 36, 32, 22, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(it, jobs.Stop < 0 ? $"{Lang.T(RichCity.Spots[(int)mine.Cargo.From].Name)} önünden al." : $"{mine.Names[jobs.Stop]}, {jobs.Stop + 1}. kapı", 0, -2, c.Wide - 36, 26, 17, soft, TextAnchor.MiddleLeft);
                ScreenKit.Btn(it, 0, -50, c.Wide - 28, 46, "İşi bırak", ScreenKit.Hex("8A3A44"), () => { jobs.Drop("İşi bıraktın. Paketi başkası götürecek."); JobsApp(); }, 18, 14);
                return;
            }
            var offers = jobs.Offers;
            for (int i = 0; i < offers.Length; i++)
            {
                var o = offers[i];
                bool shut = jobs.Locked(i);
                int pay = jobs.PayOf(o), n = i;
                var it = c.Card(196, card);
                RoundPic.On(it, "i_isler", -c.Wide / 2 + 50, 52, 64, 64, 16);
                ScreenKit.Txt(it, o.Cargo.Name, 44, 66, c.Wide - 124, 30, 21, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(it, $"{Lang.T(RichCity.Spots[(int)o.Cargo.From].Name)}  ›  {o.Doors.Length} kapı", 44, 38, c.Wide - 124, 26, 16, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(it, $"{Mathf.RoundToInt(o.Metres / 10) * 10} m  ·  {Mathf.RoundToInt(o.Seconds / 6) / 10f:0.0} dk", 0, 6, c.Wide - 36, 26, 16, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(it, ScreenKit.Cash(pay), 0, 6, c.Wide - 36, 30, 24, green, TextAnchor.MiddleRight, true);
                ScreenKit.Txt(it, shut ? "Üç kapılık iş kalfaya verilir." : o.Cargo.Line, 0, -20, c.Wide - 36, 26, 15, shut ? red : soft, TextAnchor.MiddleLeft);
                float w = (c.Wide - 36) / 2;
                ScreenKit.Btn(it, -w / 2 - 4, -64, w, 46, "İşi al", ScreenKit.Hex("1F9A5A"), () =>
                {
                    if (jobs.OnShift) { Snack("Önce taksi mesaisini bitir.", true); return; }
                    Close();
                    jobs.Take(o);
                }, 19, 14).Enabled = !shut && RichCity.Joined(S.Place);
                if (!shut) Skip1(it, jobs, JobKind.Courier, pay, w / 2 + 4, -64, w, () => JobsApp());
            }
        }

        void Cabs(Column c, CityJobs jobs)
        {
            if (jobs.OnShift)
            {
                var it = c.Card(150, card);
                ScreenKit.Txt(it, "Mesaidesin", 0, 46, c.Wide - 36, 32, 22, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(it, jobs.Trips == 0 ? "Daha yolcu taşımadın" : $"{jobs.Trips} yolcu  ·  {ScreenKit.Cash(jobs.Made)}  ·  yıldız {jobs.Stars:0.0}", 0, 14, c.Wide - 36, 26, 17, soft, TextAnchor.MiddleLeft);
                ScreenKit.Btn(it, 0, -38, c.Wide - 28, 48, "Mesaiyi bitir", ScreenKit.Hex("8A3A44"), () => { Close(); jobs.EndShift(); }, 18, 14);
                return;
            }
            var go = c.Card(150, card);
            ScreenKit.Txt(go, "Fener Taksi durağı", 0, 46, c.Wide - 36, 32, 22, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(go, "Mesaiyi Kâhya Rıza verir. Araban yoksa durağınki var.", 0, 14, c.Wide - 36, 26, 16, soft, TextAnchor.MiddleLeft);
            To(go, c, RichCity.Place.Cabs);
            SkipRow(c, jobs, JobKind.Taxi, "Vaktin yoksa Rıza'nın oğlu senin yerine çıkar.");
        }

        void To(Transform p, Column c, RichCity.Place place)
        {
            var spot = RichCity.Spots[(int)place];
            ScreenKit.Btn(p, 0, -38, c.Wide - 28, 48, "Yol tarifi", ScreenKit.Hex("2A7AE0"), () =>
            {
                CityMap.Aim(spot.Name, spot.X, spot.Z);
                Close();
                Runner.Ui.Toast($"Yol çizildi: {spot.Name}");
            }, 18, 14).Enabled = RichCity.Joined(S.Place);
        }

        void Creel(Column c, CityJobs jobs)
        {
            var go = c.Card(150, card);
            int n = S.Jobs.creel.Count;
            ScreenKit.Txt(go, "Balıkçı Limanı", 0, 46, c.Wide - 36, 32, 22, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(go, n == 0 ? "Kovan boş. İskelede olta seni bekliyor." : $"Kovada {n} balık, {ScreenKit.Cash(S.CreelWorth)} eder.", 0, 14, c.Wide - 36, 26, 16, soft, TextAnchor.MiddleLeft);
            To(go, c, RichCity.Place.Harbour);
            SkipRow(c, jobs, JobKind.Fishing, "Dursun Reis senin yerine bir saat olta atar.");
            // Albüm: tutulan türün en irisi; tutulmayanın yalnız gölgesi görünür.
            int kinds = 0;
            foreach (var f in FishBook.All) if (!f.Junk) kinds++;
            const float Row = 118;
            int per = 3, lines = (kinds + per - 1) / per;
            float high = 60 + lines * Row;
            var album = c.Card(high, card);
            ScreenKit.Txt(album, $"Balık albümü  {S.AlbumCount} / {kinds}", 0, high / 2 - 28, c.Wide - 36, 30, 19, Color.white, TextAnchor.MiddleLeft, true);
            float cell = (c.Wide - 24) / per;
            for (int i = 0, k = 0; i < FishBook.All.Length; i++)
            {
                var f = FishBook.All[i];
                if (f.Junk) continue;
                float x = (k % per - (per - 1) / 2f) * cell, y = high / 2 - 58 - k / per * Row - Row / 2;
                k++;
                int best = S.Jobs.album[i];
                var tile = ScreenKit.Plate(album, x, y, cell - 8, Row - 8, new Color(1, 1, 1, best > 0 ? .10f : .04f), 12);
                var pic = Art(tile.transform, FishArt.Of(i), 0, 17, cell - 22, 58);
                if (best == 0) pic.color = new Color(0, 0, 0, .55f);
                ScreenKit.Txt(tile.transform, best > 0 ? f.Name : "?", 0, -24, cell - 14, 22, 15, Color.white, heavy: true);
                if (best > 0) ScreenKit.Txt(tile.transform, best >= 1000 ? $"{best / 1000f:0.0} kg" : $"{best} g", 0, -42, cell - 14, 20, 13, soft);
            }
        }
    }
}
