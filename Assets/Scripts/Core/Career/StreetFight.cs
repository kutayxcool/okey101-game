using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    // Sokak kavgasının kuralları: yumruk, basılı tutunca güçlenen yumruk, tekme, gard, sopa ve atılan şeyler. Kan yok, bayılan yıldız
    // görür. Kural yalnız yere ve yöne bakar; yürütmek ve göstermek sahnenin işidir. Süreler saniyenin yüzde biriyle işler.

    /// <summary>Sıraları iletiye girer, değişmez.</summary>
    public enum FightMove { Jab, Heavy, Kick, Swing, Throw }
    /// <summary>Sıraları kayda girer, yalnız sona eklenir.</summary>
    public enum FightGear { Fists, Bat, Slingshot, Tomato, Egg, Slipper }

    public readonly struct MoveInfo
    {
        public readonly float Prep, Active, Recovery, Range, Angle, Push;
        public readonly int Power, Breath;
        public MoveInfo(float prep, float active, float recovery, float range, float angle, int power, int breath, float push) => (Prep, Active, Recovery, Range, Angle, Power, Breath, Push) = (prep, active, recovery, range, angle, power, breath, push);
        public float Whole => Prep + Active + Recovery;
    }

    public readonly struct GearInfo
    {
        public readonly string Name, Info;
        public readonly int Price, Shots, Power;    // Shots 0: bitmez
        public readonly float Range, Blind, Stun;
        public GearInfo(string name, int price, string info, int shots, int power, float range, float blind = 0, float stun = 0) => (Name, Price, Info, Shots, Power, Range, Blind, Stun) = (name, price, info, shots, power, range, blind, stun);
    }

    /// <summary>Yerini bulan bir vuruş.</summary>
    public readonly struct FightHit
    {
        public readonly int From, To, Power;
        public readonly FightMove Move;
        public readonly FightGear Gear;
        public readonly bool Blocked, Parry, Out;   // Parry: tam vaktinde kalkan gard; Out: bayıldı
        public readonly bool Aid;                   // yardıma gelen arkadaş vurdu
        public FightHit(int from, int to, FightMove move, FightGear gear, int power, bool blocked, bool parry = false, bool down = false, bool aid = false) => (From, To, Move, Gear, Power, Blocked, Parry, Out, Aid) = (from, to, move, gear, power, blocked, parry, down, aid);
    }

    public sealed class Fighter
    {
        public float X, Z, Yaw;
        public readonly int Team;
        public FightBrain Brain;                    // null: dışarıdan yönetilir
        /// <summary>Ağın öbür ucunda: vuruşunu ve canını kendi oyunu bildirir, burada yalnız gösterilir.</summary>
        public bool Away;
        public Fighter(int team, float x = 0, float z = 0, float yaw = 0, int health = StreetFight.Full) => (Team, X, Z, Yaw, Health) = (team, x, z, yaw, Math.Max(1, Math.Min(StreetFight.Full, health)));

        public int Health { get; internal set; }
        public float Breath { get; internal set; } = StreetFight.Full;
        public bool Guarding { get; internal set; }
        public float Stun { get; internal set; }
        public float Blind { get; internal set; }
        public FightGear Gear { get; internal set; }
        public int Shots { get; internal set; }
        /// <summary>Süren hamle; Elapsed başından beri geçen süre.</summary>
        public FightMove? Now { get; internal set; }
        public float Elapsed { get; internal set; }
        /// <summary>Basılı tutulan yumruğun dolması, 0–1.</summary>
        public float Charge { get; internal set; }
        public bool Holding { get; internal set; }
        internal float GuardFor;
        internal int Power;
        internal bool Spent;

        public bool Out => Health <= 0;
        public bool Ready => !Out && Stun <= 0 && Now == null && !Holding;
        /// <summary>Nefesi tükenen ağırlaşır.</summary>
        public float Pace => Breath < 15 ? .6f : 1;

        internal void Stop(float time)
        {
            Stun = Math.Max(Stun, time);
            Now = null;
            Holding = Guarding = false;
            Charge = Elapsed = 0;
        }
    }

    public sealed class StreetFight
    {
        public const int Full = 100;
        const float Step = .01f, Heavy = .35f, ParryIn = .16f, Refill = 24;

        /// <summary>FightMove sırasıyla.</summary>
        public static readonly MoveInfo[] Moves =
        {
            new(.14f, .08f, .26f, 1.6f, 70, 10, 10, .25f),
            new(.32f, .10f, .46f, 1.7f, 65, 18, 22, .8f),
            new(.25f, .10f, .40f, 2.0f, 60, 15, 17, 1.0f),
            new(.34f, .14f, .50f, 2.4f, 110, 24, 24, 1.1f),
            new(.22f, .06f, .38f, 0, 24, 0, 12, .2f)
        };
        /// <summary>FightGear sırasıyla.</summary>
        public static readonly GearInfo[] Gears =
        {
            new("Çıplak el", 0, "Çabuk vurur, basılı tutunca sertleşir.", 0, 0, 0),
            new("Beyzbol sopası", 80, "Geniş savurur, geri iter. Kırılmaz.", 0, 24, 2.4f),
            new("Sapan", 50, "Uzaktakine bilye atar.", 8, 9, 16),
            new("Domates", 5, "Az acıtır ama gözünü kapatır.", 3, 3, 7, 3),
            new("Yumurta", 6, "Yüzünde kırılır, bir süre göremez.", 3, 4, 6, 2.5f),
            new("Terlik", 12, "Anne isabeti: sersemletir.", 2, 8, 8, 0, .8f)
        };

        public readonly Fighter[] All;
        public readonly Queue<FightHit> Hits = new();
        /// <summary>Aralarında duvar var mı? Sahne verir; verilmezse yoktur.</summary>
        public Func<Fighter, Fighter, bool> Clear;
        public bool Over { get; private set; }
        /// <summary>Ayakta kalan takım; kimse kalmadıysa −1.</summary>
        public int Winner { get; private set; } = -1;
        double owed;

        public StreetFight(params Fighter[] all) => All = all;

        // ---------- Hamleler ----------

        /// <summary>Eline alır. shots: cebindeki atım; verilmezse aletin kendisininki.</summary>
        public bool Pick(int who, FightGear gear, int shots = 0)
        {
            var f = All[who];
            if (Over || !f.Ready) return false;
            f.Gear = gear;
            f.Shots = shots > 0 ? shots : Gears[(int)gear].Shots;
            return true;
        }

        public void Guard(int who, bool on)
        {
            var f = All[who];
            if (Over || !f.Ready || f.Guarding == on || on && f.Breath < 10) return;
            (f.Guarding, f.GuardFor) = (on, 0);
        }

        /// <summary>Vuruş tuşuna basar: çıplak el bırakılınca vurur, alet hemen savrulur ya da atılır.</summary>
        public void Press(int who)
        {
            var f = All[who];
            if (Over || !f.Ready || f.Guarding) return;
            if (f.Gear == FightGear.Fists) f.Holding = true;
            else Start(f, f.Gear == FightGear.Bat ? FightMove.Swing : FightMove.Throw);
        }

        public void Release(int who)
        {
            var f = All[who];
            if (Over || !f.Holding) return;
            f.Holding = false;
            Start(f, f.Charge >= Heavy - .0001f ? FightMove.Heavy : FightMove.Jab);
            f.Charge = 0;
        }

        public void Kick(int who)
        {
            var f = All[who];
            if (!Over && f.Ready && !f.Guarding) Start(f, FightMove.Kick);
        }

        void Start(Fighter f, FightMove move)
        {
            var m = Moves[(int)move];
            f.Power = move == FightMove.Throw ? Gears[(int)f.Gear].Power : m.Power;
            if (move == FightMove.Heavy) f.Power += (int)Math.Round(12 * f.Charge);
            (f.Now, f.Elapsed, f.Spent) = (move, 0, false);
            f.Breath = Math.Max(0, f.Breath - m.Breath);
        }

        // ---------- Akış ----------

        public void Tick(float seconds)
        {
            // Küçük ve büyük adımlar aynı sonucu verir.
            owed += Math.Round(Math.Max(0, seconds) / (double)Step, 5);
            for (; !Over && owed >= .99999; owed--)
            {
                for (int i = 0; i < All.Length; i++)
                {
                    var f = All[i];
                    f.Stun = Math.Max(0, f.Stun - Step);
                    f.Blind = Math.Max(0, f.Blind - Step);
                    if (f.Guarding) f.GuardFor += Step;
                    if (f.Holding) f.Charge = Math.Min(1, f.Charge + Step);
                    if (f.Ready && !f.Guarding) f.Breath = Math.Min(Full, f.Breath + Refill * Step);
                    if (!f.Out) f.Brain?.Think(this, i);
                }
                for (int i = 0; i < All.Length && !Over; i++) Advance(i);
            }
        }

        internal static float Far(float x, float z) => (float)Math.Sqrt(x * x + z * z);

        static bool Faces(Fighter f, float x, float z, float angle)
        {
            double r = f.Yaw * Math.PI / 180;
            return x * Math.Sin(r) + z * Math.Cos(r) >= Far(x, z) * Math.Cos(angle * Math.PI / 360);
        }

        void Advance(int i)
        {
            var f = All[i];
            if (f.Now is not { } move) return;
            var m = Moves[(int)move];
            f.Elapsed += Step * f.Pace;
            float t = f.Elapsed + .00001f - m.Prep;
            if (t < 0) return;
            bool thrown = move == FightMove.Throw;
            if (t < m.Active && !f.Spent && !f.Away)
            {
                float best = thrown ? Gears[(int)f.Gear].Range : m.Range;
                int target = -1;
                for (int j = 0; j < All.Length; j++)
                {
                    var v = All[j];
                    if (v.Out || v.Team == f.Team) continue;
                    float d = Far(v.X - f.X, v.Z - f.Z);
                    if (d <= best && Faces(f, v.X - f.X, v.Z - f.Z, m.Angle) && Clear?.Invoke(f, v) != false) (best, target) = (d, j);
                }
                if (target >= 0)
                {
                    var v = All[target];
                    f.Spent = true;
                    bool block = v.Guarding && Faces(v, f.X - v.X, f.Z - v.Z, 140);
                    var hit = new FightHit(i, target, move, f.Gear, f.Power, block, block && !thrown && v.GuardFor <= ParryIn + .0001f, !block && v.Health <= f.Power);
                    if (thrown) Use(f);
                    Take(hit);
                }
            }
            if (t >= m.Active && thrown && !f.Spent && !f.Away) { f.Spent = true; Use(f); }
            if (t >= m.Active + m.Recovery) (f.Now, f.Elapsed) = (null, 0);
        }

        static void Use(Fighter f) { if (--f.Shots <= 0) (f.Gear, f.Shots) = (FightGear.Fists, 0); }

        /// <summary>Vuruşun hedefteki sonucu. Ağdan gelen vuruş da buradan işlenir ve aynı sonucu verir.</summary>
        public void Take(FightHit hit)
        {
            if (Over || hit.From == hit.To || hit.From < 0 || hit.To < 0 || hit.From >= All.Length || hit.To >= All.Length) return;
            var v = All[hit.To];
            if (v.Out) return;
            int power = Math.Max(0, Math.Min(Full, hit.Power));
            if (v.Away)
            {
                if (hit.Parry) All[hit.From].Stop(.65f);
                Hits.Enqueue(hit);
                return;
            }
            if (hit.Blocked)
            {
                v.Breath = Math.Max(0, v.Breath - power);
                if (v.Breath < 10) v.Guarding = false;
                if (hit.Parry) All[hit.From].Stop(.65f);
            }
            else
            {
                var g = Gears[(int)hit.Gear];
                v.Health = Math.Max(0, v.Health - power);
                if (hit.Move == FightMove.Throw) v.Blind = Math.Max(v.Blind, g.Blind);
                float stun = hit.Move == FightMove.Throw ? g.Stun : hit.Move == FightMove.Heavy ? .35f : hit.Move == FightMove.Swing ? .3f : 0;
                if (stun > 0 || v.Out) v.Stop(stun);
            }
            Hits.Enqueue(new FightHit(hit.From, hit.To, hit.Move, hit.Gear, power, hit.Blocked, hit.Parry, v.Out, hit.Aid));
            if (v.Out) Finish();
        }

        /// <summary>Ağdan gelen vuruş: gard yalnız vurana dönükken tutar, sertlik hamlenin sınırını aşamaz. Tam vaktinde kalkan gardı vuranın oyunu söyler.</summary>
        public FightHit Incoming(int from, int to, FightMove move, FightGear gear, int power, bool aid = false, bool parry = false)
        {
            Fighter a = All[from], v = All[to];
            int most = move == FightMove.Throw ? Gears[(int)gear].Power : Moves[(int)move].Power + (move == FightMove.Heavy ? 12 : 0);
            bool block = v.Guarding && (aid || Faces(v, a.X - v.X, a.Z - v.Z, 140));
            return new FightHit(from, to, move, gear, Math.Max(0, Math.Min(power, most)), block, block && parry, false, aid);
        }

        /// <summary>Uzaktaki dövüşçünün bildirdiği hâli.</summary>
        public void Report(int who, int health, bool guard)
        {
            var f = All[who];
            if (Over || !f.Away) return;
            if (guard && !f.Guarding) f.GuardFor = 0;
            (f.Health, f.Guarding) = (Math.Max(0, Math.Min(Full, health)), guard);
            if (f.Out) Finish();
        }

        /// <summary>Uzaktaki dövüşçünün başladığı hamle; yalnız gösterilir.</summary>
        public void Show(int who, FightMove move, FightGear gear)
        {
            var f = All[who];
            if (Over || !f.Away || f.Out) return;
            (f.Gear, f.Now, f.Elapsed, f.Guarding) = (gear, move, 0, false);
        }

        /// <summary>Uzaktaki dövüşçünün eline aldığı.</summary>
        public void Wield(int who, FightGear gear) { if (All[who].Away) All[who].Gear = gear; }

        /// <summary>Kavgadan kaçan ya da ayrılan.</summary>
        public void Leave(int who)
        {
            All[who].Health = 0;
            All[who].Stop(0);
            Finish();
        }

        void Finish()
        {
            int team = -1;
            foreach (var f in All)
            {
                if (f.Out) continue;
                if (team >= 0 && team != f.Team) return;
                team = f.Team;
            }
            (Over, Winner) = (true, team);
        }
    }

    /// <summary>Beş seviyeli rakip: yaklaşır, vurur, gard alır, geri çekilir. Her vuruşundan önce görünür bir hazırlık vardır.</summary>
    public sealed class FightBrain
    {
        readonly Random dice;
        readonly int level;
        int wait = 30, hold, back;      // back: geri çekilmenin kalan adımı; arkası duvarsa orada takılıp kalmaz

        public FightBrain(int level, Random dice) => (this.level, this.dice) = (Math.Max(1, Math.Min(5, level)), dice);
        public int Level => level;

        internal void Think(StreetFight fight, int i)
        {
            var f = fight.All[i];
            // Güçlü yumruk: elini görünür biçimde geriye çekip bekler.
            if (f.Holding) { if (--hold <= 0) fight.Release(i); return; }
            if (--wait > 0 || !f.Ready) return;
            Fighter foe = null;
            float d = float.MaxValue;
            foreach (var v in fight.All)
            {
                if (v.Out || v.Team == f.Team) continue;
                float n = StreetFight.Far(v.X - f.X, v.Z - f.Z);
                if (n < d) (foe, d) = (v, n);
            }
            if (foe == null) return;
            float x = foe.X - f.X, z = foe.Z - f.Z;
            f.Yaw = (float)(Math.Atan2(x, z) * 180 / Math.PI);
            fight.Guard(i, false);
            float range = f.Gear == FightGear.Fists ? 1.5f : StreetFight.Gears[(int)f.Gear].Range - .15f;
            if (d > range || back > 0)
            {
                float step = (back > 0 ? -.7f : 1) * (.015f + .005f * level) * f.Pace / Math.Max(.001f, d);
                f.X += step * x;
                f.Z += step * z;
                back = d < 2.6f ? Math.Max(0, back - 1) : 0;
                return;
            }
            if (foe.Now != null && f.Breath >= 10 && dice.Next(100) < level * 13)
            {
                fight.Guard(i, true);
                wait = 40;
                return;
            }
            wait = dice.Next(15, 65) + (7 - level) * 20;
            // Gözü kapalı olan ve acemi boşa bakar.
            if (f.Blind > 0 || dice.Next(100) < (7 - level) * 6) return;
            if (dice.Next(10) == 0 || f.Breath < 15) back = 90;
            if (f.Gear == FightGear.Fists && dice.Next(3) == 0) { fight.Kick(i); return; }
            fight.Press(i);
            if (f.Holding && level > 2 && dice.Next(4) == 0) hold = 45; else fight.Release(i);
        }
    }
}
