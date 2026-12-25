using UnityEngine;
using System.Collections.Generic;

namespace Okey.Game
{
    internal struct HouseSpot
    {
        public string Prompt, Leave;  // Leave: kalkma tuşunun yazısı, boşsa "Kalk"
        public Transform Target;
        public Vector3 EyePos, EyeEuler;
        public CasinoMachine Machine; // kumar makinesinin taburesi: tuşlar makineye gider
    }

    internal sealed class HouseLayout
    {
        public Vector3 Spawn = new(-1.9f, .01f, -.4f);
        public float SpawnYaw = 239;
        public readonly List<(string name, Vector3 pos, Vector3 euler)> Shots = new()
        {
            ("salon_tv", new(-.48f,1.6f,-1.14f), new(12,255,0)),
            ("salon_genel", new(.84f,1.6f,-3.94f), new(14,286,0)),
            ("salon_oturma", default, default),
            ("mutfak", new(1.55f,1.6f,-.55f), new(13,116,0)),
            ("yatak_odasi", new(-.29f,1.6f,1.78f), new(16,312,0)),
            ("ikinci_oda", new(1.61f,1.6f,1.77f), new(13,60,0)),
            ("koridor", new(-5.67f,1.6f,.9f), new(7,90,0)),
            ("kat_plani", new(0,14,0), new(90,0,0))
        };
        public readonly List<HouseSpot> Seats = new(), Beds = new();
        public Transform FridgeDoor, TvBody, TvScreen, CeilingRoot;
        public Light FridgeLight;
        public Transform Tap; // mutfak musluğu
        public Vector2 TvScreenSize;
        public readonly List<Transform> FridgeBeers = new(), CabinetDoors = new(),
            Drawers = new(), RoomDoors = new();
        public readonly List<float> CabinetOpenAngles = new(), RoomDoorOpenAngles = new();
        public readonly List<Vector3> DrawerOpenOffsets = new();
        public readonly List<Transform> SwingDoors = new(); // çift kanatlı kapı kasaları ("Sol menteşe", "Sağ menteşe")
        public Transform Remote, SeedBowl, SnackBox;
        // Kariyer modu: kıraathanedeki masalar (Kiraathane.Tables sırasıyla), masaya yer açarken kalkan ıvır zıvır,
        // gün ışığıyla değişen ışıklar.
        public readonly List<Transform> TeaTables = new(), TeaClutter = new();
        public TeaMan TeaMan;
        public readonly List<Light> SkyLights = new();
        public Transform StreetLamps;
        public Light WindowLight;
        // Kariyerde satın alınan eşya evi değiştirir: (CareerGoods sırası, eşya evde mi). Kariyersiz evde hiçbiri çağrılmaz.
        public readonly List<(int id, System.Action<bool> set)> Goods = new();
        public readonly List<(Transform at, float width)> Windows = new();
        public readonly List<Transform> Bulbs = new();
        public readonly List<Renderer> Grounds = new(); // evin döşemesi: oyuncu başka zemin seçince gizlenir

        /// <summary>Eşya alınınca kalkan eski parça.</summary>
        public Transform Worn(int id, Transform part)
        {
            Goods.Add((id, own => { if (part) part.gameObject.SetActive(!own); }));
            return part;
        }

        /// <summary>Eşya alınınca görünen yeni parça.</summary>
        public Transform Fresh(int id, Transform part)
        {
            part.gameObject.SetActive(false);
            Goods.Add((id, own => { if (part) part.gameObject.SetActive(own); }));
            return part;
        }
        // Kendi sözü olan kapılar: (açarken, kapatırken).
        public readonly Dictionary<Transform, (string open, string close)> DoorPrompts = new();
    }
}
