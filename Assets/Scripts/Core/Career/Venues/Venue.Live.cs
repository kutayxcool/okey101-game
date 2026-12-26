using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Mekânın içinde o an olup biten: ortak dünyada dükkânı yürütenden ötekilere gider. Kayda yazılmaz.</summary>
    [Serializable]
    public sealed class LiveData
    {
        public int kind, owner;                            // owner: dükkânı yürüten oyuncunun üye sırası
        public int[] ready = new int[VenueMenu.Count];
        public List<LiveTable> tables = new List<LiveTable>();
        public List<LiveParty> parties = new List<LiveParty>();
        public List<LiveWorker> crew = new List<LiveWorker>();
    }

    [Serializable] public sealed class LiveTable { public int spot; public bool dirty; public long cash; }
    [Serializable]
    public sealed class LiveParty
    {
        public int id, spot, star = -1;
        public float arrives, leaves;
        public bool fighting, fought;
        public List<LiveGuest> seats = new List<LiveGuest>();
    }
    [Serializable]
    public sealed class LiveGuest
    {
        public int seat, face, step, item = -1, rounds, bill, missed = -1;
        public float since, until, mood = 84, wait, smiled;
        public bool stale;
    }
    [Serializable] public sealed class LiveWorker { public string name = ""; public int task, spot = -1, item = -1, drop = -1; public float from, until; }

    // Ortak dünyada bir dükkânı aynı anda tek bilgisayar yürütür (içeride olan, kimse yoksa kurucu). Ötekiler aynı hâli görür ve
    // servis, toplama, demleme gibi işleri kendi elleriyle yapar; değişen her şey LiveData üstünden eşitlenir.
    public sealed partial class Venue
    {
        /// <summary>Müşteri akışı bu bilgisayarda yürüyor.</summary>
        public bool Runs = true;
        /// <summary>İçeride bir arkadaş var: işçi olmasa da kapı açık kalır.</summary>
        public bool Company;

        // Masanın her bilgisayarda aynı olan kimliği: yeri.
        static int SpotOf(VenueTable t) => t == null ? -1 : ((int)Math.Round(t.Item.x * 20) + 2000) * 4000 + (int)Math.Round(t.Item.z * 20) + 2000 + t.Item.level * 16000000;
        VenueTable At(int spot) => spot < 0 ? null : tables.Find(t => SpotOf(t) == spot);

        /// <summary>Kadro ve masalar veriyle yeniden eşlenir.</summary>
        public void Recount()
        {
            SyncCrew();
            SyncTables();
        }

        // Yürütmediğimiz dükkânın saati de bizimkiyle gider.
        void Watch(float now) => D.clock = Math.Max(D.clock, now);

        public void Export(LiveData l)
        {
            if (l.ready.Length != Ready.Length) l.ready = new int[Ready.Length];
            Array.Copy(Ready, l.ready, Ready.Length);
            l.tables.Clear();
            foreach (var t in tables) l.tables.Add(new LiveTable { spot = SpotOf(t), dirty = t.Dirty, cash = t.Cash });
            l.parties.Clear();
            foreach (var p in parties)
            {
                var o = new LiveParty { id = p.Id, spot = SpotOf(p.Table), star = p.Star, arrives = p.Arrives, leaves = p.Leaves, fighting = p.Fighting, fought = p.Fought };
                foreach (var g in p.Guests)
                    o.seats.Add(new LiveGuest
                    {
                        seat = g.Seat, face = g.Face, step = (int)g.Step, item = g.Item, rounds = g.Rounds, bill = g.Bill, missed = g.Missed, since = g.Since, until = g.Until,
                        mood = g.Mood, wait = g.Wait, smiled = g.Smiled, stale = g.Stale
                    });
                l.parties.Add(o);
            }
            l.crew.Clear();
            foreach (var w in crew)
                l.crew.Add(new LiveWorker { name = w.Data.name, task = (int)w.Task, spot = SpotOf(w.Table), item = w.Item, drop = w.Drop?.id ?? -1, from = w.From, until = w.Until });
        }

        public void Import(LiveData l)
        {
            Recount();
            Array.Copy(l.ready, Ready, Math.Min(l.ready.Length, Ready.Length));
            foreach (var o in l.tables) if (At(o.spot) is { } t) (t.Dirty, t.Cash) = (o.dirty, o.cash);
            parties.RemoveAll(p => !l.parties.Exists(o => o.id == p.Id));
            foreach (var o in l.parties)
            {
                var table = At(o.spot);
                var p = parties.Find(x => x.Id == o.id);
                if (table == null) { parties.Remove(p); continue; }
                if (p == null) parties.Add(p = new Party { Id = o.id });
                nextParty = Math.Max(nextParty, o.id);
                (p.Table, p.Star, p.Arrives, p.Leaves, p.Fighting, p.Fought) = (table, o.star, o.arrives, o.leaves, o.fighting, o.fought);
                for (int i = 0; i < o.seats.Count; i++)
                {
                    var s = o.seats[i];
                    if (i == p.Guests.Count) p.Guests.Add(new Guest());
                    var g = p.Guests[i];
                    (g.Seat, g.Face, g.Step, g.Item, g.Rounds, g.Bill, g.Missed) = (s.seat, s.face, (GuestStep)s.step, s.item, s.rounds, s.bill, s.missed);
                    (g.Since, g.Until, g.Mood, g.Wait, g.Smiled, g.Stale) = (s.since, s.until, s.mood, s.wait, s.smiled, s.stale);
                }
            }
            foreach (var t in tables) t.Guests = parties.Find(p => p.Table == t);
            foreach (var w in crew)
            {
                var o = l.crew.Find(x => x.name == w.Data.name);
                if (o == null) continue;
                (w.Task, w.Table, w.Item, w.From, w.Until) = ((StaffTask)o.task, At(o.spot), o.item, o.from, o.until);
                w.Drop = o.drop < 0 ? null : D.post.drops.Find(d => d.id == o.drop);
                if (w.Table == null && w.Task is StaffTask.Carry or StaffTask.Clear) w.Task = StaffTask.Idle;
                // Dükkânı devralırsak taşınan siparişler ortada kalmasın.
                w.For.Clear();
                if (w.Task == StaffTask.Carry && w.Table?.Guests != null) foreach (var g in w.Table.Guests.Guests) if (g.Step == GuestStep.Carried) w.For.Add(g);
            }
        }

        /// <summary>Yürütenden gelen haber: aynı bildirimi biz de görürüz.</summary>
        public void Hear(int what, int amount, string text) => Tell((VenueNews)what, null, amount, text);
    }

    public sealed partial class CareerState
    {
        /// <summary>Dükkânın canlı hâlinin kaydı; yoksa açılır.</summary>
        public LiveData LiveOf(Venue v)
        {
            Data.live ??= new List<LiveData>();
            var l = Data.live.Find(x => x.kind == v.D.kind);
            if (l == null) Data.live.Add(l = new LiveData { kind = v.D.kind });
            return l;
        }

        /// <summary>Göndermeden ve gelenleri işlemeden önce: dükkânların içi kayda yazılır.</summary>
        public void ExportLive()
        {
            Data.live ??= new List<LiveData>();
            foreach (var v in Venues) if (v.Runs || !Follows || Data.live.Exists(l => l.kind == v.D.kind)) v.Export(LiveOf(v));
            Data.live.RemoveAll(l => VenueOf((VenueKind)l.kind) == null);
        }

        public void ImportLive() { foreach (var v in Venues) if (Data.live?.Find(l => l.kind == v.D.kind) is { } l) v.Import(l); }
    }
}
