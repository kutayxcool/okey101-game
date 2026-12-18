using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal sealed class Tea
    {
        public readonly Transform Glass;
        public static readonly Vector3 Rest = new(-.77f, .817f, -1.66f);

        public Tea(Transform seat)
        {
            var stand = Root(seat, "Sehpa", Rest);
            Disc(stand, new(0, -.06f, 0), .51f, .053f, 0x974823);
            Disc(stand, new(0, -.44f, 0), .096f, .72f, 0x5c341c);
            Disc(stand, new(0, -.78f, 0), .37f, .058f, 0x5c341c);
            Disc(stand, new(0, -.023f, 0), .192f, .022f, 0xffeed8);
            Disc(stand, new(0, -.011f, 0), .166f, .006f, 0xb42c19);
            Disc(stand, new(0, -.006f, 0), .144f, .008f, 0xffeed8);
            Box(stand, new(.105f, .002f, 0), new(.02f, .012f, .15f), 0xbcb9a7);
            Glass = Root(seat, "Çay", Rest);
            Disc(Glass, new(0, .006f, 0), .089f, .012f, 0xf3dbbe);
            for (int i = 0; i < 13; i++)
            {
                float d = .072f + .028f * Mathf.Pow(Mathf.Cos((i - 1) * .27f), 2);
                Disc(Glass, new(0, .018f + .01f * i, 0), d, .0102f, i == 12 ? 0xffdfba : 0x9c2606);
                Ball(Glass, new(0, .018f + .01f * i, -.49f * d), new(.007f, .012f, .004f), 0xffc78d);
            }
            Disc(Glass, new(0, .144f, 0), .088f, .003f, 0x591709);
            Disc(stand, new(-.153f, -.016f, .066f), .135f, .036f, 0xbbb4a8);
            Disc(stand, new(-.153f, .003f, .066f), .105f, .004f, 0x615958);
        }
    }
}
