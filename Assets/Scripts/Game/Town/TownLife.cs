using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>
    /// Ortak kariyerin bu bilgisayardaki yüzü: mahalleye bağlanır, saati ve sabahı kariyere uygular, arkadaşları
    /// gösterir. Para, eşya ve mekân kendi kaydındadır; ötekilere yalnızca gereken kadarı gider.
    /// </summary>
    internal sealed partial class TownLife : MonoBehaviour
    {
        internal static TownLife Current { get; private set; }
        /// <summary>Mahalleye girildi (kurucuysa kuruldu).</summary>
        internal static bool On => Current && Current.Me >= 0;
        internal static bool Volatile;     // deneme: kurucunun kaydına dokunulmaz

        Bootstrap app;
        TownWire wire;
        TownRoom room;                     // yalnızca kurucuda
        string code, address;
        ushort port;
        bool closing;
        float lostAt = -1, retryAt;

        internal bool Founder => room != null;
        internal bool Online => wire != null ? wire.Online : code != null;
        internal string Code => wire?.Code;
        internal ushort Port => wire?.Port ?? port;
        internal int Me { get; private set; } = -1;
        internal string Id { get; private set; }
        internal int Day { get; private set; }
        internal float Minute { get; private set; }
        internal TownFolk[] Folk { get; private set; } = new TownFolk[0];
        internal bool Lost => lostAt >= 0;
        CareerState S => CareerMode.State;
        internal CareerRunner Runner => HouseMode.Root ? HouseMode.Root.GetComponent<CareerRunner>() : null;
        Interface Ui => app.ui;

        internal string NameOf(int m) => (uint)m < (uint)Folk.Length ? Folk[m].name : "";
        internal bool Here(int m) => (uint)m < (uint)Folk.Length && Folk[m].here;
        /// <summary>Benden başka, şu an oyunda olanlar.</summary>
        internal IEnumerable<int> Friends { get { for (int m = 0; m < Folk.Length; m++) if (m != Me && Folk[m].here) yield return m; } }

        // ---------- Kurma ve katılma ----------

        static TownLife Make(Bootstrap app)
        {
            if (Current) Current.Close();
            Current = app.gameObject.AddComponent<TownLife>();
            Current.app = app;
            return Current;
        }

        TownHello Card() => new()
        {
            key = Settings.SeatKey, name = app.settings.name.Trim(), avatar = app.settings.avatar, look = app.settings.look, version = TownMsg.Version, rides = Garage()
        };

        // Motorlarımızın boyası, plakası ve neonu, model sırasıyla.
        static RideLook[] Garage()
        {
            var looks = new RideLook[CareerState.RideModels.Length];
            if (CareerMode.State != null) foreach (var r in CareerMode.State.Rides) looks[r.model] = new RideLook(r);
            return looks;
        }
        internal RideLook RideOf(int member, int model) => World && S?.RideOf(model) is { } shared ? new RideLook(shared) : (uint)member < (uint)Folk.Length && Folk[member].rides is { } own && model < own.Length ? own[model] : default;

        /// <summary>Mahalleyi kurar ya da kayıtlı olanı yeniden açar. Hata olursa menüde söylenir.</summary>
        internal static async void Found(Bootstrap app, bool online, bool fresh, ushort port = TownWire.DefaultPort)
        {
            var t = Make(app);
            app.ui?.TownWaiting(online ? "Mahalle internette kuruluyor…" : "Mahalle kuruluyor…");
            try
            {
                var wire = await TownWire.HostAsync(online, port);
                if (t.closing || !t) { wire.Dispose(); return; }
                t.wire = wire;
                t.room = new TownRoom(wire, fresh || Volatile ? null : TownRoom.Saved(), t.Got, !Volatile);
                Debug.Log($"OKEY mahalle kuruldu {(online ? "kod=" + wire.Code : "port=" + wire.Port)} gün={t.room.Town.Data.day}");
                t.Send(TownTag.Hello, t.Card());
            }
            catch (Exception e) { t.Failed(e); }
        }

        internal static async void Join(Bootstrap app, string code, string address, ushort port = TownWire.DefaultPort)
        {
            var t = Make(app);
            (t.code, t.address, t.port) = (code, address, port);
            app.ui?.TownWaiting("Arkadaşına bağlanılıyor…");
            try { await t.Dial(); }
            catch (Exception e) { t.Failed(e); }
        }

        async System.Threading.Tasks.Task Dial()
        {
            var line = await TownWire.JoinAsync(code, address, port);
            if (closing || !this) { line.Dispose(); return; }
            wire?.Dispose();
            wire = line;
            line.Came += _ => { if (wire == line) Send(TownTag.Hello, Card()); };
            line.Gone += _ => { if (wire == line) Dropped(); };
            line.Got += (_, bytes) => { if (wire == line) Got(bytes); };
        }

        void Failed(Exception e)
        {
            if (closing || !this) return;
            Debug.LogWarning("OKEY mahalle " + e);
            string why = e is InvalidOperationException ? e.Message : RelayConnector.Describe(e);
            Quit(why == RelayConnector.BadCode ? "Bu kod geçersiz ya da oyun kapanmış." : why);
        }

        // ---------- Kopma ----------

        // Kurucunun hattı kesilirse bir dakika boyunca yeniden denenir; saat o sürede durur.
        void Dropped()
        {
            if (closing) return;
            if (Me < 0) { Quit("Bağlanılamadı. Kodu ya da adresi kontrol et."); return; }
            if (Lost) return;
            lostAt = Time.unscaledTime;
            retryAt = lostAt + 1;
            Debug.Log("OKEY mahalle koptu");
            Ui?.Toast("Bağlantın koptu, yeniden bağlanılıyor…");
        }

        async void Retry()
        {
            retryAt = Time.unscaledTime + 9;
            try { await Dial(); }
            catch (Exception e) { Debug.LogWarning("OKEY mahalle deneme " + e.Message); }
        }

        /// <summary>Mahalleden çıkar ve menüye döner; kayıt yazılmıştır.</summary>
        internal void Quit(string why)
        {
            if (closing) return;
            bool playing = CareerMode.Active;
            Close();
            if (playing)
            {
                if (CareerMode.AtTable)
                {
                    CareerMode.Dropped(); // mahalle kapandı diye bahis yanmaz
                    app.Leave();
                }
                Ui?.LeaveHouse();
            }
            else Ui?.WorldPage();
            if (!string.IsNullOrEmpty(why)) app.Toast(why);
        }

        internal void Close()
        {
            if (closing) return;
            closing = true;
            S?.LeaveTown();
            room?.Save();
            room?.Farewell();
            foreach (var a in people.Values) a.Free();
            people.Clear();
            HideRidden();
            StreetOver();
            Ui?.TownClear();
            wire?.Dispose();
            if (Current == this) Current = null;
            Destroy(this);
        }

        void OnApplicationQuit() => Close();

        // ---------- İletiler ----------

        internal void Send(TownTag tag, object body = null) => Send(TownMsg.Pack(tag, body), false);

        void Send(byte[] bytes, bool quick)
        {
            if (room != null) room.Handle(-1, bytes);
            else wire?.Send(0, bytes, quick);
        }

        void Got(byte[] bytes)
        {
            if (closing || bytes.Length == 0) return;
            switch ((TownTag)bytes[0])
            {
                case TownTag.Welcome: Welcome(TownMsg.Read<TownWelcome>(bytes)); break;
                case TownTag.Refused: Quit(TownMsg.Read<TownText>(bytes).text); break;
                case TownTag.Roster: Roster(TownMsg.Read<TownRoster>(bytes).folk); break;
                case TownTag.Clock: Clock(TownMsg.Read<TownClock>(bytes)); break;
                case TownTag.Morning:
                    var c = TownMsg.Read<TownClock>(bytes);
                    (Day, Minute) = (c.day, c.minute);
                    if (World) FirstLight();
                    break;
                case TownTag.Poses:
                    for (int i = 1; i + TownPose.Size <= bytes.Length; i += TownPose.Size) Saw(TownPose.Read(bytes, i));
                    break;
                case TownTag.Mail: letters.AddRange(TownMsg.Read<TownPost>(bytes).mail); break;
                case TownTag.Bids: BidsChanged(TownMsg.Read<TownBids>(bytes).bids); break;
                case TownTag.BidDone: BidDone(TownMsg.Read<TownBid>(bytes)); break;
                case TownTag.Tables: TablesChanged(TownMsg.Read<TownTables>(bytes).tables); break;
                case TownTag.Shops: ShopsChanged(TownMsg.Read<TownShops>(bytes).shops); break;
                case TownTag.AskHome: HomeAsked(TownMsg.Read<TownHome>(bytes).to); break;
                case TownTag.GiveHome: HomeCame(TownMsg.Read<TownHome>(bytes)); break;
                case TownTag.Say:
                    var say = TownMsg.Read<TownText>(bytes);
                    Ui?.Toast($"{NameOf(say.from)}: {say.text}");
                    break;
                case TownTag.World: WorldCame(TownMsg.Lines(bytes)); break;
                case TownTag.Ops: if (sync != null && !stale) Merge(TownMsg.Lines(bytes)); break;
                case TownTag.Ack: sync?.Acked(); break;
                case TownTag.Check: if (sync != null && bytes.Length == 6) Verify(bytes[1], BitConverter.ToUInt32(bytes, 2)); break;
                case TownTag.Whole: if (sync != null) Mend(bytes[1], TownMsg.Lines(bytes)); break;
                case TownTag.Shout: case TownTag.News: if (S != null && sync != null) Told(bytes); break;
                case TownTag.Cars: case TownTag.Folks: Street(bytes); break;
                case TownTag.Fight: CityFight.Heard(bytes); break;
                case TownTag.Voice: if (bytes.Length > 2) app.Voice.HearTown(bytes[1], bytes[2], bytes.Skip(3).ToArray()); break;
            }
        }

        void Welcome(TownWelcome w)
        {
            bool back = Me >= 0;
            (Me, Id, Day, Minute, World) = (w.me, w.id, w.day, w.minute, w.world);
            stale = back && World;
            if (back)
            {
                lostAt = -1;
                Debug.Log("OKEY mahalle geri dönüldü");
                Ui?.Toast(World ? "Dünyaya geri döndün." : "Mahalleye geri döndün.");
                Send(TownTag.Seat, new TownFlag { on = CareerMode.AtTable });
                if (InBed) Send(TownTag.Sleep, new TownFlag { on = true });
                if (!World) PublishShops(true);
                return;
            }
            Debug.Log($"OKEY mahalle girildi sıra={Me} gün={Day} saat={Minute:F0}");
            if (World)
            {
                // Kurucu zaten oyunda; arkadaş, dünyanın hâli gelince girer.
                if (Founder) Ui?.WorldOpened();
                return;
            }
            Ui?.EnterTown();
            ShopsAgain();
        }

        void Roster(TownFolk[] now)
        {
            var before = Folk;
            Folk = now;
            for (int m = 0; m < now.Length; m++)
            {
                bool was = m < before.Length && before[m].here;
                if (m == Me || was == now[m].here || before.Length == 0) continue;
                Ui?.Toast(World ? now[m].here ? $"{now[m].name} dünyana katıldı." : $"{before[m].name} ayrıldı."
                    : now[m].here ? $"{now[m].name} mahalleye geldi." : $"{before[m].name} mahalleden ayrıldı.");
                if (!now[m].here) { if (people.Remove(m, out var a)) a.Free(); if (Visiting == m) VisitOver(); }
            }
            Ui?.TownChanged();
        }

        void Clock(TownClock c)
        {
            if (c.day == Day && Mathf.Abs(c.minute - Minute) < 2) { Minute = Mathf.Lerp(Minute, c.minute, .3f); return; }
            (Day, Minute) = (c.day, c.minute);
        }

        /// <summary>Yeni görünüş (avatar sayfası, boyanan motor) arkadaşlara da yansır.</summary>
        internal void LookChanged() => Send(TownTag.Look, Card());

        /// <summary>Kariyeri biten arkadaş aynı mahallede baştan başlar; mekânları kapanır.</summary>
        internal void StartOver()
        {
            Send(TownTag.DropShops);
            shopsSent = "";
            InBed = false;
            letters.Clear();
            done.Clear();
        }

        internal void Say(string text) => Send(TownTag.Say, new TownText { text = text });

        // ---------- Her kare ----------

        void Update()
        {
            wire?.Tick();
            if (closing) return;
            room?.Tick();
            if (Lost)
            {
                if (Time.unscaledTime - lostAt > 70) { Quit(World ? "Arkadaşına ulaşılamıyor. Cebin ve kartın duruyor, dünyası yeniden açılınca girersin." : "Mahalle kapandı. Kaydın duruyor, kurucu yeniden açınca kaldığın yerden girersin."); return; }
                if (Time.unscaledTime >= retryAt) Retry();
            }
            else Minute = Mathf.Min(CareerState.DayEnd, Minute + Time.unscaledDeltaTime * Town.MinutesPerSecond);
            if (Me < 0 || !CareerMode.Active || S == null) return;
            if (InBed && HouseInteraction.Instance && !HouseInteraction.Instance.Lying && !S.InCell) Bed(false);
            // Bekleyen sabah işlenene kadar kendi saatimiz eski günün sonunda durur.
            if (S.Data.day == Day) S.SetClock(Minute); else if (S.Data.day < Day) S.SetClock(CareerState.DayEnd);
            Letters();
            Report();
            Walkers();
            if (World) { WorldTick(); HideRidden(); Chase(); }
            else { ShareOut(); WatchShops(); }
            Calls();
        }

        void LateUpdate() { if (On && CareerMode.Active) Ui?.TownTags(this); }

        // ---------- Uyku ----------

        internal bool InBed { get; private set; }

        /// <summary>Yatağa girer ya da kalkar. Son uyanık da yatınca sabah olur.</summary>
        internal void Bed(bool on)
        {
            if (InBed == on) return;
            InBed = on;
            Send(TownTag.Sleep, new TownFlag { on = on });
            Ui?.TownBed(on);
        }

        /// <summary>Kariyer günü döndürmek üzere: gece yatakta mı geçti?</summary>
        internal bool WakeUp()
        {
            bool slept = InBed;
            InBed = false;
            Ui?.TownBed(false);
            return slept;
        }

        internal string BedLine
        {
            get
            {
                var up = Friends.Where(m => !Folk[m].asleep).Select(NameOf).ToArray();
                return up.Length == 0 ? "Sabah oluyor…" : string.Join(", ", up) + (up.Length == 1 ? " hâlâ ayakta." : " hâlâ ayaktalar.") + "\nHerkes yatınca sabah olur.";
            }
        }

        // ---------- Para ----------

        readonly List<TownMail> letters = new();

        void Letters()
        {
            // Masada cüzdan masanındır; para kalkınca yatar.
            if (letters.Count == 0 || CareerMode.AtTable || S.Seated || !Runner || Runner.Busy) return;
            foreach (var m in letters)
            {
                S.Take(m);
                Debug.Log($"OKEY mahalle para {m.from} {m.amount} {(MailKind)m.kind}");
                var kind = (MailKind)m.kind;
                Ui.Toast(kind == MailKind.Share ? $"{m.note}: payına {Interface.Cash(m.amount)} düştü."
                    : kind == MailKind.Refund ? $"{Interface.Cash(m.amount)} hesabına geri yattı ({m.note})." : kind == MailKind.Split ? $"{m.from} kazancını bölüştü: {Interface.Cash(m.amount)}" : $"{m.from} sana {Interface.Cash(m.amount)} gönderdi.");
            }
            letters.Clear();
            ScreenSound.Play("para", .8f);
            Runner.MoneyChanged();
        }

        const float SplitEvery = 150;
        float splitAt;

        /// <summary>El emeği kazancı birkaç dakikada bir, o an mahallede olan arkadaşlara bölüştürülür.</summary>
        internal void ShareOut(bool now = false)
        {
            if (Lost || S == null || !now && Time.unscaledTime < splitAt || S.Seated) return;
            splitAt = Time.unscaledTime + SplitEvery;
            var friends = Friends.ToList();
            long each = S.TakePot(friends.Count);
            if (each <= 0) return;
            foreach (int m in friends) Send(TownTag.Money, new TownPay { to = m, amount = each, kind = (int)MailKind.Split });
            Runner.MoneyChanged();
            Ui.Toast($"Kazancını bölüştün: arkadaş başına {Interface.Cash(each)}");
            Debug.Log($"OKEY mahalle bölüşme {friends.Count} x {each}");
        }

        /// <summary>Bankadan arkadaşa para.</summary>
        internal bool Pay(int to, long amount)
        {
            if (Lost || !Here(to) || !S.Give(amount, NameOf(to))) return false;
            Send(TownTag.Money, new TownPay { to = to, amount = amount, kind = (int)MailKind.Money });
            Runner.MoneyChanged();
            Debug.Log($"OKEY mahalle havale {NameOf(to)} {amount}");
            return true;
        }

        // ---------- Görünmek ve görmek ----------

        readonly Dictionary<int, TownAvatar> people = new();
        Transform crowd;
        float reportAt;
        readonly byte[] mine = new byte[1 + TownPose.Size];
        TownPose self;
        internal TownPose Self => self;

        void Report()
        {
            if (!HouseMode.Active || Time.unscaledTime < reportAt || Lost) return;
            reportAt = Time.unscaledTime + .1f;
            var root = HouseMode.Root;
            var act = HouseInteraction.Instance;
            var eye = HouseMode.Eye.transform;
            bool table = CareerMode.AtTable && !CareerMode.Waiting, rest = !table && act && act.Busy;
            var walker = HouseMode.Walker.transform;
            var at = root.InverseTransformPoint(walker.position);
            var facing = Quaternion.Inverse(root.rotation) * (table ? walker.rotation : eye.rotation);
            byte flags = 0;
            if (rest)
            {
                var seen = root.InverseTransformPoint(eye.position);
                if (act.Lying) { flags |= TownPose.Lying; at = seen; }
                else { flags |= TownPose.Sitting; at = new Vector3(seen.x, root.InverseTransformPoint(act.Floor).y, seen.z) - Quaternion.Euler(0, facing.eulerAngles.y, 0) * Vector3.forward * .1f; }
            }
            if (table)
            {
                // Masadaki arkadaş dışarıdan bakana kendi sandalyesinde oturur görünür.
                var spot = Runner.Tables[Runner.Table];
                int seat = app.View?.me ?? 0, seats = Mathf.Max(2, app.View?.chairs?.Length ?? 4);
                var turn = Quaternion.Euler(0, spot.Yaw - seat * 360f / seats, 0);
                at = spot.At - turn * Vector3.forward * .92f;
                facing = turn;
                flags |= TownPose.Table | TownPose.Sitting;
            }
            byte mount = 0;
            if (CityRides.Riding is { } ride)
            {
                flags |= TownPose.Riding;
                mount = (byte)ride.model;
                facing = Quaternion.Euler(0, CityRides.Current.Heading, 0);
            }
            if (TownLift.On)
            {
                flags |= TownPose.Lift;
                mount = (byte)TownLift.Current.Seat;
            }
            if (app.Voice.Sending) flags |= TownPose.Talking;
            if (Runner && Runner.Phone && Runner.Phone.IsOpen) flags |= TownPose.Phone;
            self = new TownPose
            {
                Member = (byte)Me, Place = (byte)S.Data.place, Flat = (byte)(TownLift.On ? TownLift.Current.Driver + 1 : FlatNow + 1), Flags = flags, Mount = mount, At = at,
                Yaw = facing.eulerAngles.y, Pitch = table ? 0 : Mathf.Clamp(Mathf.DeltaAngle(0, facing.eulerAngles.x), -50, 50)
            };
            mine[0] = (byte)TownTag.Pose;
            self.Write(mine, 1);
            Send(room != null ? mine : (byte[])mine.Clone(), true);
        }

        void Saw(TownPose p)
        {
            if (p.Member == Me || !HouseMode.Active || !Here(p.Member)) return;
            if (!crowd)
            {
                people.Clear();
                crowd = new GameObject("Arkadaşlar").transform;
                crowd.SetParent(HouseMode.Root, false);
            }
            if (!people.TryGetValue(p.Member, out var a)) people[p.Member] = a = new TownAvatar(crowd, p.Member);
            a.Aim(p);
        }

        void Walkers()
        {
            if (!crowd) return;
            if (!crowd.gameObject.activeSelf) crowd.gameObject.SetActive(true); // semt değişince evin parçalarıyla gizlenmiş olabilir
            foreach (var (m, a) in people)
            {
                if (a.Pose.Driver >= 0) continue;
                Walk(m, a);
            }
            // Yolcu, sürenden sonra yerleşir.
            foreach (var (m, a) in people) if (a.Pose.Driver >= 0) Walk(m, a);

            void Walk(int m, TownAvatar a)
            {
                bool seen = Here(m) && a.Pose.With(self) && (!CareerMode.AtTable || CareerMode.Waiting);
                // Aynı yatağa yatan arkadaşın kafası gözümüzün içine girmesin.
                if (seen && self.Has(TownPose.Lying) && a.Pose.Has(TownPose.Lying) && (a.Pose.At - self.At).sqrMagnitude < .6f) seen = false;
                if (seen) a.Dress(Folk[m].avatar, Folk[m].look);
                a.Tick(Time.deltaTime, seen, app.Voice.TownLevel(m));
            }
        }

        // ---------- Ses ----------

        const float Hearing = 22;

        /// <summary>Sesimizi duyacak kadar yakında bir arkadaş var mı?</summary>
        internal bool Near
        {
            get
            {
                if (Lost || !CareerMode.Active) return false;
                foreach (int m in Friends)
                    if (people.TryGetValue(m, out var a) && a.Pose.With(self) && (a.Pose.At - self.At).sqrMagnitude < Hearing * Hearing) return true;
                return false;
            }
        }

        internal void Speak(byte number, byte[] data)
        {
            var bytes = new byte[2 + data.Length];
            (bytes[0], bytes[1]) = ((byte)TownTag.Voice, number);
            Buffer.BlockCopy(data, 0, bytes, 2, data.Length);
            Send(bytes, true);
        }

        /// <summary>Arkadaşın dünya uzayındaki yeri (görünmese de sesi oradan gelir).</summary>
        internal Vector3 Spot(int m) => HouseMode.Root && people.TryGetValue(m, out var a) ? HouseMode.Root.TransformPoint(a.Pose.At + Vector3.up * 1.6f) : Vector3.zero;

        /// <summary>Koltukta başka yolcu var mı? before verilirse yalnız sırası ondan küçük olanlara bakılır.</summary>
        internal bool Taken(int driver, int seat, int before = int.MaxValue)
        {
            foreach (var (m, a) in people) if (m < before && Here(m) && a.Pose.Driver == driver && a.Pose.Mount == seat) return true;
            return false;
        }
        /// <summary>Bizim araçta oturan arkadaşlar.</summary>
        internal int Aboard { get { int n = 0; foreach (var (m, a) in people) if (Here(m) && a.Pose.Driver == Me) n++; return n; } }
        /// <summary>Üyenin sürdüğü araç; kendimiz sürüyorsak bizimki.</summary>
        internal Vehicle Drives(int m) => m == Me ? CityRides.Riding != null ? CityRides.Current.Machine : null : Person(m)?.Machine;

        internal TownAvatar Person(int m) => people.TryGetValue(m, out var a) ? a : null;
        internal IEnumerable<(int member, TownAvatar body)> Seen { get { foreach (var (m, a) in people) if (a.Shown) yield return (m, a); } }

        internal string WhereIs(int m)
        {
            if (Folk[m].asleep) return "Uyuyor";
            if (!people.TryGetValue(m, out var a)) return "Geliyor…";
            var p = a.Pose;
            if (p.Driver >= 0) return p.Driver == Me ? "Aracında" : $"{NameOf(p.Driver)} ile yolda";
            string place = p.Flat > 0 && World ? "Evde" : p.Flat > 0 ? p.Flat - 1 == m ? "Evinde" : p.Flat - 1 == Me ? "Senin evinde" : NameOf(p.Flat - 1) + " kişisinin evinde"
                : p.Place == (int)CareerPlace.Home ? "Sokakta" : CareerState.PlaceNames[Mathf.Clamp(p.Place, 0, CareerState.PlaceNames.Length - 1)];
            return p.Has(TownPose.Table) ? place + ", masada" : place;
        }

        /// <summary>Arkadaşa bakıp E'ye basıldı.</summary>
        internal void Meet(int m)
        {
            if (!Runner || Runner.Busy) return;
            // Araçtaki arkadaşa basınca yanına binilir; olmazsa kartı açılır.
            if (Person(m)?.Machine != null)
            {
                if (TownLift.Can(m, out string why)) { TownLift.Board(m); return; }
                if (why != null && Person(m).Speed > 1.4f) { Ui.Toast(why); return; }
            }
            Ui.TownFriend(m);
        }
    }
}
