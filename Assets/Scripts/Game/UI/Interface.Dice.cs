using System.Linq;
using Okey.Core;
using Okey.Core.Dice;
using UnityEngine;

namespace Okey.Game
{
    // Zar masalarının (Büyük Zar, Barbut, Tavla) göstergeleri ve düğmeleri.
    public sealed partial class Interface
    {
        bool Rolling => app.board?.Parlor?.DiceRolling == true;

        static string Pair(int packed) => packed <= 0 ? "—" : packed >= 10 ? $"{packed / 10}-{packed % 10}" : packed.ToString();

        string DiceSecondLine(Snapshot v)
        {
            var p = v.parlor;
            if (Rolling) return "Zar yuvarlanıyor…";
            string last = p.dice.Length > 0 && p.roller >= 0 ? $"Son atış: {v.chairs[p.roller].name} {string.Join("-", p.dice)}" : "Henüz zar atılmadı";
            switch (v.game)
            {
                case RoomRules.Tavla:
                    return last + (p.moves.Length > 0 ? $"   •   Kalan zar: {string.Join(" ", p.moves)}" : "") +
                        (p.pips.Length == 2 ? $"   •   Kalan yol: sen {p.pips[v.me]} · rakip {p.pips[1 - v.me]}" : "");
                case RoomRules.BuyukZar: return last + $"   •   Tur {p.handNumber}";
                default: return last;
            }
        }

        string DiceMine(Snapshot v)
        {
            var p = v.parlor;
            int me = v.me;
            if (v.game == RoomRules.Tavla)
                return $"Pulların: {(me == 0 ? "beyaz" : "kırmızı")}    •    Toplanan: {Get(p.off, me)}/15" + (Get(p.bar, me) > 0 ? $"    •    Kırık: {Get(p.bar, me)}" : "");
            string mine = Rolling ? "…" : Pair(Get(p.rolls, me));
            return $"Senin atışın: {mine}" + (Get(p.eliminated, me) ? (v.game == RoomRules.Barbut ? "    •    Yandın" : "    •    Bu turda yoksun") : "");
        }

        string DiceBoardValue(Snapshot v, int s)
        {
            var p = v.parlor;
            if (v.game == RoomRules.Tavla) return $"Toplanan {Get(p.off, s)}/15" + (p.pips.Length == 2 ? $" · yol {p.pips[s]}" : "");
            return $"Atış {Pair(Get(p.rolls, s))}" + (Get(p.eliminated, s) ? (v.game == RoomRules.Barbut ? "  yandı" : "  dışarıda") : "");
        }

        string DiceContext(Snapshot v)
        {
            var p = v.parlor;
            bool mine = p.turnSeat == v.me;
            if (Rolling) return "Zar yuvarlanıyor…";
            if (!mine) return p.turnSeat >= 0 ? $"{v.chairs[p.turnSeat].name} {(DiceNeedsRoll(v) ? "zar atıyor" : "oynuyor")}" : "";
            if (DiceNeedsRoll(v))
                return v.game == RoomRules.Tavla && p.stage == (int)TavlaStage.Opening ? "Kim başlayacak? Bir zar at" : "Zarı at (zarlara ya da düğmeye tıkla)";
            var tavla = app.board?.Parlor;
            return tavla != null && tavla.TavlaFrom >= 0 ? "Yeşil halkalardan birine tıkla (sağ tık: vazgeç)" : "Oynatacağın pulu seç (sarı halkalı haneler)";
        }

        static bool DiceNeedsRoll(Snapshot v) => v.game != RoomRules.Tavla || v.parlor.stage is (int)TavlaStage.Opening or (int)TavlaStage.Rolling;

        string DiceBarKey(Snapshot v) => RoomRules.IsDiceGame(v.game) ? $"{Rolling}/{app.board?.Parlor?.TavlaFrom}/{v.parlor.moves.Length}" : "";

        void BuildDiceBar(Snapshot v)
        {
            var p = v.parlor;
            if (p.turnSeat != v.me || Rolling || !DiceNeedsRoll(v)) return;
            Action(parlorBar, "⚄  Zar At", -20, () => app.link?.Send(Intent.DiceRoll), 0, 240, "175C36F0", 44, null, 19);
        }
    }
}
