using System;

namespace Okey.Game
{
    internal static class GrowMath
    {
        static float Unit(float x) => Math.Max(0, Math.Min(1, x));
        internal static float Tilt(float down) => Unit(down / .18f);
        internal static float Accuracy(float distance) => Unit(1 - distance / .065f);
        internal static float Pull(float delta, float length) => length > 0 ? Unit(delta / length) : 0;

        // İşaretli tur farkı, açı sınırını geçerken de en kısa yolu izler.
        internal static float Turn(float x, float y, float u, float v)
            => (float)(Math.Atan2(x*v-y*u, x*u+y*v) / (2*Math.PI));
        internal static float Speed(float turns, float seconds)
            => seconds > 0 ? Math.Abs(turns) / seconds : 0;
        internal static float Circle(float radius, float ideal, float drift, float arc)
            => ideal <= 0 || arc <= 0 ? 0 :
                Unit(1-Math.Abs(radius-ideal)/ideal) * Unit(1-drift/arc);
    }
}
