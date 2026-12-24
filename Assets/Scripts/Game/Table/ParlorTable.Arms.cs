using System.Linq;
using UnityEngine;
using Okey.Core.Party;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Bilek güreşi: iki oyuncunun sağ kolu masanın ortasında kenetlenir. Eğim sunucudan gelir, ekranda yumuşatılır;
    // zorlanan kollar titrer, bastıkça gövdeler öne yüklenir.
    internal sealed partial class ParlorTable
    {
        internal const float ArmShift = .93f, ElbowPad = .065f;
        const float ArmReach = .30f, ArmMost = 74f, ElbowSide = .10f, ElbowBack = .35f;
        /// <summary>Masadaki figürler; kolları buradan kilitlenir (Board verir).</summary>
        internal PlayerFigure[] People;
        float leanShown, leanSpeed, armHeat;
        readonly float[] armPush = new float[2];
        int armRound = -1;

        /// <summary>Göstergenin eğimi: kendi yönüme artı, -1 ile 1 arası.</summary>
        public float LeanMine => (me == 0 ? leanShown : -leanShown) / (float)BilekGame.Goal;

        // İbre bu ekranda işler; sunucuya yalnız basılan anda ortaya uzaklığı gider.
        float needleTurn, armWaitAt, armClockAt, armPressAt = -9;
        public float ArmNeedle => Mathf.Sin(needleTurn * Mathf.PI * 2);
        public float ArmWait => info != null && info.clocks.Length > 1 && info.clocks[1] > 0 ? Mathf.Max(0, info.clocks[1] - (Time.time - armWaitAt)) : 0;
        public float ArmClock => info == null || info.clocks.Length == 0 ? 0 : Mathf.Max(0, (float)BilekGame.RoundTime - info.clocks[0] - (ArmWait > 0 ? 0 : Time.time - armClockAt));
        public string ArmFlash { get; private set; } = "";
        public float ArmFlashUntil { get; private set; }

        /// <summary>Oyuncu bastı. at: ibrenin ortaya uzaklığı, binde. Raunt başlamadıysa ya da çok sık basıldıysa sayılmaz.</summary>
        public bool ArmPress(out int at)
        {
            at = Mathf.RoundToInt(Mathf.Abs(ArmNeedle) * 1000);
            if (info == null || info.winners.Length > 0 || info.clocks.Length < 2 || info.clocks[1] > 0 || Time.time - armPressAt < BilekGame.MinGap + .04f) return false;
            armPressAt = Time.time;
            double zone = BilekGame.ZoneFor(info.streaks[me]) * 1000;
            ArmFlash = at > zone ? "Kaçtı!" : at < zone * BilekGame.Core ? "Tam orta!" : "İyi!";
            ArmFlashUntil = Time.time + .7f;
            return true;
        }

        void BuildArms() { }

        void RefreshArms()
        {
            armWaitAt = armClockAt = Time.time;
            if (info.handNumber != armRound) { armRound = info.handNumber; armPush[0] = armPush[1] = 0; }
        }

        void TickArms(float dt)
        {
            if (info == null || info.clocks.Length < 2) return;
            needleTurn = Mathf.Repeat(needleTurn + dt / (float)BilekGame.PeriodFor(info.streaks.Length > me ? info.streaks[me] : 0), 1);
            float target = info.winners.Length > 0 ? (info.winners[0] == 0 ? 100 : -100) : info.lean;
            leanShown = Mathf.SmoothDamp(leanShown, target, ref leanSpeed, .16f, 900, dt);
            bool fight = info.winners.Length == 0 && info.clocks[1] <= 0;
            armHeat = Mathf.MoveTowards(armHeat, fight ? .55f + .45f * Mathf.Abs(leanShown) / 100 : 0, dt * 1.6f);
            for (int s = 0; s < 2; s++) armPush[s] = Mathf.MoveTowards(armPush[s], 0, dt * 2.6f);
            if (People == null) return;

            float shake = armHeat * .0035f, now = Time.time;
            float a = leanShown / 100 * ArmMost * Mathf.Deg2Rad + Mathf.Sin(now * 31) * shake * 2 + Mathf.Sin(now * 47 + 1) * shake;
            // Kenetlenen eller masanın ortasında, dirseklerin arasından geçen eksende yatar. Artı eğim 0 numaralı koltuğun soluna.
            var clasp = new Vector3(-Mathf.Sin(a) * ArmReach, Felt + .047f + Mathf.Cos(a) * ArmReach, Mathf.Sin(now * 23) * shake);
            for (int s = 0; s < 2 && s < People.Length; s++)
            {
                if (People[s] == null) continue;
                var seat = seats[s];
                var elbow = seat.InverseTransformPoint(root.TransformPoint(SeatRot(s) * new Vector3(ElbowSide, 0, -ElbowBack) + Vector3.up * (Felt + ElbowPad)));
                var hand = seat.InverseTransformPoint(root.TransformPoint(clasp + SeatRot(s) * new Vector3(.026f, 0, -.012f)));
                float mine = s == 0 ? a : -a;
                People[s].Brace = (elbow, hand, mine * Mathf.Rad2Deg, 19 + 6 * armPush[s] + 5 * armHeat);
            }
        }

        // Ritmi tutturan yüklenir.
        void ArmPushed(int seat, bool strong)
        {
            if ((uint)seat > 1) return;
            armPush[seat] = strong ? 1 : .6f;
        }
    }
}
