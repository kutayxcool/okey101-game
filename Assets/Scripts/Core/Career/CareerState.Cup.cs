using System;

namespace Okey.Core.Career
{
    // Kendi kahvehanende turnuva maçına oturmak: bahis yoktur, maç kısadır, sonucu turnuvanın tablosuna yazılır.
    public sealed partial class CareerState
    {
        public const int CupToken = 10; // masaya konan sembolik jeton, maçtan sonra geri döner

        /// <summary>Turnuva maçı oynanan mekân; oturulmuyorsa null.</summary>
        public Venue CupSeat { get; private set; }

        /// <summary>Turnuva maçı tek partidir, süresi de yarıdır.</summary>
        public static int CupMinutes(int game) => Duration(game) / 2;

        public static RoomRules CupRules(int game, int skill)
        {
            var r = RulesFor(game, CupToken, RoomRules.HasSkill(game) ? Math.Max(0, Math.Min(4, skill - 1)) : -1);
            r.Rounds = 1;
            r.PistiTarget = 51;
            return r;
        }

        public bool CanSitCup(Venue v, out string reason)
        {
            reason = !Running ? "Kariyer bitti." : Seated ? "Zaten bir masadasın." : !v.CupOn ? "Şu an turnuva yok."
                : !v.CupReady ? v.CupAlive ? "Bu turu geçtin, sıradaki turu bekle." : "Bu turnuvada elendin."
                : Data.money < CupToken ? "Cebinde jeton parası bile yok." : null;
            return reason == null;
        }

        /// <summary>Turnuvadaki rakibin satranç gücü.</summary>
        public static int CupSkill(Venue v)
        {
            int b = v.CupPair(v.Cup.round == 0 ? 0 : v.Cup.round == 1 ? 4 : 6).b;
            return b < 0 ? 3 : v.Cup.skill[b];
        }

        public bool SitCup(Venue v)
        {
            if (!CanSitCup(v, out _)) return false;
            CupSeat = v;
            v.CupSit(true);
            Data.money -= CupToken;
            Data.pendingStake = CupToken;
            Data.pendingGame = v.Cup.game;
            Data.lastStake = CupToken;
            Data.minute = Math.Min(DayEnd, Data.minute + CupMinutes(v.Cup.game));
            Data.games++;
            return true;
        }

        void CupOver(bool won)
        {
            if (won) { Data.wins++; CountGame(); }
            var v = CupSeat;
            CupSeat = null;
            v.CupResult(won);
        }
    }
}
