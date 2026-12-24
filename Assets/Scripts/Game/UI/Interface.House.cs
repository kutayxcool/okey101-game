using UnityEngine;

namespace Okey.Game
{
    public sealed partial class Interface
    {
        internal Transform OverlayCanvas => canvas;
        internal Font UiFont => font;

        /// <summary>Eve girilir. city: kariyerde sokağın güney ve batı ucu RichCity'ye açılır, yoksa yalnız kendi sokağımız gezilir.</summary>
        public void EnterHouse(bool city = false)
        {
            if (HouseMode.Active) return;
            Clear();
            if (preview) preview.gameObject.SetActive(false);
            if (cameraDrift) cameraDrift.Active = false;
            app.MenuMusic?.SetMenuActive(false);
            HouseMode.Enter(this, city);
        }

        public void LeaveHouse()
        {
            if (TownLife.Current) TownLife.Current.Close();
            CareerMode.End();
            HouseMode.Exit();
            RebuildMenuPreview();
            Menu();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
