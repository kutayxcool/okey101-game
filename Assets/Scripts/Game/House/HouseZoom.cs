using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    // Evde de masadaki gibi Shift basılıyken yakınlaşır. Yürürken (WASD) Shift koşmaktır, o zaman yakınlaşmaz.
    internal sealed class HouseZoom : MonoBehaviour
    {
        Camera view;
        float baseFov;
        internal static float Seat; // kumar makinesinin başında oturanın açısı; 0 ise evdeki açı

        public void Setup(Camera camera, float fov) { view = camera; baseFov = fov; Seat = 0; }

        void LateUpdate()
        {
            if (!view || CityScope.Looking || HouseMode.Walker && !HouseMode.Walker.enabled) return; // ekran görüntüsü çekimi kendi açısını kurar
            var k = Keyboard.current;
            bool walking = k != null && (k.wKey.isPressed || k.aKey.isPressed || k.sKey.isPressed || k.dKey.isPressed);
            bool zoom = !HouseHud.Paused && k != null && k.shiftKey.isPressed && !walking;
            float rest = Seat > 0 ? Seat : baseFov, target = zoom ? Mathf.Clamp(rest * .46f, 26f, 38f) : rest;
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, target, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }
    }
}
