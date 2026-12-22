using System.Linq;
using Okey.Core;
using Okey.Core.Board;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    // Satranç ve dama: önce taşa, sonra gideceği kareye tıklanır.
    public sealed partial class Controls
    {
        void BoardInput(Snapshot v, Session net, Hit hit, Mouse m)
        {
            var p = v.parlor;
            var table = app.board.Parlor;
            HoverPrompt = null;
            if (p.turnSeat != v.me || p.board.Length < 64 || table.Promoting.from >= 0) return;
            if (app.CursorFree && app.OverHelpers(m.position.ReadValue())) return;
            bool left = m.leftButton.wasPressedThisFrame, right = m.rightButton.wasPressedThisFrame;
            void Select(int square)
            {
                table.BoardFrom = square;
                table.ShowHints();
                app.UI?.ParlorRefreshBar();
            }
            if (right && table.BoardFrom >= 0 && p.chain < 0) { Select(-1); return; }
            if (!hit || hit.spot != Spot.Point || (uint)hit.index >= 64) return;

            int square = hit.index;
            var moves = p.legal.Select(BoardGame.DecodeMove).ToList();
            var here = moves.Where(x => x.from == table.BoardFrom && x.to == square).ToList();
            if (here.Count > 0)
            {
                HoverPrompt = $"[Sol Tık] {BoardGame.SquareName(square).ToUpperInvariant()} karesine oyna";
                if (!left) return;
                if (here.Count > 1)
                {
                    // Terfi: hangi taşın çıkacağı alttaki çubuktan seçilir.
                    table.Promoting = (table.BoardFrom, square);
                    app.UI?.ParlorRefreshBar();
                    return;
                }
                net.Send(Intent.BoardMove, BoardGame.EncodeMove(here[0].from, here[0].to, here[0].promote));
                Select(-1);
                return;
            }
            int piece = p.board[square] * (p.white == v.me ? 1 : -1);
            if (piece <= 0 || p.chain >= 0) return;
            string name = v.game == RoomRules.Satranc ? ChessGame.PieceNames[piece] : piece == 2 ? "Dama" : "Taş";
            if (!moves.Any(x => x.from == square))
            {
                HoverPrompt = v.game == RoomRules.Dama && moves.Count > 0 ? $"{name}  •  bu elde oynayamaz (taş almak zorunlu olabilir)" : $"{name}  •  gidecek yeri yok";
                return;
            }
            HoverPrompt = square == table.BoardFrom ? "[Sağ Tık] Seçimi bırak" : $"[Sol Tık] {name}: seç";
            if (left && square != table.BoardFrom) Select(square);
        }
    }
}
