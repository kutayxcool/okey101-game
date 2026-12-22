using System.Linq;
using Okey.Core;
using Okey.Core.Dice;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    // Zar masaları: zara tıklayıp atma, tavlada pul seçip gideceği haneye tıklama.
    public sealed partial class Controls
    {
        void DiceInput(Snapshot v, Session net, Hit hit, Mouse m)
        {
            var p = v.parlor;
            var table = app.board.Parlor;
            bool mine = p.turnSeat == v.me && !table.DiceRolling;
            bool left = m.leftButton.wasPressedThisFrame, right = m.rightButton.wasPressedThisFrame;
            bool needsRoll = v.game != RoomRules.Tavla || p.stage is (int)TavlaStage.Opening or (int)TavlaStage.Rolling;
            if (!mine) return;
            if (needsRoll)
            {
                if (Keyboard.current?.enterKey.wasPressedThisFrame == true || (left && !app.OverHelpers(m.position.ReadValue())))
                {
                    HoverPrompt = null;
                    net.Send(Intent.DiceRoll);
                }
                else HoverPrompt = "[Sol Tık / Enter] Zarı at";
                return;
            }
            if (v.game != RoomRules.Tavla) return;
            if (right && table.TavlaFrom >= 0) { table.TavlaFrom = -1; table.ShowMarkers(); app.UI?.ParlorRefreshBar(); return; }
            if (!hit || hit.spot != Spot.Point) { HoverPrompt = null; return; }
            var moves = p.legal.Select(ParlorHost.DecodeMove).ToList();
            int point = hit.index;
            if (table.TavlaFrom >= 0)
            {
                // Hedef: hane, ya da 25 (toplama çekmecesi).
                var options = moves.Where(x => x.from == table.TavlaFrom && (point == 25 ? x.to < 0 || x.to > 23 : x.to == point)).ToList();
                if (options.Count > 0)
                {
                    var best = options.OrderBy(x => x.die).First();
                    HoverPrompt = point == 25 ? $"[Sol Tık] Pulu topla ({best.die})" : $"[Sol Tık] {best.die} ile oyna";
                    if (left)
                    {
                        net.Send(Intent.DiceMove, best.from, sub: best.die);
                        table.TavlaFrom = -1;
                        app.UI?.ParlorRefreshBar();
                    }
                    return;
                }
            }
            if (moves.Any(x => x.from == point))
            {
                HoverPrompt = "[Sol Tık] Bu pulu seç";
                if (left)
                {
                    table.TavlaFrom = point;
                    table.ShowMarkers();
                    app.UI?.ParlorRefreshBar();
                }
            }
            else HoverPrompt = null;
        }
    }
}
