using Okey.Core;
using Okey.Core.Sport;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    // Dart ve bilardonun girdisi. Dartta tek düğme: kayan çubuğu durdur. Bilardoda fare yön verir; sol tuşa
    // basıp geri çekince güç dolar, bırakınca (ya da hızla ileri itince) vurulur.
    public sealed partial class Controls
    {
        const float PushSpeed = 2400; // piksel/sn: ıstakayı ileri fırlatma
        float peakPull;
        Vector2 pullFrom;
        bool pulling;

        void SportInput(Snapshot v, Session net, Keyboard k, Mouse m)
        {
            var table = app.board.Sport;
            HoverPrompt = null;
            app.board.Zooming = k.shiftKey.isPressed;
            if (table?.Info == null) return;
            if (table.IsDart)
            {
                if (TopDown) SetTopDown(false);
                DartInput(table, k, m);
            }
            else PoolInput(v, table, k, m);
            // Seyrederken Alt basılı fare masanın çevresinde dolaştırır.
            if (k.altKey.isPressed && !table.Steering && !TopDown)
            {
                var d = m.delta.ReadValue() * app.settings.sensitivity;
                table.Orbit = Mathf.Repeat(table.Orbit + d.x, 360);
                table.OrbitHeight = Mathf.Clamp(table.OrbitHeight - d.y * .012f, 1.25f, 2.5f);
            }
        }

        void DartInput(SportTable table, Keyboard k, Mouse m)
        {
            if (table.Phase is not (SportTable.Sweep.Across or SportTable.Sweep.Down)) return;
            HoverPrompt = table.Phase == SportTable.Sweep.Across
                ? "[Sol Tık] ya da [Space]: sağa sola kayan çubuğu durdur   •   [Shift] Yakınlaş"
                : "[Sol Tık] ya da [Space]: yukarı aşağı kayan çubuğu durdur, ok atılır";
            bool click = m.leftButton.wasPressedThisFrame && !(app.CursorFree && app.OverHelpers(m.position.ReadValue()));
            if (click || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) table.StopBar();
        }

        void PoolInput(Snapshot v, SportTable table, Keyboard k, Mouse m)
        {
            if (!table.Aiming) { pulling = false; table.Pull = 0; }
            if (k.spaceKey.wasPressedThisFrame && !table.Placing && !pulling) SetTopDown(!TopDown);
            if (!table.Aiming)
            {
                if (table.Rolling) HoverPrompt = TopDown ? "[Space] Masaya dön" : null;
                return;
            }
            var cursor = m.position.ReadValue();
            bool over = app.CursorFree && app.OverHelpers(cursor);
            if (k.fKey.wasPressedThisFrame && table.Info.inHand && !pulling)
            {
                table.Placing = !table.Placing;
                table.Hover(table.CueSpot);
                return;
            }
            if (table.Placing)
            {
                var p = table.OnCloth(app.MainCamera.ScreenPointToRay(cursor));
                if (p.HasValue) table.Hover(p.Value);
                HoverPrompt = !table.PlaceFits ? "Orası dolu: beyaz topu boş bir yere koy"
                    : table.Info.breaking ? "[Sol Tık] Beyazı koy (çizginin gerisi)   •   [F] Vazgeç" : "[Sol Tık] Beyaz topu buraya koy";
                if (m.leftButton.wasPressedThisFrame && !over && p.HasValue && !table.Drop()) app.Toast("Oraya konmaz.");
                return;
            }

            // Falso: WASD vurulacak noktayı topun üstünde gezdirir.
            float step = Time.unscaledDeltaTime * 1.3f;
            var spin = new Vector2(table.Side, table.Top);
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) spin.x -= step;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) spin.x += step;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) spin.y -= step;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) spin.y += step;
            if (k.cKey.wasPressedThisFrame) spin = default;
            spin = Vector2.ClampMagnitude(spin, 1);
            table.Side = spin.x;
            table.Top = spin.y;

            if (pulling && m.rightButton.wasPressedThisFrame) { pulling = false; table.Pull = 0; }
            var move = m.delta.ReadValue();
            bool fine = k.shiftKey.isPressed;
            if (TopDown)
            {
                var p = table.OnCloth(app.MainCamera.ScreenPointToRay(cursor));
                var d = new Vector2(Mathf.Cos(table.Aim * Mathf.Deg2Rad), Mathf.Sin(table.Aim * Mathf.Deg2Rad));
                if (!pulling)
                {
                    if (p.HasValue && (p.Value - table.CueSpot).sqrMagnitude > .0016f)
                        table.Aim = Mathf.Atan2(p.Value.y - table.CueSpot.y, p.Value.x - table.CueSpot.x) * Mathf.Rad2Deg;
                    if (m.leftButton.wasPressedThisFrame && !over && p.HasValue) { pulling = true; pullFrom = p.Value; peakPull = 0; }
                }
                else if (p.HasValue) table.Pull = Mathf.Clamp01(-Vector2.Dot(p.Value - pullFrom, d) / .55f);
            }
            else if (!app.CursorFree)
            {
                if (!pulling)
                {
                    table.Aim -= move.x * app.settings.sensitivity * (fine ? .07f : .42f);
                    table.Tilt = Mathf.Clamp01(table.Tilt - move.y * app.settings.sensitivity * .010f);
                    if (m.leftButton.wasPressedThisFrame) { pulling = true; peakPull = 0; }
                }
                else
                {
                    if (move.y / Mathf.Max(Time.unscaledDeltaTime, .001f) > PushSpeed && peakPull > .08f)
                    {
                        // Hızla ileri itti: en geri çektiği güçle vurur.
                        pulling = false;
                        table.Strike(peakPull);
                        return;
                    }
                    table.Pull = Mathf.Clamp01(table.Pull - move.y * app.settings.sensitivity * .022f);
                }
            }
            peakPull = Mathf.Max(table.Pull, peakPull - Time.unscaledDeltaTime * .8f);
            if (pulling && !m.leftButton.isPressed)
            {
                pulling = false;
                if (table.Pull < .03f) table.Pull = 0;
                else { table.Strike(table.Pull); return; }
            }
            HoverPrompt = pulling
                ? table.Pull < .03f ? "Fareyi geri çek: güç dolar   •   [Sağ Tık] Vazgeç" : $"Güç %{Mathf.RoundToInt(table.Pull * 100)}: bırakınca vurur   •   [Sağ Tık] Vazgeç"
                : TopDown ? "Fareyle nişan al   •   Sol tuşu basılı tutup geri çek, bırak   •   [WASD] Falso   •   [Space] Masaya dön"
                : "Fare: nişan (Shift ince)   •   Sol tuş: geri çek, bırak   •   [WASD] Falso   •   [Space] Yukarıdan" +
                  (table.Info.inHand ? "   •   [F] Beyazı taşı" : "");
        }
    }
}
