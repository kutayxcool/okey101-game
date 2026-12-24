using System;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Ev televizyonunun öbür kanalları: dizi, maç ve bilgi yarışması. Haberler HouseBroadcast'tedir.
    // Her kanal 512×384'lük yayın tuvaline çizer; konumlar tuvalin ortasına göredir.
    internal abstract class TvShow
    {
        internal readonly RectTransform Page;
        protected static CareerState S => CareerMode.Active ? CareerMode.State : null;
        protected static int Day => S?.Data.day ?? DateTime.Now.DayOfYear;

        protected TvShow(Transform canvas, string name)
        {
            Page = ScreenKit.Node(canvas, 0, 0, 512, 384, name);
            Page.gameObject.SetActive(false);
        }

        internal abstract string Name { get; }
        internal abstract Color Glow { get; }
        internal virtual void Open() { }
        internal virtual void Close() { }
        internal abstract void Draw(float t, float dt);
        /// <summary>Kumandanın sayı tuşu (1–5).</summary>
        internal virtual void Press(int digit) { }
        /// <summary>Konuşanın sesi: mırıltının perdesi. Susarken sıfırdır.</summary>
        internal float Voice;
        internal virtual float Loud => .30f;
        /// <summary>Televizyona bakana gösterilecek ek yazı.</summary>
        internal virtual string Hint => null;

        protected RawImage Film(Texture tex)
        {
            var i = ScreenKit.Node(Page, 0, 0, 512, 384, "Film").gameObject.AddComponent<RawImage>();
            i.texture = tex;
            i.raycastTarget = false;
            i.transform.SetAsFirstSibling();
            return i;
        }

        protected Text Say(float x, float y, float w, float h, int size, Color color, bool heavy = true, TextAnchor align = TextAnchor.MiddleCenter) =>
            ScreenKit.Txt(Page, "", x, y, w, h, size, color, align, heavy);
    }

    // ---------- Dizi ----------

    internal sealed class TvSerial : TvShow
    {
        const float LineTime = 4.4f, Opening = 5;

        // Oyuncular: Kadir Usta, Zeliha, Tarık, Sevda, Muhtar Rıza.
        static readonly (string name, int style, int outfit, int hair)[] roles = { ("Kadir Usta", 1, 0, 0), ("Zeliha", 2, 3, 2), ("Tarık", 7, 1, 0), ("Sevda", 2, 5, 4), ("Muhtar Rıza", 6, 2, 0) };

        sealed class Scene
        {
            public int Place, A, B;         // mekân (0 mutfak, 1 sokak, 2 kahve) ve iki oyuncu
            public string[] Lines;          // sırayla A, B, A, B…
            public Scene(int place, int a, int b, params string[] lines) { Place = place; A = a; B = b; Lines = lines; }
        }

        static readonly (string title, Scene[] scenes)[] episodes =
        {
            ("Yeni Komşu", new[]
            {
                new Scene(0, 1, 0, "Baba, karşı daireye biri taşınmış.", "Taşınsın kızım. Ev dediğin boş durmaz.", "Kamyondan altı sandık kitap indirdiler!", "Altı sandık mı? Rafı çeken duvar bulsun da."),
                new Scene(1, 2, 3, "Yardım edeyim mi, o kutu ağıra benziyor.", "Ağır değil, eski. Eski şeyler ağır görünür.", "Ben Tarık. Üst sokaktan.", "Ben de Sevda. Bugünden sonra bu sokaktan."),
                new Scene(2, 0, 4, "Muhtar, bu soyadını bir yerden hatırlıyorum.", "Ben de hatırlıyorum Kadir. Keşke hatırlamasam.", "Otuz yıl önceki yangın…", "Sus! Duvarın kulağı, çaycının ağzı var.")
            }),
            ("Eski Mektup", new[]
            {
                new Scene(0, 3, 1, "Bu mektup kapımın altından atılmış.", "Zarfı sararmış. Kaç yıllık bu?", "Üstünde babamın adı yazıyor.", "Aç da oku, çay soğusun ama merak soğumasın."),
                new Scene(1, 2, 0, "Usta, Sevda'nın babasını tanır mıydın?", "Tanırdım. Aynı tezgâhta çekiç salladık.", "Neden hiç anlatmadın?", "Sormadın. Ben de sorulmasın diye dua ettim."),
                new Scene(2, 4, 3, "Kızım, o mektubu bana ver, yakalım gitsin.", "Neden yakacakmışız Muhtar Bey?", "Bazı yazılar okunmak için yazılmaz.", "O zaman neden yazılır? Söyleyin de öğreneyim.")
            }),
            ("Yangın Gecesi", new[]
            {
                new Scene(2, 0, 2, "O gece atölyede üç kişiydik.", "Sen, Sevda'nın babası… Üçüncü kimdi?", "Kapıyı dışarıdan kilitleyen.", "Usta, bu söylediğin çay sohbeti değil."),
                new Scene(0, 1, 3, "Babam geceleri uyuyamıyor.", "Benim babam da uyuyamazdı.", "İkisi de aynı rüyayı görüyormuş demek.", "Rüya değil Zeliha. İkisi de aynı geceyi görüyor."),
                new Scene(1, 4, 2, "Oğlum, bu işi kurcalama.", "Neden terliyorsun Muhtar? Hava serin.", "Yaşlılık…", "Yok, bu yaşlılık teri değil. Bu anahtar teri.")
            }),
            ("Anahtar", new[]
            {
                new Scene(0, 0, 1, "Şu tenekenin dibinde bir anahtar olacaktı.", "Bu mu? Yarısı erimiş bunun.", "Yangından sonra külün içinde buldum.", "Baba… üstünde muhtarlığın damgası var."),
                new Scene(1, 3, 2, "Bu anahtar hangi kapıyı açıyor?", "Artık hiçbirini. Ama bir ağzı açar.", "Kimin ağzını?", "Otuz yıldır susanın."),
                new Scene(2, 4, 0, "Kadir, o kapıyı ben kilitledim.", "Biliyordum. Söylemeni bekledim.", "Hırsız var sandım! İçeride olduğunuzu bilmiyordum.", "Otuz yıl bekledim Rıza. Çayım on bin kere soğudu.")
            }),
            ("Söz", new[]
            {
                new Scene(1, 2, 3, "Gidecek misin şimdi, her şeyi öğrendin?", "Gitmek için gelmiştim.", "Peki şimdi?", "Şimdi altı sandık kitabı kim taşıyacak diye düşünüyorum."),
                new Scene(0, 1, 0, "Baba, Tarık kapıda. Elinde çiçek var.", "Çiçek bize mi?", "Karşı daireye. Ama zili bizimkini çalmış.", "Heyecandan. Annene giderken ben de bakkala girmiştim."),
                new Scene(2, 4, 3, "Affetmeni istemeye yüzüm yok.", "Babam mektupta ne yazmış biliyor musunuz?", "Bilmiyorum kızım.", "“Rıza'ya kızma. Kapıyı kapatan rüzgârdır.”")
            }),
            ("Nişan Tepsisi", new[]
            {
                new Scene(0, 1, 3, "Kahveye tuz koyacak mıyız?", "Koyacağız. Ama çok değil, o oğlan içer.", "İçer mi gerçekten?", "Geçen gün boş bardaktan çay içti, fark etmedi."),
                new Scene(1, 0, 2, "Damat adayı, titreme.", "Titremiyorum usta, zemin titriyor.", "Kahve tuzluysa ne yapacaksın?", "Bir tane daha isteyeceğim."),
                new Scene(2, 4, 0, "Kadir, beni de çağırdılar nişana.", "Ben söyledim çağırsınlar diye.", "Otuz yıl sonra aynı masadayız.", "Bu sefer kapı açık kalsın Rıza, hepsi o.")
            })
        };

        TvSet set;
        readonly Transform canvas;
        RawImage film;
        readonly Image band, card;
        readonly Text caption, title, note;
        Folk[] cast;
        int scene = -1, line = -1;
        float next;

        internal TvSerial(Transform canvas) : base(canvas, "Kanal 7")
        {
            this.canvas = canvas;
            band = ScreenKit.Plate(Page, 0, -150, 512, 62, new Color(0, 0, 0, .62f), 0);
            caption = Say(0, -150, 492, 58, 21, Color.white);
            card = ScreenKit.Plate(Page, 0, 0, 512, 384, new Color(.10f, .02f, .05f, .86f), 0);
            title = Say(0, 34, 480, 70, 46, new Color(1, .84f, .46f));
            note = Say(0, -30, 480, 60, 24, Color.white, false);
            var logo = Say(204, 166, 90, 26, 18, new Color(1, 1, 1, .75f));
            logo.text = "KANAL 7";
        }

        internal override string Name => "Kanal 7: Çiçek Sokağı";
        internal override Color Glow => new(1, .78f, .52f);
        internal override string Hint => null;

        internal override void Open()
        {
            if (set == null)
            {
                set = new TvSet(canvas.parent, false);
                cast = Array.ConvertAll(roles, r => set.Add(r.style, r.outfit, r.hair, r.name.Length * 7));
                film = Film(set.Frame);
            }
            scene = line = -1;
        }

        internal override void Close()
        {
            set?.Free();
            set = null;
            if (film) UnityEngine.Object.Destroy(film.gameObject);
        }

        internal override void Draw(float t, float dt)
        {
            var (name, scenes) = episodes[Day % episodes.Length];
            float sceneTime = LineTime * 4 + 1.2f, whole = Opening + sceneTime * scenes.Length + Opening;
            t %= whole;
            bool intro = t < Opening, outro = t > whole - Opening;
            card.gameObject.SetActive(intro || outro);
            title.text = intro ? "ÇİÇEK SOKAĞI" : outro ? "DEVAMI YARIN" : "";
            note.text = intro ? $"{Day % episodes.Length + 1}. bölüm  ·  {name}" : outro ? "Bu akşamki bölümü izlediniz" : "";
            int now = outro ? scenes.Length - 1 : intro ? 0 : Mathf.Min(scenes.Length - 1, (int)((t - Opening) / sceneTime));
            float at = intro ? 0 : outro ? sceneTime : t - Opening - now * sceneTime;
            var sc = scenes[now];
            var (a, b) = (cast[sc.A], cast[sc.B]);
            if (a == null || b == null) return;
            var place = new Vector3(sc.Place * 14, 0, 0);
            bool sits = sc.Place != 1;
            float gap = sc.Place == 0 ? .35f : .1f;
            if (scene != now)
            {
                scene = now;
                line = -1;
                foreach (var f in cast) f?.Frame.gameObject.SetActive(false);
                if (sits)
                {
                    set.Stand(a, place + new Vector3(gap - .84f, 0, .05f), 90, true);
                    set.Stand(b, place + new Vector3(gap + .84f, 0, .05f), -90, true);
                    a.Hands = b.Hands = FolkHands.Table;
                }
                else
                {
                    set.Stand(a, place + new Vector3(-.62f, 0, -.2f), 62, false);
                    set.Stand(b, place + new Vector3(.62f, 0, -.2f), -62, false);
                    a.Hands = FolkHands.Swing;
                    b.Hands = FolkHands.Fold;
                }
            }
            int said = Mathf.Clamp((int)((at - .6f) / LineTime), 0, sc.Lines.Length - 1);
            bool first = said % 2 == 0, speaking = !intro && !outro && at > .6f && at - .6f - said * LineTime < LineTime * .74f;
            line = said;
            var who = first ? sc.A : sc.B;
            band.gameObject.SetActive(!intro && !outro);
            caption.text = intro || outro || at < .6f ? "" : $"<color=#FFD27A>{roles[who].name}:</color> {sc.Lines[said]}";
            var (speaker, listener) = first ? (a, b) : (b, a);
            Vector3 Face(Folk f) => f.HeadTop - Vector3.up * .17f;
            a.Look = Face(b);
            b.Look = Face(a);
            speaker.Talking = speaking;
            listener.Talking = false;
            Voice = speaking ? who is 1 or 3 ? 1.32f : who == 2 ? 1.08f : .92f : 0;
            a.Mood = b.Mood = now == 2 ? -.35f : .3f;
            a.Tick(dt, 0);
            b.Tick(dt, 0);
            // Kesmeler: sahne geniş planla açılır, sonra konuşanın omuz üstü planına geçilir.
            var mid = place + new Vector3(sits ? gap : 0, sits ? 1.06f : 1.32f, 0);
            if (at < 2.6f || said == 3 && at - .6f - said * LineTime > LineTime * .5f)
                set.Shoot(mid + new Vector3(.25f * Mathf.Sin(t * .2f), .32f, 4.3f), mid + new Vector3(0, -.05f, 0), 34);
            else
            {
                var face = Page.root ? speakerAt(speaker) : mid;
                float side = first ? 1 : -1;
                set.Shoot(face + new Vector3(side * 1.05f, .05f, 1.75f - .03f * Mathf.Repeat(t, LineTime)), face + new Vector3(side * .10f, -.10f, 0), 27);
            }
            Vector3 speakerAt(Folk f) => f.Frame.parent.InverseTransformPoint(Face(f));
        }
    }

    // ---------- Maç ----------

    internal sealed class TvMatch : TvShow
    {
        readonly Transform host;
        MatchScreen game;
        RawImage film;
        readonly Text score, clock, note;
        readonly Image flash;
        MatchDay? on;
        int home, away;
        float cheer;

        internal TvMatch(Transform canvas) : base(canvas, "Kanal 3")
        {
            host = canvas.parent;
            var top = ScreenKit.Plate(Page, -92, 164, 316, 34, new Color(.05f, .07f, .16f, .92f), 6);
            score = ScreenKit.Txt(top.transform, "", 18, 0, 270, 32, 18, Color.white, heavy: true);
            var left = ScreenKit.Plate(Page, -228, 164, 52, 34, ScreenKit.Hex("C8262E"), 6);
            clock = ScreenKit.Txt(left.transform, "", 0, 0, 52, 32, 18, Color.white, heavy: true);
            var logo = Say(196, 164, 110, 28, 19, new Color(1, 1, 1, .85f));
            logo.text = "SPOR 3";
            ScreenKit.Plate(Page, 0, -170, 512, 44, new Color(.05f, .07f, .16f, .9f), 0);
            note = Say(0, -170, 496, 40, 18, Color.white, false);
            flash = ScreenKit.Plate(Page, 0, 0, 420, 96, ScreenKit.Hex("C8262E", .92f), 12);
            ScreenKit.Txt(flash.transform, "GOOOL!", 0, 0, 400, 90, 62, Color.white, heavy: true);
        }

        internal override string Name => "Kanal 3: Maç";
        internal override Color Glow => new(.52f, 1, .62f);
        internal override float Loud => .16f; // tribün uğultusu

        internal override void Open()
        {
            game = MatchScreen.Film(host);
            film = Film(game.Picture);
            // Saha görüntüsü geniş ekrandır; üstte ve altta bant kalır.
            film.rectTransform.sizeDelta = new Vector2(512, 288);
            on = null;
        }

        internal override void Close()
        {
            if (game) UnityEngine.Object.Destroy(game.gameObject);
            if (film) UnityEngine.Object.Destroy(film.gameObject);
        }

        // Günün maçı: oynanıyorsa canlı, değilse son oynananın özeti. Goller maçın numarasından gelir, herkes aynı sonucu görür.
        static MatchDay Pick(float minute, out bool live)
        {
            var today = new System.Collections.Generic.List<MatchDay>(MatchDay.From(Day, 1));
            foreach (var m in today) if (minute >= m.Minute && minute < m.Minute + MatchDay.Length) { live = true; return m; }
            live = false;
            for (int i = today.Count - 1; i >= 0; i--) if (minute >= today[i].Minute) return today[i];
            return new MatchDay(Mathf.Max(0, today[0].Id - 1));
        }

        internal override void Draw(float t, float dt)
        {
            float minute = S != null ? S.Data.minute : (float)DateTime.Now.TimeOfDay.TotalMinutes;
            var m = Pick(minute, out bool live);
            float at = live ? minute - m.Minute : t * 1.6f % (MatchDay.Length + 6);
            var (h, a) = m.GoalsAt(at);
            if (on is not { } was || was.Id != m.Id) { on = m; (home, away) = (h, a); cheer = 0; }
            if (h > home || a > away) { game.Score(h > home); cheer = 4; ScreenSound.Play("gol", .35f); }
            Voice = cheer > 0 ? .86f : .62f;
            (home, away) = (h, a);
            cheer -= dt;
            game.Show(m, h, a, at, "", "");
            game.Step(dt);
            score.text = $"{MatchDay.Teams[m.Home]}  {h} - {a}  {MatchDay.Teams[m.Away]}";
            clock.text = at is >= 47 and < 62 ? "DA" : $"{Mathf.Min(90, (int)(at < 47 ? at : at - 15))}'";
            flash.gameObject.SetActive(cheer > 1 && (int)(cheer * 5) % 5 != 0);
            note.text = live ? $"CANLI  ·  {MatchDay.GradeNames[m.Grade]}" : $"Maçın özeti  ·  {MatchDay.GradeNames[m.Grade]}  ·  günün maçları 17:00 ve 20:30'da";
        }
    }

    // ---------- Bilgi yarışması ----------

    internal sealed class TvQuiz : TvShow
    {
        static readonly Color blue = new(.08f, .12f, .40f, .95f), gold = new(1, .80f, .30f), good = new(.13f, .58f, .30f, 1), bad = new(.70f, .13f, .16f, 1);
        readonly Transform canvas;
        TvSet set;
        RawImage film;
        Folk host;
        readonly Text question, prize, line;
        readonly Image[] plates = new Image[4];
        readonly Text[] options = new Text[4];
        readonly Image[] steps = new Image[5];
        int picked = -1, correct = -1;  // son verilen cevap ve doğrusu; sonuç gösterilirken dolu
        bool held;                       // çekildi ya da bitti
        float until, autoAt;
        QuizQuestion asked;
        int[] order;
        string said = "";

        internal TvQuiz(Transform canvas) : base(canvas, "Kanal 12")
        {
            this.canvas = canvas;
            var top = ScreenKit.Plate(Page, 0, -36, 496, 62, blue, 12);
            ScreenKit.Rim(top.transform, new Color(1, .8f, .3f, .8f), 12, 2);
            question = ScreenKit.Txt(top.transform, "", 0, 0, 476, 58, 21, Color.white, heavy: true);
            for (int i = 0; i < 4; i++)
            {
                plates[i] = ScreenKit.Plate(Page, i % 2 == 0 ? -125 : 125, i < 2 ? -92 : -136, 244, 38, blue, 12);
                ScreenKit.Rim(plates[i].transform, new Color(.5f, .66f, 1, .7f), 12, 1.5f);
                options[i] = ScreenKit.Txt(plates[i].transform, "", 6, 0, 224, 36, 18, Color.white, TextAnchor.MiddleLeft, true);
                options[i].supportRichText = true;
            }
            for (int i = 0; i < 5; i++)
            {
                steps[i] = ScreenKit.Plate(Page, 206, 34 + i * 27, 92, 24, blue, 8);
                ScreenKit.Txt(steps[i].transform, ScreenKit.Cash(CareerState.QuizMoney[i]), 0, 0, 90, 22, 15, i + 1 == CareerState.QuizSafe ? gold : Color.white, heavy: true);
            }
            prize = Say(0, -174, 500, 28, 17, gold);
            line = Say(-40, 168, 420, 28, 18, Color.white);
        }

        internal override string Name => "Kanal 12: Beş Basamak";
        internal override Color Glow => new(.56f, .66f, 1);
        internal override string Hint => S == null ? null : S.CanQuiz ? "[1] Yarışmaya katıl" : S.QuizOpen ? S.QuizHeld > 0 ? $"[1-4] Cevapla · [5] Çekil, {ScreenKit.Cash(S.QuizHeld)}" : "[1-4] Cevapla" : null;

        internal override void Open()
        {
            set = new TvSet(canvas.parent, true);
            host = set.Add(4, 4, 0, 12);
            if (host != null) { set.Stand(host, new Vector3(0, 0, -.35f), 0, false); host.Hands = FolkHands.Wide; }
            film = Film(set.Frame);
            picked = -1;
            Next();
        }

        internal override void Close()
        {
            set?.Free();
            set = null;
            if (film) UnityEngine.Object.Destroy(film.gameObject);
        }

        int demo;
        // Oyuncu yarışmıyorsa stüdyodaki yarışmacının soruları döner.
        void Next()
        {
            picked = correct = -1;
            if (S is { QuizOpen: true }) { asked = S.QuizNow(out order); said = S.Tv.step == 0 ? "Evden katılan yarışmacımız hazır, başlıyoruz!" : S.Tv.step == 4 ? "Büyük ödül sorusu! Acele yok." : "Doğru! Sıradaki soru geliyor."; }
            else
            {
                demo++;
                int k = (Day * 13 + demo * 7) % Quiz.All.Length;
                asked = Quiz.All[k];
                order = k % 4 == 0 ? new[] { 2, 0, 3, 1 } : k % 4 == 1 ? new[] { 0, 3, 1, 2 } : k % 4 == 2 ? new[] { 1, 2, 0, 3 } : new[] { 3, 1, 2, 0 };
                said = S is { CanQuiz: true } ? "Evden katılmak ister misin? Kumandanın 1 tuşuna bas!" : "Stüdyodaki yarışmacımızla devam ediyoruz.";
                autoAt = Time.time + 9;
            }
            speakUntil = Time.time + 3;
        }
        float speakUntil;

        internal override void Press(int digit)
        {
            if (S == null || Time.time < until) return;
            if (S.CanQuiz)
            {
                if (digit != 1 || !S.StartQuiz()) return;
                ScreenSound.Play("ac");
                CareerMode.Save();
                Next();
                until = Time.time + .4f;
                return;
            }
            if (!S.QuizOpen) return;
            if (digit == 5)
            {
                int money = S.QuizHeld;
                if (!S.LeaveQuiz()) return;
                said = $"Güzel karar! {ScreenKit.Cash(money)} senin.";
                Paid(true);
                return;
            }
            if (digit is < 1 or > 4) return;
            picked = digit - 1;
            int before = S.Tv.step;
            bool ok = S.AnswerQuiz(picked, out correct);
            until = Time.time + 2.6f;
            speakUntil = Time.time + 2.4f;
            ScreenSound.Play(ok ? "kazan1" : "kaybet", .6f);
            said = ok ? S.Tv.step == CareerState.QuizMoney.Length ? "Beş basamak da tamam! Büyük ödül senin!" : "Doğru cevap!" : before >= CareerState.QuizSafe ? $"Olmadı ama {ScreenKit.Cash(CareerState.QuizMoney[CareerState.QuizSafe - 1])} cebinde." : "Maalesef yanlış. Yarın yine bekleriz.";
            if (S.QuizOpen) CareerMode.Save(); else Paid(ok);
        }

        void Paid(bool won)
        {
            held = true;
            until = Time.time + 4.5f;
            speakUntil = Time.time + 3;
            CareerMode.Paid();
            if (won) ScreenSound.Play("kazan1", .7f);
        }

        internal override void Draw(float t, float dt)
        {
            if (picked >= 0 && Time.time > until) { held = false; Next(); }
            else if (held && Time.time > until) { held = false; Next(); }
            bool mine = S is { QuizOpen: true };
            if (!mine && picked < 0 && !held && Time.time > autoAt)
            {
                correct = Array.IndexOf(order, 0);
                picked = demo % 4 == 0 ? (correct + 1) % 4 : correct;
                until = Time.time + 2.6f;
                said = picked == correct ? "Doğru cevap!" : "Maalesef yanlış cevap.";
                speakUntil = Time.time + 2;
            }
            question.text = asked.Text;
            for (int i = 0; i < 4; i++)
            {
                options[i].text = $"<color=#FFCB4A>{i + 1}</color>  {asked.Options[order[i]]}";
                plates[i].color = picked < 0 ? blue : i == correct ? good : i == picked ? bad : blue;
            }
            int step = S != null && S.QuizToday ? S.Tv.step : demo % 5;
            for (int i = 0; i < 5; i++) steps[i].color = i < step ? good : i == step ? new Color(.78f, .52f, .10f, 1) : blue;
            prize.text = mine ? S.QuizHeld > 0 ? $"Cebinde {ScreenKit.Cash(S.QuizHeld)}  ·  5'e basıp çekilebilirsin" : "İkinci soruyu geçersen eli boş dönmezsin" : S is { CanQuiz: true } ? "Evden katıl: 1 tuşu  ·  günde bir hak" : "BEŞ BASAMAK  ·  her gün Kanal 12'de";
            line.text = said;
            if (host == null) return;
            host.Talking = Time.time < speakUntil;
            Voice = host.Talking ? 1.05f : 0;
            host.Mood = picked >= 0 && picked != correct ? -.4f : .8f;
            host.Hands = picked >= 0 && picked == correct ? FolkHands.Clap : FolkHands.Wide;
            host.Look = null;
            host.Tick(dt, 0);
            var face = new Vector3(0, 1.42f, -.35f);
            set.Shoot(new Vector3(.5f * Mathf.Sin(t * .17f), 1.52f, 3.6f), face + new Vector3(.10f, -.42f, 0), 33);
        }
    }
}
