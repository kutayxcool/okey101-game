using System;
using Okey.Core.Mobile;
using UnityEngine;

namespace Okey.Game
{
    public sealed partial class Interface
    {
        const string MobileKey = "okey_mobil_v1";
        BigScreen mobile;
        WalletData mobileData;

        /// <summary>Ana menüden mobil oyunlar: kariyerin dışında, oyuncunun kendi kasasıyla büyük ekranda oynanır.</summary>
        internal void MobileGames()
        {
            if (mobile) return;
            Clear();
            app.MenuMusic?.SetMenuActive(false);
            if (cameraDrift) cameraDrift.Active = false;
            mobileData ??= LoadMobile();
            var wallet = new MobileWallet(mobileData, () => app.Stats.CurrentBalance, d => app.Stats.SetBalance(app.Stats.CurrentBalance + d));
            wallet.NewDay((int)(DateTime.Today - new DateTime(2020, 1, 1)).TotalDays);
            mobile = BigScreen.Open(wallet, null, LeaveMobile, SaveMobile);
            mobile.OwnKeys = true;
        }

        internal BigScreen Mobile => mobile;

        void LeaveMobile()
        {
            if (!mobile) return;
            mobile.Close();
            mobile = null;
            if (cameraDrift) cameraDrift.Active = true;
            Menu();
        }

        static WalletData LoadMobile()
        {
            try { return JsonUtility.FromJson<WalletData>(PlayerPrefs.GetString(MobileKey, "{}")) ?? new WalletData(); }
            catch (ArgumentException) { return new WalletData(); }
        }

        void SaveMobile()
        {
            if (Application.isBatchMode || MobileShots.Running || mobileData == null) return;
            PlayerPrefs.SetString(MobileKey, JsonUtility.ToJson(mobileData));
        }
    }
}
