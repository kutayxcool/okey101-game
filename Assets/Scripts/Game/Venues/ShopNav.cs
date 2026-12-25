using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Dükkânda ve önündeki kaldırımda yürünen yerler.
    internal sealed class ShopNav : GridNav
    {
        readonly OwnShop shop;
        internal ShopNav(OwnShop s) : base(-11.5f, -12, 92, 84, OwnShop.Upper) => shop = s;

        internal Vector3 StairFoot => new(shop.R - .65f, 0, -1.95f);
        internal Vector3 StairHead => new(shop.R - .65f, OwnShop.Upper, shop.Cafe ? -8.92f : -8.7f);

        internal void Rebuild() => Scan(shop.Bodies);

        protected override List<Vector3> Stairs(Vector3 a, Vector3 b)
        {
            Vector3 foot = StairFoot, head = StairHead;
            var way = new List<Vector3> { foot, new(foot.x, 0, -2.3f), new(head.x, head.y, DecorPlan.HallEnd), head };
            if (a.y > b.y) way.Reverse();
            return way;
        }

        protected override bool Open(int level, float x, float z)
        {
            float l = shop.L, s = shop.S, r = shop.R;
            if (shop.Cafe) return Cafe(level, x, z);
            if (level == 1)
            {
                if (!shop.Upstairs || x < s + .28f || x > r - .28f || z < OwnShop.Back + .38f || z > -.55f) return false;
                return !(x > r - DecorPlan.StairWide - .32f && z > DecorPlan.HallEnd - .05f && z < -1.95f);
            }
            if (z > .12f) return z < 1.75f;
            if (z > -.6f) return Mathf.Abs(x - shop.DoorX) < .45f;
            if (x < l + .28f || x > r - .28f || z < -10.85f) return false;
            if (x < s + .28f && z < DecorPlan.HallEnd + .28f) return false;
            if (z < OwnShop.BarFront + .24f && z > OwnShop.BarBack - .2f && x < r - 1.28f) return false;
            return !(x > r - DecorPlan.StairWide - .24f && z > -7.32f && z < -2.12f);
        }

        // Kahvehane: salon, bahçe, meydanın önü ve teras.
        bool Cafe(int level, float x, float z)
        {
            float s = shop.S, r = shop.R;
            if (level == 1)
            {
                if (!shop.Terrace || x < -6.95f || x > 7.0f || z < -11.2f || z > -.75f) return false;
                if (x < 5.0f || z > -1.85f || z < -9.95f) return true;
                if (x < 5.35f) return z is > -9.25f and < -8.55f;     // merdiven evinin kapısı
                return x < r - .2f && z is > -9.45f and < -8.35f;
            }
            if (z > .12f)
            {
                if (z > 8.95f) return false;
                if (!shop.Garden || z < 1.0f) return true;
                if (z is > 6.05f and < 7.05f && x is > -7.3f and < 7.5f) return Mathf.Abs(x - shop.DoorX) < .55f;
                return !(z < 7.05f && (x is > -7.3f and < -6.3f || x is > 6.5f and < 7.5f));
            }
            if (z > -.6f) return Mathf.Abs(x - shop.DoorX) < .45f;
            if (x < s + .28f || x > r - .28f || z < -10.72f) return false;
            if (x < s + .75f && z is < -5.95f and > -8.05f) return false; // kitaplık
            if (z < OwnShop.BarFront + .24f && z > OwnShop.BarBack - .2f && x < r - 1.28f) return false;
            if (x > 3.8f && x < 6 && z < -10.35f) return false;           // fırının önü
            return !(x > r - DecorPlan.StairWide - .24f && z > -7.32f && z < -2.12f);
        }
    }
}
