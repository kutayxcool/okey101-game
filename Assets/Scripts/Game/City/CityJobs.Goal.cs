using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // İşin haritadaki hedefi ve sağ üstteki kartta duran son sonucu.
    internal sealed partial class CityJobs
    {
        string goalName;
        Vector2 goalAt;

        void Aim(string name, float x, float z)
        {
            (goalName, goalAt) = (name, new Vector2(x, z));
            CityMap.Aim(name, x, z);
        }
        void ForgetGoal()
        {
            if (goalName != null && CityMap.GoalName == goalName) CityMap.Forget();
            goalName = null;
        }
        // Telefondan başka yere yol çizdiren, orayı kapatınca işin yoluna döner.
        void KeepGoal() { if (goalName != null && CityMap.GoalName == null) CityMap.Aim(goalName, goalAt.x, goalAt.y); }

        internal readonly struct Outcome
        {
            internal readonly string Title, Line, Rank;
            internal readonly int Pay, Tip, Stars;
            internal readonly float Until;
            internal Outcome(string title, string line, int pay, int tip, int stars, string rank, float until) => (Title, Line, Pay, Tip, Stars, Rank, Until) = (title, line, pay, tip, stars, rank, until);
        }
        /// <summary>Biten işin sonucu; birkaç saniye kartta kalır.</summary>
        internal Outcome? Last { get; private set; }

        void Result(string title, string line, int pay, int tip, int stars, string rank)
        {
            Last = new Outcome(title, line, pay, tip, stars, rank, Time.time + 7);
            if (rank == null) return;
            ScreenSound.Play("kazan1", .6f);
            runner.Ui.Toast($"Ustalık arttı: {Lang.T(rank)}. Artık her iş yüzde sekiz fazla kazandırır.");
        }
    }
}
