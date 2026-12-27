using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Ortak dünya: kurucu kendi kariyerini arkadaşlarına açar. Ev, dükkânlar, araçlar, borç ve ortak hesap herkeste aynıdır,
    // değişen her şey TreeSync'in kısa satırlarıyla kurucu üzerinden dağılır. Cep parası ve kişisel kart herkesin bilgisayarındadır.
    internal sealed partial class TownLife
    {
        internal const string WorldKey = "okey_dunya_v1";
        const float LiveEvery = .15f, CheckEvery = .4f;
        static readonly int live = Array.IndexOf(CareerState.WorldFields, "live"), shops = Array.IndexOf(CareerState.WorldFields, "venues");

        /// <summary>Aynı dünyada oynanıyor; eski ayrı kariyerli mahalle değil.</summary>
        internal bool World { get; private set; }
        internal static bool Shared => On && Current.World;

        TreeSync sync;
        bool stale;                        // hat yeniden kuruldu, dünyanın son hâli bekleniyor
        int part, checkPart;
        float liveAt, checkAt, paintAt, ownAt;
        readonly HashSet<string> changed = new();

        // ---------- Açma ----------

        /// <summary>Oynanan kariyeri arkadaşlara açar; oyun durmaz.</summary>
        internal static async void Share(Bootstrap app, bool online, ushort port = TownWire.DefaultPort)
        {
            if (Current || !CareerMode.Active) return;
            var t = Make(app);
            t.World = true;
            app.Toast(online ? "Dünyan internete açılıyor…" : "Dünyan aynı ağa açılıyor…");
            try
            {
                var line = await TownWire.HostAsync(online, port);
                // Sabah dönerken ya da masadayken açılmaz: saat yarım kalmasın.
                while (t && !t.closing && CareerMode.Active && (!t.Runner || t.Runner.Busy || CareerMode.AtTable)) await Task.Yield();
                if (!t || t.closing) { line.Dispose(); return; }
                if (!CareerMode.Active) { line.Dispose(); t.Close(); return; }
                t.wire = line;
                var s = t.S;
                string id = s.OpenWorld();
                s.Split = 0;
                var data = Volatile ? null : TownRoom.Saved(WorldKey);
                if (data == null || data.id != id) data = new TownData { id = id };
                (data.day, data.minute) = (s.Data.day, s.Data.minute);
                t.sync = new TreeSync(s.Data, CareerState.WorldFields, false);
                t.room = new TownRoom(line, data, t.Got, !Volatile, WorldKey) { World = true, Newcomer = t.Newcomer, FromFriend = t.FromFriend };
                Debug.Log($"OKEY dünya açıldı {(online ? "kod=" + line.Code : "port=" + line.Port)} gün={data.day}");
                t.Send(TownTag.Hello, t.Card());
                CareerMode.Save();
                app.Toast(online ? $"Dünyan açık. Kodun {line.Code}, arkadaşın bununla girer." : "Dünyan açık. Aynı ağdaki arkadaşın girebilir.");
            }
            catch (Exception e)
            {
                if (!t || t.closing) return;
                Debug.LogWarning("OKEY dünya " + e);
                t.Close();
                app.Toast("Dünya açılamadı: " + (e is InvalidOperationException ? e.Message : RelayConnector.Describe(e)));
            }
        }

        // ---------- Gönderme ----------

        static int PartOf(string line)
        {
            int end = line.IndexOfAny(cuts, 1);
            return Array.IndexOf(CareerState.WorldFields, end < 0 ? line.Substring(1) : line.Substring(1, end - 1));
        }
        static readonly char[] cuts = { '/', '\t' };

        // Bir alanda bizde değişenler yola çıkar.
        void Push(int p)
        {
            if (p == live) S.ExportLive();
            var ops = sync.Take(p);
            if (ops.Count == 0) return;
            var bytes = TownMsg.Lines(TownTag.Ops, p, ops);
            if (room != null) room.Guests(bytes); else wire.Send(0, bytes);
        }
        void PushAll() { for (int p = 0; p < sync.Count; p++) Push(p); }

        // ---------- Kurucuda ----------

        void Newcomer(int m)
        {
            PushAll();
            room.To(m, TownMsg.Lines(TownTag.World, 0, Enumerable.Range(0, sync.Count).SelectMany(sync.Whole)));
        }

        void FromFriend(int m, byte[] bytes)
        {
            if (sync == null || S == null) return;
            switch ((TownTag)bytes[0])
            {
                case TownTag.Ops:
                    Merge(TownMsg.Lines(bytes));
                    room.Guests(bytes, m);
                    room.To(m, new[] { (byte)TownTag.Ack });
                    break;
                case TownTag.AskWhole:
                    if (bytes.Length < 2 || bytes[1] >= sync.Count) return;
                    Push(bytes[1]);
                    room.To(m, TownMsg.Lines(TownTag.Whole, bytes[1], sync.Whole(bytes[1])));
                    Debug.Log($"OKEY dünya onarım {CareerState.WorldFields[bytes[1]]} {NameOf(m)}");
                    break;
                case TownTag.Shout: case TownTag.News: Told(bytes); room.Guests(bytes, m); break;
                case TownTag.Folks: Street(bytes); room.Guests(bytes, m, true); break;
                case TownTag.Fight:
                    if (bytes.Length < 4) return;
                    bytes[2] = (byte)m; // gönderen kendini başkası gibi gösteremez
                    CityFight.Heard(bytes);
                    room.Guests(bytes, m, bytes.Length == 24);
                    break;
            }
        }

        // ---------- Arkadaşta ----------

        // Dünya geldi: ilk girişte oyun kurulur, hat yeniden kurulduysa kopukken yaptıklarımız üstüne eklenir.
        void WorldCame(string[] all)
        {
            if (S != null && sync != null)
            {
                S.ExportLive();
                var ours = sync.Take();
                var looks = Looks(true);
                sync = new TreeSync(S.Data, CareerState.WorldFields, true);
                for (int p = 0; p < sync.Count; p++) sync.Repair(p, all.Where(l => PartOf(l) == p));
                new TreeSync(S.Data, CareerState.WorldFields, false).Apply(ours);
                Settle(true);
                Compare(looks);
                stale = false;
                return;
            }
            Ui?.EnterWorld(all);
        }

        /// <summary>Arkadaşın dünyasındaki kaydımız ya da yenisi; kendi kariyerimizden ayrı durur.</summary>
        internal CareerState Seat(CareerData card, string[] all, out int missed)
        {
            var s = CareerState.Enter(card, Id, all, Day, Minute, out sync, out missed);
            s.Split = 0;
            foreach (var v in s.Venues) v.Runs = false;
            return s;
        }

        void Verify(int p, uint right)
        {
            if (stale || p >= sync.Count) return;
            Push(p);
            if (!sync.Quiet || sync.Hash(p) == right) return;
            Debug.LogWarning($"OKEY dünya ayrıldı {CareerState.WorldFields[p]}");
            wire.Send(0, new[] { (byte)TownTag.AskWhole, (byte)p });
        }

        void Mend(int p, string[] whole)
        {
            if (stale || p >= sync.Count) return;
            Push(p);
            if (!sync.Quiet) return; // sıradaki karşılaştırma yeniden sorar
            var looks = Looks(p == shops);
            sync.Repair(p, whole);
            Settle(p == live);
            Compare(looks);
        }

        // ---------- Geleni işleme ----------

        void Merge(string[] ops)
        {
            var parts = ops.Select(PartOf).Where(p => p >= 0).Distinct().ToList();
            bool inside = parts.Contains(live);
            // Kurucunun kendi değişikliği önce sıraya girer.
            if (room != null) foreach (int p in parts) Push(p); else if (inside) S.ExportLive();
            var looks = Looks(parts.Contains(shops));
            sync.Apply(ops);
            Settle(inside);
            Compare(looks);
        }

        void Settle(bool inside)
        {
            if (sync.Touched.Any(t => t != "live")) S.Synced();
            if (inside) S.ImportLive();
            foreach (string t in sync.Touched) if (t != "live") changed.Add(t);
            sync.Touched.Clear();
            sync.Rebuilt.Clear();
        }

        // Dükkânın dışarıdan görünen hâli: değiştiyse yalnız o dükkân yenilenir.
        Dictionary<int, (string frame, string goods)> Looks(bool on) => !on ? null : S.Venues.ToDictionary(v => v.D.kind, Look);
        internal static (string frame, string goods) Look(Venue v)
        {
            var d = v.D.decor;
            string goods = string.Join(";", d.items.Select(i => JsonUtility.ToJson(i)));
            return ($"{v.D.gear}.{v.D.grown}.{v.D.title}.{string.Join(",", d.style)}.{string.Join(",", d.hue)}.{string.Join(",", d.hue2)}", goods);
        }
        readonly Dictionary<int, bool> redo = new();   // dükkân → baştan mı kurulacak

        void Compare(Dictionary<int, (string frame, string goods)> was)
        {
            if (was == null) return;
            foreach (var v in S.Venues)
            {
                var now = Look(v);
                bool known = was.TryGetValue(v.D.kind, out var old);
                if (known && old == now) continue;
                redo[v.D.kind] = !known || old.frame != now.frame || redo.TryGetValue(v.D.kind, out bool all) && all;
            }
        }

        // Başkasının değiştirdiği şeylerin görüntüsü, elimiz boşken yenilenir.
        void Repaint()
        {
            if (changed.Count == 0 && redo.Count == 0 || Time.unscaledTime < paintAt || !Runner || Runner.Busy || CareerMode.AtTable) return;
            paintAt = Time.unscaledTime + .25f;
            bool decorating = DecorEditor.Current;
            if (!decorating && (changed.Remove("goods") | changed.Remove("home") | changed.Remove("estate"))) Runner.Home.Refresh();
            if (!decorating && (redo.Count > 0 | changed.Remove("venues")))
            {
                Runner.Venues.Reshaped(redo);
                redo.Clear();
            }
            if (changed.Remove("rides") && CityRides.Current) CityRides.Current.Refresh();
            if (changed.Remove("story") && Runner.Story) Runner.Story.Refresh();
            // Düzenleme ekranı açıkken eşyaya dokunulmaz, o iş kapanınca görünür.
            if (decorating) changed.RemoveWhere(x => x is not ("goods" or "home" or "estate" or "venues")); else changed.Clear();
            Ui.CareerHud();
        }

        // ---------- Her kare ----------

        void WorldTick()
        {
            if (sync == null || S == null) return;
            Runs();
            if (Lost || stale || room != null && !Friends.Any()) { Repaint(); return; }
            float now = Time.unscaledTime;
            Push(part = (part + 1) % sync.Count);
            if (now >= liveAt) { liveAt = now + LiveEvery; Push(live); }
            if (room != null && now >= checkAt)
            {
                checkAt = now + CheckEvery;
                checkPart = (checkPart + 1) % sync.Count;
                Push(checkPart);
                var bytes = new byte[6];
                (bytes[0], bytes[1]) = ((byte)TownTag.Check, (byte)checkPart);
                BitConverter.GetBytes(sync.Hash(checkPart)).CopyTo(bytes, 2);
                room.Guests(bytes);
            }
            foreach (var (from, text) in S.Shouts) Tell(TownTag.Shout, new TownShout { from = from, text = text });
            S.Shouts.Clear();
            Repaint();
            StreetTick(now);
        }

        void Tell(TownTag tag, object body)
        {
            var bytes = TownMsg.Pack(tag, body);
            if (room != null) room.Guests(bytes); else wire.Send(0, bytes);
        }

        /// <summary>Yürüttüğümüz dükkândaki olay ötekilerde de duyulur.</summary>
        internal void Report(Venue v, VenueNews what, int amount, string text) =>
            Tell(TownTag.News, new TownNews { kind = v.D.kind, what = (int)what, amount = amount, text = text });

        void Told(byte[] bytes)
        {
            if ((TownTag)bytes[0] == TownTag.News)
            {
                var n = TownMsg.Read<TownNews>(bytes);
                if (S.VenueOf((VenueKind)n.kind) is { Runs: false } v) v.Hear(n.what, n.amount, string.IsNullOrEmpty(n.text) ? null : n.text);
                return;
            }
            var s = TownMsg.Read<TownShout>(bytes);
            S.Receive(s.from, s.text);
        }

        // ---------- Dükkânı kim yürütüyor ----------

        bool Within(Venue v, int m)
        {
            if (m == Me) return v.Present;
            if (!Here(m) || Person(m) is not { } a || CareerVenues.KindAt((CareerPlace)a.Pose.Place) != (VenueKind)v.D.kind || a.Pose.Has(TownPose.Riding)) return false;
            return Runner.Venues.Around(v, a.Pose.At + Vector3.up * 1.6f);
        }

        // İçeride duran yürütür; kimse yoksa ya da içerdekiler masadaysa iş kurucunundur.
        void Runs()
        {
            if (Time.unscaledTime < ownAt || !Runner || !Runner.Venues) return;
            ownAt = Time.unscaledTime + .2f;
            foreach (var v in S.Venues)
            {
                var l = S.LiveOf(v);
                if (room != null)
                {
                    bool Fit(int m) => (uint)m < (uint)Folk.Length && Folk[m].here && !Folk[m].seated && Within(v, m);
                    if (!Fit(l.owner)) l.owner = Enumerable.Range(0, Folk.Length).Where(Fit).DefaultIfEmpty(Me).First();
                }
                v.Runs = Lost ? room != null : l.owner == Me;
                v.Company = Friends.Any(m => Within(v, m));
            }
        }

        // ---------- Sabah ----------

        // Dünyanın sabahını kurucu hesaplar; sonuç, sabah haberinden önce herkese gider.
        void FirstLight()
        {
            if (room == null || sync == null || S == null) return;
            S.WorldMorning(Day);
            PushAll();
        }

        // ---------- Deneme ----------

        internal uint[] Marks()
        {
            PushAll();
            return Enumerable.Range(0, sync.Count).Select(sync.Hash).ToArray();
        }
        /// <summary>Hattı keser, kopma gibi yaşanır.</summary>
        internal void Cut() { wire.Dispose(); Dropped(); }

        // ---------- Yanına gitmek ----------

        /// <summary>Arkadaş evdeyse eve, başka semtteyse oraya gidilir; şehirdeyse yolu haritada çizilir.</summary>
        internal void GoNear(int m)
        {
            if (!Runner || Runner.Busy || Person(m) is not { } a) { Ui.Toast("Henüz yeri belli değil."); return; }
            var p = a.Pose;
            if (p.Flat > 0 && p.Driver < 0) { Runner.GoHome(); return; }
            if (p.Place != S.Data.place && !(RichCity.Joined((CareerPlace)p.Place) && RichCity.Joined(S.Place))) { Runner.Travel((CareerPlace)p.Place); return; }
            CityMap.Aim(NameOf(m), p.At.x, p.At.z);
            Ui.Toast($"{NameOf(m)} için yol haritada.");
        }

        // Hedef arkadaşsa yol onunla birlikte kayar.
        void Chase()
        {
            if (CityMap.GoalName == null) return;
            foreach (int m in Friends)
                if (CityMap.GoalName == NameOf(m) && Person(m) is { } a && (new Vector2(a.Pose.At.x, a.Pose.At.z) - CityMap.Goal).sqrMagnitude > 9) CityMap.Aim(NameOf(m), a.Pose.At.x, a.Pose.At.z);
        }

        // ---------- Araçlar ----------

        /// <summary>Bu aracı o an süren arkadaş; yoksa −1.</summary>
        internal int Rider(int model)
        {
            foreach (var (m, a) in people) if (Here(m) && a.Pose.Ride == model) return m;
            return -1;
        }

        readonly HashSet<int> away = new();
        // Arkadaşın sürdüğü araç park yerinde de görünmesin.
        void HideRidden()
        {
            if (!CityRides.Current) return;
            foreach (var d in S.Rides)
            {
                bool gone = Rider(d.model) >= 0 && d != CityRides.Riding;
                if (gone == away.Contains(d.model)) continue;
                CityRides.Current.Show(d, !gone);
                if (gone) away.Add(d.model); else away.Remove(d.model);
            }
        }
    }
}
