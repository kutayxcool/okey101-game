using Okey.Core;
using Okey.Core.Board;
using UnityEngine;

namespace Okey.Game
{
    // Satranç ve damanın göstergeleri ve düğmeleri.
    public sealed partial class Interface
    {
        bool resignArmed;

        static string BoardColor(Snapshot v, int seat) => v.parlor.white == seat ? "beyaz" : "siyah";

        // Taş üstünlüğü: satrançta piyon değeriyle, damada taş sayısıyla.
        static int BoardLead(Snapshot v, int seat)
        {
            int sum = 0;
            foreach (int c in v.parlor.board)
                sum += System.Math.Sign(c) * (v.game == RoomRules.Dama ? 1 : Mathf.Abs(c) switch { 1 => 1, 2 => 3, 3 => 3, 4 => 5, 5 => 9, _ => 0 });
            return v.parlor.white == seat ? sum : -sum;
        }

        string BoardClock(int seat) => app.board?.Parlor != null ? ParlorTable.ClockText(app.board.Parlor.ClockLeft(seat)) : "";

        string BoardSecondLine(Snapshot v)
        {
            var p = v.parlor;
            string last = p.lastFrom >= 0 ? $"Son hamle: {BoardGame.SquareName(p.lastFrom).ToUpperInvariant()}–{BoardGame.SquareName(p.lastTo).ToUpperInvariant()}" : "Beyaz başlar";
            return last + $"   •   Süre: sen {BoardClock(v.me)} · rakip {BoardClock(1 - v.me)}" + (p.checkAt >= 0 ? "   •   Şah!" : "");
        }

        string BoardMine(Snapshot v)
        {
            int lead = BoardLead(v, v.me);
            return $"Taşların: {BoardColor(v, v.me)}" + (lead == 0 ? "    •    Taşlar eşit" : lead > 0 ? $"    •    Öndesin: +{lead}" : $"    •    Geridesin: −{-lead}");
        }

        string BoardValue(Snapshot v, int s)
        {
            int lead = BoardLead(v, s);
            return $"{BoardColor(v, s)} · {BoardClock(s)}" + (lead > 0 ? $" · +{lead}" : "") + (v.parlor.ending.Length > 0 && v.parlor.winners.Length < 2 && System.Array.IndexOf(v.parlor.winners, s) >= 0 ? $"  ({v.parlor.ending})" : "");
        }

        string BoardContext(Snapshot v)
        {
            var p = v.parlor;
            var table = app.board?.Parlor;
            if (p.offer == 1 - v.me) return $"{v.chairs[p.offer].name} beraberlik öneriyor";
            if (p.turnSeat != v.me) return p.turnSeat >= 0 ? $"{v.chairs[p.turnSeat].name} düşünüyor" + (p.offer == v.me ? "   ·   beraberlik önerdin" : "") : "";
            if (table != null && table.Promoting.from >= 0) return "Piyonun son sıraya ulaştı: hangi taş çıksın?";
            if (p.chain >= 0) return "Alış sürüyor: aynı taşla yeşil kareye oyna";
            if (p.checkAt >= 0) return "Şahın tehdit altında: koru, kaç ya da tehdidi al";
            return table != null && table.BoardFrom >= 0 ? "Yeşil karelerden birine tıkla (sağ tık: vazgeç)" : "Sıra sende: oynatacağın taşı seç";
        }

        string BoardBarKey(Snapshot v)
        {
            var t = app.board?.Parlor;
            return RoomRules.IsBoardGame(v.game) && t != null ? $"{t.Promoting}/{v.parlor.offer}/{resignArmed}/{v.parlor.plies / 10}" : "";
        }

        void BuildBoardBar(Snapshot v)
        {
            var p = v.parlor;
            var net = app.link;
            var table = app.board?.Parlor;
            const string Bg = "1B221FF0", Go = "175C36F0", Warn = "6E2A20F0";
            if (table != null && table.Promoting.from >= 0 && p.turnSeat == v.me)
            {
                for (int i = 0; i < 4; i++)
                {
                    int piece = 5 - i;
                    Action(parlorBar, ChessGame.PieceNames[piece], -20, () =>
                    {
                        var (from, to) = table.Promoting;
                        table.Promoting = (-1, -1);
                        table.BoardFrom = -1;
                        net.Send(Intent.BoardMove, BoardGame.EncodeMove(from, to, piece));
                        parlorKey = null;
                    }, -225 + i * 150, 140, i == 0 ? Go : Bg, 42, null, 17);
                }
                return;
            }
            if (p.offer == 1 - v.me)
            {
                Action(parlorBar, "Kabul Et", -20, () => net.Send(Intent.BoardDraw, 1), -110, 200, Go, 42, null, 17);
                Action(parlorBar, "Devam Edelim", -20, () => net.Send(Intent.BoardDraw, 0), 110, 200, Bg, 42, null, 17);
                return;
            }
            Action(parlorBar, "Beraberlik Öner", -20, () => net.Send(Intent.BoardDraw, 1), -110, 200, Bg, 38, null, 15);
            Action(parlorBar, resignArmed ? "Emin misin?" : "Pes Et", -20, () =>
            {
                if (resignArmed) net.Send(Intent.BoardResign);
                resignArmed = !resignArmed;
                parlorKey = null;
            }, 110, 200, Warn, 38, null, 15);
        }
    }
}
