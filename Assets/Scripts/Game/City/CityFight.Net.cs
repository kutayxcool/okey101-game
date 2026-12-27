using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Ortak dünyada kavga: herkes kendi canını kendi oyununda tutar, vuran yalnızca "vurdum" der. Yayanın, müşterinin ya da memurun
    // kavgasını sataşan yürütür; arkadaşları aynı kişiyi onun gönderdiği yerde görür ve yardıma vurabilir.
    internal sealed partial class CityFight
    {
        enum Word : byte { Dare, End, Move, State, Hit, Foe, Help }
        const byte All = 255, Guarding = 1, Stunned = 2, Blinded = 4, Fallen = 8, Last = 16;

        /// <summary>Uzaktaki bir dövüşçünün buradaki görüntüsü: arkadaşın kendisi ya da onun kavga ettiği kişi.</summary>
        sealed class Mirror
        {
            public Side S;
            public StreetFight Rules;
            public float Heard, Down, Yaw, Speed, Struck = -1;
            public int Owner;
            public Vector3 At;
            public byte Flags;
        }
        readonly Dictionary<int, Mirror> friends = new();
        readonly List<Mirror> shadows = new();
        float told, toldFoe;
        (int health, byte flags, FightGear gear) said;
        FightMove? foeMove;

        static bool Linked => TownLife.Shared;
        static byte Mine => (byte)TownLife.Current.Me;
        Mirror ShadowOf(FightMark m) { foreach (var s in shadows) if (s.S.Mark == m) return s; return null; }

        // ---------- Gönderme ----------

        static void Post(Word word, int to, bool quick, params int[] body)
        {
            if (!Linked) return;
            var b = new byte[4 + body.Length];
            (b[0], b[1], b[2], b[3]) = ((byte)TownTag.Fight, (byte)word, Mine, (byte)to);
            for (int i = 0; i < body.Length; i++) b[4 + i] = (byte)body[i];
            TownLife.Current.Fighting(b, quick);
        }

        static byte Flagged(Fighter f) => (byte)((f.Guarding ? Guarding : 0) | (f.Stun > 0 ? Stunned : 0) | (f.Blind > 0 ? Blinded : 0) | (f.Out ? Fallen : 0));

        // Kendi hamlemiz başladı.
        void Tell(FightMove move) { if (Linked) Post(Word.Move, All, false, (int)move, (int)me.Gear); }

        // Vuruşumuz uzaktaki birine değdiyse sonucunu onun oyunu işler.
        void Told(FightHit h)
        {
            if (!Linked || h.From != 0 || !sides[h.To].F.Away) return;
            var to = sides[h.To];
            Post(to.Member >= 0 ? Word.Hit : Word.Help, to.Member >= 0 ? to.Member : helping, false, (int)h.Move, (int)h.Gear, h.Power, h.Parry ? 1 : 0);
        }

        void Report(bool last = false)
        {
            if (!Linked) return;
            var now = (me.Health, Flagged(me), me.Gear);
            if (now != said || last || Time.time > told + .5f)
            {
                (said, told) = (now, Time.time);
                Post(Word.State, All, false, now.Health, now.Item2 | (last ? Last : 0), (int)now.Gear);
            }
            var foe = sides[1];
            if (foe.Member >= 0 || foe.F.Away || foe.Body == null || !foe.Body.Frame) return;
            bool began = foe.F.Now != foeMove && foe.F.Now != null;
            foeMove = foe.F.Now;
            if (!last && !began && Time.time < toldFoe + .1f) return;
            toldFoe = Time.time;
            var b = new byte[24];
            (b[0], b[1], b[2], b[3]) = ((byte)TownTag.Fight, (byte)Word.Foe, Mine, All);
            var p = foe.Body.Frame.localPosition;
            (b[4], b[5], b[6], b[7]) = ((byte)foe.Mark.Kind, (byte)foe.Mark.Who, (byte)(foe.Mark.Who >> 8), (byte)(foe.Mark.From < 0 ? Mine : foe.Mark.From));
            CityCrowd.Put(b, 8, p.x, 3);
            CityCrowd.Put(b, 11, p.y, 2);
            CityCrowd.Put(b, 13, p.z, 3);
            b[16] = (byte)Mathf.RoundToInt(Mathf.Repeat(foe.F.Yaw, 360) / 360 * 255);
            b[17] = (byte)Mathf.Clamp(foe.Speed * 25, 0, 255);
            b[18] = (byte)foe.F.Health;
            b[19] = (byte)(Flagged(foe.F) | (last ? Last : 0));
            b[20] = (byte)foe.F.Gear;
            b[21] = began ? (byte)foe.F.Now.Value : All;
            b[22] = (byte)foe.Mark.Seed;
            b[23] = (byte)foe.Mark.Level;
            TownLife.Current.Fighting(b, !last && !began);
        }

        // ---------- Gelen ----------

        internal static void Heard(byte[] b)
        {
            if (!Current || !TownLife.On || b.Length < 4 || b[3] != All && b[3] != Mine || b[2] == Mine) return;
            Current.Hear((Word)b[1], b[2], b);
        }

        int helping = -1;       // yardım edilen arkadaş

        void Hear(Word word, int from, byte[] b)
        {
            bool ours = fight != null && sides[1].Member == from;
            switch (word)
            {
                case Word.Dare:
                    if (ours) return;
                    var who = TownLife.Current.Person(from)?.Body;
                    var mark = who != null && who.Frame ? who.Frame.GetComponent<FightMark>() : null;
                    if (fight != null || !mark || !Free) { Post(Word.End, from, false, 1); return; }
                    runner.Ui.Toast($"{TownLife.Current.NameOf(from)} sana sataştı!");
                    Start(mark, true);
                    break;
                case Word.End:
                    if (!ours) return;
                    runner.Ui.Toast(b.Length > 4 && b[4] == 1 ? $"{TownLife.Current.NameOf(from)} şu an dövüşecek hâlde değil." : $"{TownLife.Current.NameOf(from)} kavgayı bıraktı.");
                    left = true;
                    Finish(FightEnd.Fled);
                    break;
                case Word.Move:
                    if (b.Length < 6 || b[4] > (int)FightMove.Throw || b[5] >= StreetFight.Gears.Length) return;
                    Friend(from).Rules.Show(0, (FightMove)b[4], (FightGear)b[5]);
                    if (ours) fight.Show(1, (FightMove)b[4], (FightGear)b[5]);
                    break;
                case Word.State:
                    if (b.Length < 7) return;
                    var f = Friend(from);
                    Tune(f, b[4], b[5], b[6]);
                    if (!ours) return;
                    fight.Report(1, b[4], (b[5] & Guarding) != 0);
                    if ((b[5] & (Last | Fallen)) == Last && !fight.Over) { left = true; runner.Ui.Toast($"{TownLife.Current.NameOf(from)} kavgayı bıraktı."); Finish(FightEnd.Fled); }
                    break;
                case Word.Hit:
                    if (!ours || b.Length < 7 || b[4] > (int)FightMove.Throw || b[5] >= StreetFight.Gears.Length) return;
                    if (Often(from)) return;
                    fight.Take(fight.Incoming(1, 0, (FightMove)b[4], (FightGear)b[5], b[6], parry: b.Length > 7 && b[7] == 1));
                    break;
                case Word.Help:
                    if (fight == null || sides[1].F.Away || sides[1].F.Out || b.Length < 7 || b[4] > (int)FightMove.Throw || b[5] >= StreetFight.Gears.Length) return;
                    if (Often(from)) return;
                    fight.Take(fight.Incoming(0, 1, (FightMove)b[4], (FightGear)b[5], b[6], true));
                    break;
                case Word.Foe: Shadow(from, b); break;
            }
        }

        // En çabuk hamle bile bundan uzun sürer: üst üste gelen iletiler sayılmaz.
        bool Often(int from)
        {
            var f = Friend(from);
            if (Time.time < f.Struck + .25f) return true;
            f.Struck = Time.time;
            return false;
        }

        Mirror Friend(int m)
        {
            if (!friends.TryGetValue(m, out var f))
            {
                var one = new Fighter(1) { Away = true };
                friends[m] = f = new Mirror { Owner = m, S = new Side { F = one, Member = m }, Rules = new StreetFight(one, new Fighter(0) { Away = true }) };
            }
            f.Heard = Time.time;
            return f;
        }

        static void Tune(Mirror f, int health, byte flags, int gear)
        {
            // Bayılan da listede kalır: gövdesi yere iner.
            f.Rules.Report(0, Mathf.Max(1, health), (flags & Guarding) != 0);
            f.Flags = flags;
            if (gear < StreetFight.Gears.Length && f.S.F.Now == null && f.S.F.Gear != (FightGear)gear) f.Rules.Wield(0, (FightGear)gear);
        }

        /// <summary>Arkadaşın gövdesi: kavgadaysa kolları ve elindeki buradan durur. Dönen: yere serilme payı, 0–1; kavgada değilse −1.</summary>
        internal static float Friendly(int member, Folk body, float dt)
        {
            if (!Current || !Current.friends.TryGetValue(member, out var f)) return -1;
            if (Time.time > f.Heard + 1.6f || (f.Flags & (Last | Fallen)) == Last)
            {
                Current.Clean(f.S);
                Current.friends.Remove(member);
                return -1;
            }
            Current.Act(f, body, dt, HouseMode.Eye.transform.position);
            f.Down = Mathf.MoveTowards(f.Down, (f.Flags & Fallen) != 0 ? 1 : 0, dt * 2);
            return f.Down;
        }

        void Act(Mirror f, Folk body, float dt, Vector3 look)
        {
            var s = f.S;
            if (s.Body != body) { if (s.Body != null) Clean(s); s.Body = body; }
            var had = s.F.Now;
            f.Rules.Tick(dt);
            if (s.F.Now is { } move && s.Was == null && move is FightMove.Jab or FightMove.Heavy) s.Arm = move == FightMove.Heavy ? 1 : -s.Arm;
            s.Was = had == null ? null : s.F.Now;
            var (wind, hit) = Phase(s.F);
            Held(s);
            Stance(body, s.F, s.Arm, wind, hit, Time.time, (f.Flags & Stunned) != 0, (f.Flags & Blinded) != 0);
            Dizzy(s, (f.Flags & (Stunned | Fallen)) != 0);
            body.Mood = -1;
            body.Look = look;
        }

        // ---------- Arkadaşın kavga ettiği kişi ----------

        void Shadow(int from, byte[] b)
        {
            if (b.Length != 24 || b[4] > (int)FoeKind.Coach || b[20] >= StreetFight.Gears.Length || !HouseMode.Eye || !CareerMode.Active) return;
            var kind = (FoeKind)b[4];
            int who = b[5] | b[6] << 8, of = b[7];
            var at = new Vector3(CityCrowd.Get(b, 8, 3), CityCrowd.Get(b, 11, 2), CityCrowd.Get(b, 13, 3));
            var f = shadows.Find(x => x.Owner == from);
            if (f == null)
            {
                if ((b[19] & Last) != 0 || (at - Here).magnitude > 90) return;
                var mark = FightMark.Find(kind, who, of == Mine ? -1 : of);
                if (!mark && kind == FoeKind.Ambush && CityPearl.Thug(transform, b[22]) is { } body)
                {
                    mark = FightMark.Put(body, kind, who, "Siyah İnci'nin adamı", b[23]);
                    body.Frame.localPosition = at;
                }
                if (!mark || FightMark.Holds(mark.F)) return;
                mark.Hold(true);
                mark.Began?.Invoke();
                var one = new Fighter(1) { Away = true };
                shadows.Add(f = new Mirror { Owner = from, S = new Side { F = one, Body = mark.F, Mark = mark }, Rules = new StreetFight(one, new Fighter(0) { Away = true }) });
            }
            (f.Heard, f.At, f.Yaw, f.Speed) = (Time.time, at, b[16] / 255f * 360, b[17] / 25f);
            Tune(f, b[18], b[19], b[20]);
            if (b[21] <= (int)FightMove.Throw) f.Rules.Show(0, (FightMove)b[21], (FightGear)b[20]);
            if (fight != null && helping == from)
            {
                fight.Report(1, b[18], (b[19] & Guarding) != 0);
                if (b[21] <= (int)FightMove.Throw) fight.Show(1, (FightMove)b[21], (FightGear)b[20]);
            }
            if ((b[19] & Last) != 0) Part(f);
        }

        // Kavga orada bitti: bayılan burada da yatar, ötekiler yerine döner.
        void Part(Mirror f)
        {
            shadows.Remove(f);
            Clean(f.S);
            if (fight != null && helping == f.Owner && !fight.Over) { left = true; Finish(FightEnd.Fled); }
            var s = f.S;
            if (s.Body == null || !s.Body.Frame || !s.Mark) return;
            s.Y = s.Body.Frame.localPosition.y;
            bool thug = s.Mark.Kind == FoeKind.Ambush;
            if ((f.Flags & Fallen) != 0) rest.Add(new Rested { F = s.Body, Mark = s.Mark, Y = s.Y, Now = Mode.Down, Own = thug, Stay = 7, Home = s.Mark.Home?.Invoke() ?? default });
            else Return(s);
        }

        void Shadows(float dt)
        {
            for (int i = shadows.Count - 1; i >= 0; i--)
            {
                var f = shadows[i];
                if (f.S.Body == null || !f.S.Body.Frame) { shadows.RemoveAt(i); continue; }
                if (Time.time > f.Heard + 2.5f || !Linked) { Part(f); continue; }
                var frame = f.S.Body.Frame;
                f.At += Quaternion.Euler(0, f.Yaw, 0) * Vector3.forward * (Mathf.Min(f.Speed, 2) * dt * .3f);
                frame.localPosition = (f.At - frame.localPosition).sqrMagnitude > 16 ? f.At : Vector3.Lerp(frame.localPosition, f.At, 1 - Mathf.Exp(-dt * 10));
                frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.Euler(0, f.Yaw, 0), dt * 420);
                Act(f, f.S.Body, dt, TownLife.Current.Person(f.Owner) is { Shown: true } a ? a.HeadTop : HouseMode.Eye.transform.position);
                f.S.Body.Tick(dt, f.Speed);
            }
        }
    }
}
