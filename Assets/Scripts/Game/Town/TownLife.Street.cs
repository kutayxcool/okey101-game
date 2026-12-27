using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Ortak dünyanın sokağı: yolu dolaşan arabaları kurucu yürütür, ötekiler ona uyar. Yayaları herkes kendi çevresinde yürütür ve
    // yakındaki arkadaşına gösterir; böylece yan yana duran iki oyuncu aynı insanları görür.
    internal sealed partial class TownLife
    {
        const float Together = 130, Beside = 45;
        float streetAt;
        int beat;

        void StreetTick(float now)
        {
            if (now < streetAt || CareerMode.AtTable) return;
            streetAt = now + .15f;
            beat++;
            if (room != null && beat % 3 == 0 && CityTraffic.Current && CityTraffic.Current.Open) room.Guests(CityTraffic.Current.Pack(), -1, true);
            if (!CityCrowd.Current) return;
            bool close = false;
            foreach (int m in Friends) close |= Person(m) is { } a && a.Pose.With(self) && (a.Pose.At - self.At).sqrMagnitude < Together * Together;
            if (!close) return;
            var bytes = CityCrowd.Current.Pack((byte)Me);
            if (room != null) room.Guests(bytes, -1, true); else wire.Send(0, bytes, true);
        }

        void Street(byte[] bytes)
        {
            if (!World || !CareerMode.Active) return;
            if ((TownTag)bytes[0] == TownTag.Cars) { if (CityTraffic.Current) CityTraffic.Current.Follow(bytes); }
            else if (CityCrowd.Current) CityCrowd.Current.Follow(bytes);
        }

        /// <summary>Kavga iletisi: arkadaşta kurucuya, kurucuda herkese gider.</summary>
        internal void Fighting(byte[] bytes, bool quick) { if (room != null) room.Guests(bytes, -1, quick); else wire.Send(0, bytes, quick); }

        void StreetOver() { if (CityCrowd.Current) CityCrowd.Current.Alone(); }

        /// <summary>Bir arkadaş bu noktanın yakınında mı: oradaki yaya biz uzaktayken de gözünün önünde kaybolmaz.</summary>
        internal bool Watched(Vector3 world)
        {
            if (!World || !HouseMode.Root) return false;
            var at = HouseMode.Root.InverseTransformPoint(world);
            foreach (int m in Friends) if (Person(m) is { } a && a.Pose.With(self) && (a.Pose.At - at).sqrMagnitude < Beside * Beside) return true;
            return false;
        }
    }
}
