using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Eve misafirlik: arkadaşın evine gidilince ev onun eşyasıyla, döşemesiyle ve kupalarıyla görünür.
    internal sealed partial class TownLife
    {
        /// <summary>Misafir olunan evin sahibi, yoksa −1.</summary>
        internal int Visiting { get; private set; } = -1;
        int asked = -1;

        /// <summary>Bulunulan evin sahibi; evin dışında −1.</summary>
        internal int FlatNow => S.Place == CareerPlace.Home && CareerRunner.InFlat ? World ? 0 : Visiting >= 0 ? Visiting : Me : -1;

        internal void Visit(int m)
        {
            if (World) { GoNear(m); return; }
            if (!Here(m) || Lost || Visiting == m) return;
            asked = m;
            Send(TownTag.AskHome, new TownHome { owner = m });
        }

        // Evin görünüşü için gereken kadarı gider; para ve kayıt gitmez.
        void HomeAsked(int to)
        {
            if (S == null) return;
            var card = new CareerData { money = 0, goods = new List<int>(S.Data.goods), home = S.Data.home, badges = S.Data.badges, day = S.Data.day, fame = S.Data.fame, city = S.Data.city };
            Send(TownTag.GiveHome, new TownHome { to = to, data = JsonUtility.ToJson(card) });
            Ui?.Toast($"{NameOf(to)} evine geliyor.");
        }

        void HomeCame(TownHome h)
        {
            if (h.owner != asked || !Runner || Runner.Busy || CareerMode.AtTable) return;
            asked = -1;
            CareerData data;
            try { data = JsonUtility.FromJson<CareerData>(h.data); }
            catch (System.ArgumentException) { return; }
            if (data == null) return;
            int owner = h.owner;
            Runner.Visit(NameOf(owner), () =>
            {
                Visiting = owner;
                CareerMode.HomeState = new CareerState(data);
                Runner.Home.Refresh(true);
                Debug.Log($"OKEY mahalle misafir {NameOf(owner)}");
            });
        }

        /// <summary>Kendi evimize dönülür: eşyalar yerine gelir.</summary>
        internal void VisitOver()
        {
            if (Visiting < 0) return;
            Visiting = -1;
            CareerMode.HomeState = null;
            if (Runner) Runner.Home.Refresh(true);
        }
    }
}
