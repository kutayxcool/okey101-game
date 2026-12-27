using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Ortak mahallenin ekranları: menüdeki kurma ve katılma sayfası, arkadaş defteri (Y), havale, ortaklık teklifi,
    // masa bekleme kâğıdı, uyku karartması ve arkadaşların başındaki adlar.
    public sealed partial class Interface
    {
        const string TownAddress = "okey_mahalle_adres";
        bool townOpen;
        RectTransform townChip;
        Text townChipText, bedText;
        CanvasGroup bedShade;
        bool bedOn;
        readonly Dictionary<int, Text> townTags = new();

        // ---------- Menü ----------

        internal void TownPage()
        {
            NotebookPanel("Ortak Mahalle", "EN ÇOK 4 ARKADAŞ  ·  HERKESİN CEBİ AYRI", WorldPage);
            string[] rules =
            {
                "Aynı sokakta, aynı saatte yaşarsınız.",
                "Para, ev ve borç herkesin kendisinindir.",
                "Havale yapar, mekânlara ortak olursunuz.",
                "Masa kurar, evlere misafir gidersiniz.",
                "Herkes yatınca sabah olur."
            };
            for (int i = 0; i < rules.Length; i++) CareerLine(card, "•  " + rules[i], 254 - i * 30, 20, 540, align: TextAnchor.MiddleLeft, x: 0);
            NoteLabel(card, "Oyuncu adı:", -186, 102, 22, 180, NotebookInk, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
            var name = NoteField(prefs.name, 102, 360, 96, height: 46);

            var saved = TownRoom.Saved();
            bool any = saved != null && saved.members.Count > 0;
            if (any) CareerLine(card, $"Mahallen: {saved.day + 1}. gün   ·   {string.Join(", ", saved.members.Take(6).Select(m => m.name))}", 60, 20, 560, NotebookGreen, FontStyle.Bold, x: 0);
            void Host(bool online, bool fresh) { if (SaveName(name.text)) TownLife.Found(app, online, fresh); }
            string verb = any ? "Aç" : "Kur";
            NoteButton(card, "İnternette " + verb + " (kodla)", 12, () => Host(true, false), x: -134, w: 256, h: 54, inkHex: NotebookGreen, fontSize: 21, stamped: true, rimHex: "175C3699");
            NoteButton(card, "Aynı Ağda " + verb, 12, () => Host(false, false), x: 134, w: 256, h: 54, inkHex: NotebookGreen, fontSize: 21, stamped: true, rimHex: "175C3699");
            if (any)
            {
                bool armed = false;
                Button b = null;
                b = NoteButton(card, "Baştan yeni bir mahalle kur", -42, () =>
                {
                    if (armed) { Host(true, true); return; }
                    armed = true;
                    b.GetComponentInChildren<Text>().text = "Eski mahalle silinir. Tekrar tıkla";
                }, w: 380, h: 38, inkHex: NotebookRed, fontSize: 18);
            }
            NoteRule(card, -76, 540, "A8231B44");
            NoteLabel(card, "Arkadaşının mahallesine katıl", 0, -102, 20, 440, NotebookRed, 28, FontStyle.Bold);
            var where = NoteField(PlayerPrefs.GetString(TownAddress, ""), -152, 460, 0, charLimit: 21, height: 52, placeholderText: "Mahalle kodu ya da aynı ağdaki IP adresi");
            where.textComponent.fontSize = 26;
            NoteButton(card, "❂   Mahalleye Katıl", -222, () => { if (SaveName(name.text)) JoinTown(where.text); },
                w: 500, h: 56, inkHex: NotebookDeep, fontSize: 25, stamped: true, rimHex: "1B335C99");
        }

        void JoinTown(string where)
        {
            where = where.Trim();
            var parts = where.Split(':');
            ushort port = TownWire.DefaultPort;
            if (parts.Length <= 2 && IPAddress.TryParse(parts[0], out var ip) && ip.AddressFamily == AddressFamily.InterNetwork && parts[0].Contains('.')
                && (parts.Length == 1 || ushort.TryParse(parts[1], out port) && port > 0))
            {
                PlayerPrefs.SetString(TownAddress, where);
                TownLife.Join(app, null, ip.ToString(), port);
                return;
            }
            string code = RelayConnector.NormalizeCode(where);
            if (!RelayConnector.LooksLikeCode(code)) { Toast("Kodu ya da IP adresini kontrol et."); return; }
            PlayerPrefs.SetString(TownAddress, code);
            TownLife.Join(app, code, null);
        }

        /// <summary>Oyuncu adını denetleyip kaydeder.</summary>
        bool SaveName(string name)
        {
            string n = name.Trim();
            if (n.Length == 0 || n.Any(c => c == '<' || c == '>' || char.IsControl(c)) || n.StartsWith("Bot · ", StringComparison.OrdinalIgnoreCase))
            { Toast("Geçerli bir ad yazın."); return false; }
            prefs.name = n;
            prefs.Apply(true);
            return true;
        }

        static string LocalAddresses(string gap = "    ")
        {
            try
            {
                // Sanal bağdaştırıcılar (ağ geçidi olmayanlar) gösterilmez: arkadaş onlardan bağlanamaz.
                var real = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up && n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))
                    .SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(u => u.Address)
                    .Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => a.ToString()).Distinct().ToArray();
                if (real.Length > 0) return string.Join(gap, real);
            }
            catch (Exception e) when (e is NetworkInformationException or NotImplementedException) { }
            try
            {
                return string.Join(gap, Dns.GetHostAddresses(Dns.GetHostName())
                    .Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => a.ToString()).DefaultIfEmpty("127.0.0.1"));
            }
            catch (SocketException) { return "127.0.0.1"; }
        }

        internal void TownWaiting(string text)
        {
            NotebookPanel("Arkadaşlarla Oyna", null, () => { if (TownLife.Current) TownLife.Current.Close(); WorldPage(); });
            NoteLabel(card, text, 0, 60, 24, 540, NotebookInk, 60, FontStyle.Bold);
        }

        internal void EnterTown()
        {
            if (HouseMode.Active) return;
            EnterHouse(true);
            CareerMode.BeginTown(this, TownLife.Current, false);
            TownChanged();
        }

        // ---------- Köşe bilgisi, adlar ve uyku ----------

        void BuildTown()
        {
            townTags.Clear();
            townChip = null;
            bedShade = null;
            bedOn = false;
            if (!TownLife.On) return;
            townChip = HudCard("Arkadaşlar", 22);
            townChipText = HudLine(townChip, 11, 11, HudText, HudW - 24, false, FontStyle.Bold);
            townChipText.resizeTextForBestFit = true;
            (townChipText.resizeTextMinSize, townChipText.resizeTextMaxSize) = (8, 11);
            var shade = Box(careerRoot, 0, 0, 0, 0, "04060B");
            Stretch(shade);
            bedShade = shade.gameObject.AddComponent<CanvasGroup>();
            bedShade.alpha = 0;
            bedShade.blocksRaycasts = false;
            bedText = NoteLabel(shade, "", 0, 30, 30, 900, Cream, 190, FontStyle.Bold);
            TownChanged();
        }

        /// <summary>Mahallede bir şey değişti: köşe yazısı ve açık defter yenilenir.</summary>
        internal void TownChanged()
        {
            if (!TownLife.On || !careerRoot) return;
            var t = TownLife.Current;
            if (townChipText)
            {
                int n = t.Friends.Count() + 1;
                string line = t.Asked != null ? "Ortaklık teklifi var" : n > 1 ? t.World ? $"Dünyada {n} kişisiniz" : $"Mahallede {n} kişisiniz" : t.Founder && t.Online ? t.World ? $"Dünya kodu {t.Code}" : $"Mahalle kodu {t.Code}" : "Arkadaş bekleniyor";
                townChipText.text = t.Lost ? "Bağlantı koptu, deneniyor…" : line + "   ·   Y";
                townChipText.color = ColorOf(t.Lost ? "FF9E94" : t.Asked != null ? "FFD27A" : HudText);
            }
            if (townOpen) TownPanel();
        }

        internal void TownClear()
        {
            townOpen = worldOpen = false;
            // Kurucu dünyasını kapatıp oynamayı sürdürürken köşe yazısı ve karartma kalmasın.
            foreach (var tag in townTags.Values) if (tag) UnityEngine.Object.Destroy(tag.gameObject);
            if (townChip) UnityEngine.Object.Destroy(townChip.gameObject);
            if (bedShade) UnityEngine.Object.Destroy(bedShade.gameObject);
            bedOn = false;
            townTags.Clear();
            townChip = null;
            townChipText = null;
            bedShade = null;
        }

        internal void TownBed(bool on) => bedOn = on;

        /// <summary>Her kare: arkadaşların adı başlarının üstünde durur, uyku karartması yavaşça gelir.</summary>
        internal void TownTags(TownLife t)
        {
            if (!careerRoot) return;
            if (townChip) townChip.gameObject.SetActive(careerCard.gameObject.activeSelf);
            if (bedShade)
            {
                bedShade.alpha = Mathf.MoveTowards(bedShade.alpha, bedOn ? .84f : 0, Time.unscaledDeltaTime * 1.2f);
                if (bedOn) bedText.text = $"Uyuyorsun…   {CareerMode.State.Clock}\n{t.BedLine}\n[F] Uyanık kal";
            }
            foreach (var tag in townTags.Values) if (tag) tag.gameObject.SetActive(false);
            var eye = HouseMode.Eye;
            if (!eye || bedOn || careerFade.alpha > .5f || careerPage && !CareerMode.Waiting) return;
            foreach (var (m, who) in t.Seen)
            {
                if (m == CityFight.Against) continue;
                var head = who.HeadTop + Vector3.up * .24f;
                float far = Vector3.Distance(eye.transform.position, head);
                var at = eye.WorldToScreenPoint(head);
                // Duvarın arkasındakinin adı görünmez.
                bool plain = far <= 18 && at.z >= .2f && !Physics.Linecast(eye.transform.position, who.HeadTop - Vector3.up * .12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (!plain && far < 5) continue;
                if (!townTags.TryGetValue(m, out var tag) || !tag)
                {
                    tag = townTags[m] = Label(careerRoot, "", 0, 0, 17, 260, Cream, 44, FontStyle.Bold);
                    tag.supportRichText = true;
                    tag.transform.SetAsFirstSibling();
                    var edge = tag.gameObject.AddComponent<Outline>();
                    edge.effectColor = new Color(0, 0, 0, .75f);
                    edge.effectDistance = new Vector2(1.2f, -1.2f);
                }
                tag.gameObject.SetActive(true);
                if (!plain) { FarTag(tag, t.NameOf(m), head, eye, far); continue; }
                tag.text = t.NameOf(m);
                tag.color = new Color(1, .95f, .84f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(careerRoot, at, null, out var local);
                tag.rectTransform.anchoredPosition = local;
            }
        }

        // ---------- Arkadaş defteri ----------

        internal void ToggleTown()
        {
            if (townOpen || worldOpen) CloseCareerPage();
            else if (HouseHud.Paused) return;
            else if (TownLife.On) TownPanel();
            else OpenWorldPanel();
        }

        void TownPanel()
        {
            var t = TownLife.Current;
            if (t.World) { WorldPanel(); return; }
            var ask = t.Asked;
            var mine = t.Mine;
            var folk = Enumerable.Range(0, t.Folk.Length).Where(m => t.Folk[m].here || m == t.Me).OrderBy(m => m != t.Me).ToList();
            var away = Enumerable.Range(0, t.Folk.Length).Where(m => !folk.Contains(m)).Select(t.NameOf).ToArray();
            var shops = t.Shops.Where(s => s.owner != t.Me || s.partners.Count > 0).Take(4).ToArray();
            float extra = (ask != null || mine != null ? 104 : 0) + (away.Length > 0 ? 28 : 0) + shops.Length * 28;
            float h = 332 + folk.Count * 66 + extra;
            var p = CareerPaper(840, h, "Mahalle", CloseCareerPage);
            townOpen = true;
            float y = (h - 40) / 2 - 92;
            // Çağırma bilgisi: internette kod, aynı ağda adres.
            if (t.Online)
            {
                CareerLine(p, $"Mahalle kodu   {t.Code}", y, 24, 420, NotebookRed, FontStyle.Bold, x: -40);
                Action(p, "Kopyala", y, () => { GUIUtility.systemCopyBuffer = t.Code; Toast("Mahalle kodu kopyalandı."); }, x: 220, w: 110, bg: Walnut, h: 34, fontSize: 15);
            }
            else CareerLine(p, t.Founder ? $"Aynı ağdaki arkadaşın şu adresi yazar:  {LocalAddresses("  ·  ")}{(t.Port == TownWire.DefaultPort ? "" : ":" + t.Port)}" : "Aynı ağdaki mahalledesin", y, 19, 720, NotebookDeep, FontStyle.Bold);
            y -= 34;
            NoteRule(p, y, 720, "A8231B33");
            y -= 34;
            foreach (int m in folk)
            {
                bool me = m == t.Me;
                NoteLabel(p, me ? t.NameOf(m) + "  (sen)" : t.NameOf(m), -210, y + 11, 24, 280, NotebookInk, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(p, me ? t.InBed ? "Uyuyor" : "Ayakta" : t.WhereIs(m), -210, y - 14, 17, 280, NotebookMuted, 26, FontStyle.Normal, TextAnchor.MiddleLeft);
                if (!me)
                {
                    int who = m;
                    if (t.TableOf(m) is { started: false } table) Action(p, "Masasına Katıl", y, () => TownJoin(table), x: 6, w: 160, bg: "B8893E", h: 40, fontSize: 16);
                    Action(p, "Para Gönder", y, () => TownMoney(who), x: 172, w: 150, bg: Pine, h: 40, fontSize: 16);
                    Action(p, "Evine Git", y, () => { CloseCareerPage(); t.Visit(who); }, x: 314, w: 116, bg: Walnut, h: 40, fontSize: 16);
                }
                else Action(p, "Ses Ayarı", y, () =>
                {
                    CloseCareerPage();
                    HouseHud.OpenModal(CloseTownVoice);
                    OpenVoiceCard(careerRoot);
                }, x: 314, w: 116, bg: Walnut, h: 40, fontSize: 16);
                y -= 66;
            }
            // El emeği kazancı: herkes kendi payına karar verir.
            CareerLine(p, "El emeği kazancım", y + 6, 19, 200, NotebookRed, FontStyle.Bold, x: -250);
            var money = CareerMode.State;
            for (int i = 0; i < CareerState.SplitNames.Length; i++)
            {
                int to = i;
                Action(p, CareerState.SplitNames[i], y + 6, () => { money.Split = to; CareerMode.Save(); TownPanel(); }, x: -48 + i * 182, w: 174, bg: money.Split == i ? Pine : Walnut, h: 38, fontSize: 16);
            }
            y -= 62;
            if (away.Length > 0) { CareerLine(p, "Şu an yok: " + string.Join(", ", away.Take(8)), y + 14, 17, 720, NotebookMuted); y -= 28; }
            foreach (var s in shops)
            {
                string part = s.partners.Count == 0 ? "" : ", ortakları " + string.Join(", ", s.partners.Select(x => x == t.Me ? "sen" : t.NameOf(x)));
                CareerLine(p, $"{ShopTitle(s)}: {(s.owner == t.Me ? "senin" : t.NameOf(s.owner))}{part}", y + 14, 18, 720, NotebookGreen, FontStyle.Bold);
                y -= 28;
            }
            if (ask != null)
            {
                NoteRule(p, y + 16, 720, "A8231B33");
                CareerLine(p, ask.sale ? $"{ask.name}, {TownLife.TitleOf(ask.venue, ask.title)} için sana hisse satıyor. Bedeli {Cash(ask.cut)}."
                    : $"{ask.name} seninle {TownLife.TitleOf(ask.venue, ask.title)} almak istiyor. Fiyat {Cash(ask.price)}, senin payın {Cash(ask.cut)}.", y - 6, 20, 720, NotebookDeep, FontStyle.Bold);
                Action(p, "Ortak Ol", y - 48, () => { if (t.Reply(ask, true, out var why)) CloseCareerPage(); else { CloseCareerPage(); Toast(why); } }, x: 120, w: 190, bg: Pine, h: 40, fontSize: 17);
                Action(p, "İstemem", y - 48, () => { t.Reply(ask, false, out _); CloseCareerPage(); }, x: -80, w: 160, bg: Crimson, h: 40, fontSize: 16);
            }
            else if (mine != null)
            {
                NoteRule(p, y + 16, 720, "A8231B33");
                CareerLine(p, $"{TownLife.TitleOf(mine.venue, mine.title)} teklifin bekliyor:  " + string.Join("   ", mine.partners.Select((x, i) => t.NameOf(x) + (mine.paid[i] ? " ✓" : " …"))), y - 6, 20, 720, NotebookDeep, FontStyle.Bold);
                Action(p, "Teklifi Geri Çek", y - 48, () => { t.Withdraw(); CloseCareerPage(); }, x: 20, w: 200, bg: Crimson, h: 40, fontSize: 16);
            }
            Action(p, "Kapat", -(h - 40) / 2 + 44, CloseCareerPage, x: 20, w: 180, bg: Crimson, h: 42, fontSize: 17);
        }

        internal static string ShopTitle(TownShop s)
        {
            try { return TownLife.TitleOf(s.kind, JsonUtility.FromJson<VenueData>(s.data).title); }
            catch (ArgumentException) { return VenueSpec.All[s.kind].Titles[0]; }
        }

        void CloseTownVoice()
        {
            CloseVoiceCard();
            HouseHud.CloseModal();
        }

        /// <summary>Sokakta arkadaşa bakıp E'ye basınca açılan küçük kâğıt.</summary>
        internal void TownFriend(int m)
        {
            var t = TownLife.Current;
            if (!t.Here(m)) return;
            var table = t.TableOf(m);
            bool open = table is { started: false };
            var p = CareerPaper(560, open ? 420 : 368, t.NameOf(m), CloseCareerPage);
            float y = open ? 52 : 26;
            CareerLine(p, t.WhereIs(m), y + 44, 21, 460, NotebookGreen, FontStyle.Bold, x: 20);
            if (open) { Action(p, "Masasına Katıl", y, () => TownJoin(table), x: 20, w: 300, bg: "B8893E", h: 44, fontSize: 18); y -= 52; }
            Action(p, "Para Gönder", y, () => TownMoney(m), x: 20, w: 300, bg: Pine, h: 44, fontSize: 18);
            if (t.World) Action(p, "Ortak Hesap", y - 52, WorldPanel, x: 20, w: 300, bg: Walnut, h: 44, fontSize: 18);
            else Action(p, "Evine Git", y - 52, () => { CloseCareerPage(); t.Visit(m); }, x: 20, w: 300, bg: Walnut, h: 44, fontSize: 18);
            Action(p, "Kapat", y - 108, CloseCareerPage, x: 20, w: 160, bg: Crimson, h: 40, fontSize: 16);
        }

        void TownMoney(int m)
        {
            var t = TownLife.Current;
            var s = CareerMode.State;
            string name = t.NameOf(m);
            var p = CareerPaper(620, 360, name + " için havale", CloseCareerPage);
            if (s.Money <= 0)
            {
                CareerLine(p, "Hesabında para yok.", 20, 23, 500, NotebookRed, FontStyle.Bold);
                Action(p, "Kapat", -100, CloseCareerPage, x: 20, w: 180, bg: Crimson, h: 42, fontSize: 17);
                return;
            }
            CareerLine(p, $"Hesabında {Cash(s.Money)} var. Para hemen geçer, geri alınmaz.", 60, 21, 500, NotebookDeep, FontStyle.Bold);
            int max = (int)Math.Min(999999999, s.Money);
            app.casinoChip = Mathf.Clamp(1000, 1, max);
            AmountPicker(p, 20, -4, 520, 1, max, "Tutar", "hesabın", Cash);
            Action(p, "Gönder", -112, () =>
            {
                int sum = app.casinoChip;
                CloseCareerPage();
                Toast(t.Pay(m, sum) ? $"{name} hesabına {Cash(sum)} gönderdin." : "Havale yapılamadı.");
                ScreenSound.Play("para", .6f);
            }, x: 126, w: 200, bg: Pine, h: 44, fontSize: 18);
            Action(p, "Vazgeç", -112, CloseCareerPage, x: -94, w: 170, bg: Crimson, h: 44, fontSize: 17);
        }

        // ---------- Aynı masada ----------

        static string TownPlace(TownTable t) => t.flat >= 0 && TownLife.Shared ? "Evde" : t.flat >= 0 ? TownLife.Current.NameOf(t.flat) + " evinde" : CareerState.VenueNames[Mathf.Clamp(t.venue, 0, CareerState.VenueNames.Length - 1)];

        /// <summary>Mutfak masasında kurulacak oyunun seçimi.</summary>
        internal void HomeGames(int table)
        {
            var town = TownLife.Current;
            var spot = careerRunner.Tables[table];
            if (town && town.At(CareerPlace.Home, spot.At) is { } open) { TownJoin(open); return; }
            var p = CareerPaper(680, 470, "Evde Oyun", CloseCareerPage);
            bool any = town && town.Friends.Any();
            CareerLine(p, any ? "Seçtiğin oyuna mahalledeki arkadaşların çağrılır." : "Evde misafirle oynanır. Mahalleye bir arkadaşın gelince kurabilirsin.", 126, 21, 580, any ? NotebookInk : NotebookRed, any ? FontStyle.Normal : FontStyle.Bold);
            var games = CareerState.OwnGames;
            for (int i = 0; i < games.Length; i++)
            {
                int game = games[i];
                Action(p, RoomRules.GameNames[game], 76 - i / 3 * 46, () => { spot.Game = game; if (any) CareerSitPanel(table); }, x: 20 + (i % 3 - 1) * 192, w: 184, bg: any ? Pine : Walnut, h: 40, fontSize: 17);
            }
            Action(p, "Vazgeç", -174, CloseCareerPage, x: 20, w: 190, bg: Crimson, h: 42, fontSize: 17);
        }

        /// <summary>Evdeki oyun masasında ne oynanacağı.</summary>
        internal void FunGames(int table)
        {
            var town = TownLife.Current;
            var spot = careerRunner.Tables[table];
            if (town && town.At(CareerPlace.Home, spot.At) is { } open) { TownJoin(open); return; }
            var games = CareerState.OwnGames;
            int rows = (games.Length + 2) / 3;
            var p = CareerPaper(680, 280 + rows * 46, "Evde Oyun", CloseCareerPage);
            float y = 24 + rows * 23;
            CareerLine(p, "Eğlencesine oynanır: para konmaz, cebin ve ünün değişmez.", y, 21, 580, NotebookGreen, FontStyle.Bold);
            for (int i = 0; i < games.Length; i++)
            {
                int game = games[i];
                Action(p, RoomRules.GameNames[game], y - 50 - i / 3 * 46, () => { spot.Game = game; FunPanel(table, game); }, x: 20 + (i % 3 - 1) * 192, w: 184, bg: Pine, h: 40, fontSize: 17);
            }
            Action(p, "Vazgeç", y - 62 - rows * 46, CloseCareerPage, x: 20, w: 190, bg: Crimson, h: 42, fontSize: 17);
        }

        /// <summary>Evdeki masaya bahissiz oturma kâğıdı; kumar masasında herkesin önüne aynı fasulye konur.</summary>
        internal void FunPanel(int table, int game)
        {
            var town = TownLife.Current;
            var s = CareerMode.State;
            var spot = careerRunner.Tables[table];
            if (town && town.At(CareerPlace.Home, spot.At) is { } open) { TownJoin(open); return; }
            bool friends = TownLife.On && !town.Lost && town.Friends.Any(), casino = RoomRules.IsCasinoGame(game);
            bool ok = casino ? s.CanJoin(game, CareerVenue.Ev, out var why) : s.CanPlay(game, 0, out why, CareerVenue.Ev);
            var p = CareerPaper(640, 360, RoomRules.GameNames[game] + " Masası", CloseCareerPage);
            CareerLine(p, casino ? $"Herkesin önünde {CareerState.BeanBag:N0} fasulye".Replace(',', '.') : CareerStakes(game, spot.Variant).Split('\n')[0], 76, 24, 540, NotebookDeep, FontStyle.Bold);
            CareerLine(p, casino ? $"En küçük bahis {s.CasinoMinimum(game, CareerVenue.Ev)} fasulye. Biterse kalkıp yeniden oturursun." : "Eğlencesine: para konmaz, cebin ve ünün değişmez.", 42, 21, 540);
            CareerLine(p, s.InTown || casino ? $"Saat {s.Clock}, sen oynarken de işler" : $"Saat {s.Clock}, yaklaşık {CareerTime(s.TableMinutes(game))} sürer", 10, 21, 520, NotebookGreen);
            if (!ok)
            {
                CareerLine(p, why, -34, 21, 520, NotebookRed, FontStyle.Bold);
                Action(p, "Kapat", -112, CloseCareerPage, x: 20, w: 200, bg: Crimson, h: 42, fontSize: 17);
                return;
            }
            CareerLine(p, friends ? "Arkadaşların da çağrılabilir, boş koltuklara komşular oturur." : "Karşına komşular oturur.", -34, 19, 520, NotebookMuted);
            Action(p, "Oyna", -112, () => { CloseCareerPage(); careerRunner.Sit(table, 0, game); }, x: friends ? 14 : 130, w: friends ? 170 : 210, bg: Pine, h: 44, fontSize: friends ? 17 : 18);
            if (friends) Action(p, "Arkadaşlarla", -112, () => { CloseCareerPage(); careerRunner.HostTable(table, 0, game); }, x: 198, w: 186, bg: "B8893E", h: 44, fontSize: 17);
            Action(p, "Vazgeç", -112, CloseCareerPage, x: friends ? -156 : -96, w: friends ? 150 : 170, bg: Crimson, h: 44, fontSize: 17);
        }

        /// <summary>Arkadaşın kurduğu masaya oturma kâğıdı.</summary>
        internal void TownJoin(TownTable t)
        {
            var town = TownLife.Current;
            var s = CareerMode.State;
            bool casino = RoomRules.IsCasinoGame(t.game), near = town.AtTable(t);
            string why;
            bool ok = casino ? s.CanJoin(t.game, (CareerVenue)t.venue, out why) : s.CanPlay(t.game, t.stake, out why, (CareerVenue)t.venue);
            var p = CareerPaper(640, 430, $"{town.NameOf(t.owner)} masa kurdu", CloseCareerPage);
            CareerLine(p, $"{RoomRules.GameNames[t.game]}  ·  {TownPlace(t)}", 98, 24, 540, NotebookRed, FontStyle.Bold);
            bool fun = t.venue == (int)CareerVenue.Ev && (casino || t.stake == 0);
            var lines = casino ? new[] { fun ? $"Herkesin önünde {CareerState.BeanBag} fasulye" : "Herkes kendi parasıyla oynar", "İstediğin elde kalkarsın" } : CareerStakes(t.game, t.variant).Split('\n');
            if (fun && !casino) lines[1] = "Kazanana alkış, kaybedene çay";
            CareerLine(p, lines[0], 58, 22, 540, NotebookDeep, FontStyle.Bold);
            CareerLine(p, lines[1], 26, 21, 540);
            CareerLine(p, fun ? "Eğlencesine, para konmaz" : casino ? $"Cebinde {Cash(s.Purse)}" : $"Bahis {Cash(t.stake)}, cebinde {Cash(s.Money)}", -14, 23, 540, NotebookGreen, FontStyle.Bold);
            CareerLine(p, !near ? "Önce masanın olduğu yere gitmelisin." : !ok ? why : t.seated >= t.seats ? "Masa dolu." : "Boş kalan koltuklara mahalleden birileri oturur.", -58, 20, 540, near && (!ok || t.seated >= t.seats) ? NotebookRed : NotebookMuted, FontStyle.Bold);
            if (!near)
                Action(p, t.flat >= 0 && !town.World ? "Evine Git" : "Oraya Git", -146, () => { CloseCareerPage(); town.GoTo(t); }, x: 130, w: 210, bg: Pine, h: 44, fontSize: 18);
            else if (ok && t.seated < t.seats)
                Action(p, "Masaya Otur", -146, () => { CloseCareerPage(); careerRunner.JoinTable(t); }, x: 130, w: 210, bg: Pine, h: 44, fontSize: 18);
            Action(p, "Vazgeç", -146, CloseCareerPage, x: -96, w: 170, bg: Crimson, h: 44, fontSize: 17);
        }

        /// <summary>Masa kuruldu, arkadaşlar bekleniyor. Görünüm henüz gelmediyse v boştur.</summary>
        internal void TownTableWait(Snapshot v, int game, int stake)
        {
            bool Used(int i) => !((v.IsPisti && !v.pistiFour || v.IsDama) && i % 2 == 1);
            var seats = v?.chairs == null ? new int[0] : Enumerable.Range(0, v.chairs.Length).Where(Used).ToArray();
            int people = seats.Count(i => !string.IsNullOrEmpty(v.chairs[i].name));
            float h = 300 + Mathf.Max(2, seats.Length) * 42, foot = -(h - 40) / 2 + 46, y = (h - 40) / 2 - 100;
            var p = CareerPaper(600, h, RoomRules.GameNames[game] + " Masası", () => app.Leave());
            CareerLine(p, careerRunner.FunTable ? "Eğlencesine, para konmaz" : RoomRules.IsCasinoGame(game) ? "Herkes kendi parasıyla oynar" : $"Bahis {Cash(stake)}", y, 23, 500, NotebookDeep, FontStyle.Bold, x: 20);
            y -= 46;
            if (v == null) CareerLine(p, TownLife.Current.Hosting || app.Host ? "Masa kuruluyor…" : "Masaya oturuluyor…", y - 20, 23, 500, x: 20);
            foreach (int i in seats)
            {
                int seat = i;
                string name = v.chairs[i].name;
                if (!string.IsNullOrEmpty(name)) CareerLine(p, $"{i + 1}. koltuk   {name}{(i == v.me ? "  (sen)" : "")}", y, 23, 440, NotebookInk, FontStyle.Bold, x: 20);
                else NoteButton(p, $"{i + 1}. koltuk   boş, buraya geç", y, () => { if (app.link) app.link.Send(Intent.ChangeSeat, seat); }, x: 20, w: 400, h: 36, inkHex: NotebookMuted, fontSize: 19);
                y -= 42;
            }
            bool host = v != null && app.Host;
            if (v != null) CareerLine(p, host ? people > 1 ? "Herkes hazırsa başlat. Boş koltuklar dolar." : "Arkadaşlarına haber gitti, gelmelerini bekle." : "Masayı kuran başlatınca el dağıtılır.", foot + 48, 19, 520, NotebookMuted, x: 20);
            if (host) Action(p, "Başlat", foot, () => { if (app.link) app.link.Send(Intent.Start); }, x: 126, w: 200, bg: Pine, h: 44, fontSize: 18);
            Action(p, "Masadan Kalk", foot, () => app.Leave(), x: host ? -94 : 20, w: 180, bg: Crimson, h: 44, fontSize: 17);
        }
    }
}
