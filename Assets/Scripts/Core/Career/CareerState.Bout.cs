using System;

namespace Okey.Core.Career
{
    /// <summary>Sıradan bahis masası olmayan maçlar: şehir şampiyonası, koğuştaki okey, rakip patronla düello ve salonun hafta sonu turnuvası.</summary>
    public enum Bout { None, Title, Cell, Duel, Open }

    // Özel maçlara oturmak. Şampiyona ve koğuş maçında bahis yoktur; masaya konan jeton geri döner. Düelloda ortadaki para gerçektir.
    public sealed partial class CareerState
    {
        /// <summary>Oturulan özel maç; sıradan masada None.</summary>
        public Bout Bouting { get; private set; }

        public int BoutGame(Bout b) => b switch { Bout.Title => City.game, Bout.Cell => RoomRules.Okey, Bout.Duel => RoomRules.Tavla, Bout.Open => OpenGame, _ => RoomRules.Okey };
        public int BoutStake(Bout b) => b == Bout.Duel ? Rival.stake : CupToken;
        public int BoutMinutes(Bout b) => b == Bout.Duel ? Duration(RoomRules.Tavla) : CupMinutes(BoutGame(b));

        /// <summary>Rakibin gücü: turlar ilerledikçe artar, finalde bile yenilebilir kalır.</summary>
        public int BoutSkill(Bout b) => b == Bout.Title ? Math.Min(4, 1 + City.round) : b == Bout.Open ? OpenSkill : 2;

        public string BoutRival(Bout b) => b switch { Bout.Title => TitleRival, Bout.Cell => CellMates.All[0].Name, Bout.Duel => RivalName, Bout.Open => OpenRival, _ => "" };

        public RoomRules BoutRules(Bout b)
        {
            var r = CupRules(BoutGame(b), BoutSkill(b));
            r.Stake = BoutStake(b);
            if (b == Bout.Open) r.Skill = Math.Min(4, BoutSkill(b));
            return r;
        }

        public bool CanSitBout(Bout b, out string reason)
        {
            reason = !Running ? "Kariyer bitti." : Seated ? "Zaten bir masadasın." : b switch
            {
                Bout.Title => TitleReady ? null : !City.begun ? "Şampiyona daha başlamadı." : City.joined && City.mine < 0 ? "Bu şampiyonada elendin." : "Şu an sıra sende değil.",
                Bout.Cell => !InCell ? "Koğuşta değilsin." : Data.minute + BoutMinutes(b) > DayEnd - 10 ? "Neredeyse sabah oldu, taşlar toplandı." : null,
                Bout.Duel => Rival.stake <= 0 ? "Ortada bir meydan okuma yok." : Data.money < Rival.stake ? "Ortaya koyacak paran yok." : null,
                Bout.Open => !OpenReady ? "Turnuvada sıra sende değil." : !IsOpen(CareerVenue.Salon) ? ClosedReason(CareerVenue.Salon) : null,
                _ => "Böyle bir maç yok."
            };
            // Cebi boş olan da oynayabilsin: jeton yalnız masanın göstergesidir.
            if (reason == null && b != Bout.Duel && Data.money < CupToken) reason = "Cebinde jeton parası bile yok.";
            return reason == null;
        }

        public bool SitBout(Bout b)
        {
            if (!CanSitBout(b, out _)) return false;
            int stake = BoutStake(b);
            Bouting = b;
            Data.money -= stake;
            Data.pendingStake = stake;
            Data.pendingGame = BoutGame(b);
            if (b == Bout.Duel) Data.lastStake = stake;
            Spent(BoutMinutes(b));
            Data.games++;
            return true;
        }

        // Maç bitti ya da masadan kalkıldı.
        void EndBout(int net, bool fled)
        {
            var b = Bouting;
            Bouting = Bout.None;
            int stake = Data.pendingStake;
            Data.pendingStake = 0;
            // Şampiyonada okeyde ilk ikiye giren, satrançta ve damada berabere kalan da tur atlar (net 0).
            bool won = !fled && (net > 0 || net == 0 && b == Bout.Title);
            if (won) { Data.wins++; CountGame(); }
            if (b != Bout.Duel) Data.money += stake;
            switch (b)
            {
                case Bout.Title: TitleResult(won); break;
                case Bout.Cell: CellResult(won); break;
                case Bout.Open: OpenResult(won); break;
                case Bout.Duel:
                    if (net == 0 && !fled) Data.money += stake;
                    else
                    {
                        if (won) { Data.money += stake * 2L; Data.won += stake; } else Data.lost += stake;
                        DuelResult(won, stake);
                    }
                    Note(won ? "Düello kazancı" : "Düello");
                    break;
            }
        }

        void UndoBout()
        {
            Data.money += Data.pendingStake;
            Data.pendingStake = 0;
            Unspent(BoutMinutes(Bouting));
            Data.games = Math.Max(0, Data.games - 1);
            Bouting = Bout.None;
        }
    }
}
