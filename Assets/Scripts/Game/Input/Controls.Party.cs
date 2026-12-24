using System.Linq;
using Okey.Core;
using Okey.Core.Party;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    // Eğlence masaları: karttaki sayıya, piyona, el kartına ve denizdeki kareye tıklama; bilek güreşinde basma anı.
    public sealed partial class Controls
    {
        void PartyInput(Snapshot v, Session net, Hit hit, Mouse m)
        {
            var p = v.parlor;
            var table = app.board.Parlor;
            HoverPrompt = null;
            bool over = app.CursorFree && app.OverHelpers(m.position.ReadValue());
            bool left = m.leftButton.wasPressedThisFrame && !over, right = m.rightButton.wasPressedThisFrame && !over;
            int point = !over && hit && hit.spot == Spot.Point ? hit.index : -1;
            table.HoveredPawn = -1;
            table.SeaHover = -1;
            if (p.winners.Length > 0) return;
            bool mine = p.turnSeat == v.me;
            switch (v.game)
            {
                case RoomRules.Tombala: TombalaInput(v, net, table, point, left); break;
                case RoomRules.KizmaBirader:
                    if (!mine || table.DiceRolling || table.PawnsMoving) return;
                    if (p.stage == 0)
                    {
                        HoverPrompt = "[Sol Tık / Enter] Zarı at";
                        if (left || Keyboard.current?.enterKey.wasPressedThisFrame == true) net.Send(Intent.DiceRoll);
                        return;
                    }
                    if (point < 0) return;
                    if (!p.legal.Contains(point)) { HoverPrompt = "Bu piyon bu zarla oynayamaz"; return; }
                    table.HoveredPawn = point;
                    HoverPrompt = "[Sol Tık] Bu piyonu oyna";
                    if (left) net.Send(Intent.PartyMove, point);
                    break;
                case RoomRules.Blof: BlofInput(v, table, hit, over, mine, left, right); break;
                case RoomRules.BilekGuresi:
                {
                    if (TopDown) SetTopDown(false);
                    var k = Keyboard.current;
                    if (left || k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                        if (table.ArmPress(out int at)) net.Send(Intent.PartyPush, at);
                    break;
                }
                default: SeaInput(v, net, table, point, left, right); break;
            }
        }

        void TombalaInput(Snapshot v, Session net, ParlorTable table, int cell, bool left)
        {
            var p = v.parlor;
            if (Keyboard.current?.enterKey.wasPressedThisFrame == true) { net.Send(Intent.PartyClaim); return; }
            int k = v.me * 27 + cell;
            if (cell < 0 || k >= p.card.Length || p.card[k] == 0) return;
            int number = p.card[k];
            if (p.marks[k] != 0) { HoverPrompt = $"{number}  •  kapandı"; return; }
            HoverPrompt = $"[Sol Tık] {number} sayısını kapat";
            if (!left) return;
            if (!p.drawn.Contains(number)) { app.Toast($"{number} daha çekilmedi."); return; }
            net.Send(Intent.PartyMark, number);
        }

        void BlofInput(Snapshot v, ParlorTable table, Hit hit, bool over, bool mine, bool left, bool right)
        {
            var p = v.parlor;
            table.Hovered = -1;
            if (over || table.BlofRevealing) return;
            if (right && table.Selected.Count > 0) { table.Selected.Clear(); app.UI?.ParlorRefreshBar(); return; }
            int k = hit && hit.spot == Spot.Card && hit.index < p.hand.Length ? hit.index : -1;
            if (k < 0) return;
            table.Hovered = k;
            string name = Okey.Core.Casino.Cards.Text(p.hand[k]);
            bool on = table.Selected.Contains(k);
            HoverPrompt = $"[Sol Tık] {name}: {(on ? "bırak" : "seç")}" + (table.Selected.Count > 0 ? "   •   [Sağ Tık] Seçimi bırak" : "");
            if (!left) return;
            if (on) table.Selected.Remove(k);
            else if (table.Selected.Count >= BlofGame.Most) { app.Toast("En çok 4 kart atılır."); return; }
            else table.Selected.Add(k);
            app.UI?.ParlorRefreshBar();
        }

        void SeaInput(Snapshot v, Session net, ParlorTable table, int point, bool left, bool right)
        {
            var p = v.parlor;
            table.SeaHover = point;
            if (p.stage == 0)
            {
                if (!table.SeaPlacing) return;
                if (right || Keyboard.current?.rKey.wasPressedThisFrame == true) { table.SeaTurn(point >= 100 ? point - 100 : -1); app.UI?.ParlorRefreshBar(); return; }
                if (point < 100) return;
                int ship = table.ShipAt(point - 100);
                if (table.HeldShip >= 0) HoverPrompt = null; // ne yapılacağı alttaki çubukta yazar
                else if (ship >= 0) HoverPrompt = $"[Sol Tık] {AmiralGame.ShipNames[ship]}: al   •   [R / Sağ Tık] Çevir";
                if (left && table.SeaClick(point - 100)) app.UI?.ParlorRefreshBar();
                return;
            }
            if (point is < 0 or >= 100 || p.turnSeat != v.me) return;
            string cell = SeaName(point);
            if (p.enemy.Length < 100 || p.enemy[point] != 0) { HoverPrompt = $"{cell}  •  buraya atıldı"; return; }
            HoverPrompt = $"[Sol Tık] {cell} karesine ateş et";
            if (left) net.Send(Intent.PartyShoot, point);
        }

        internal static string SeaName(int cell) => $"{(char)('A' + cell / 10)}{cell % 10 + 1}";
    }
}
