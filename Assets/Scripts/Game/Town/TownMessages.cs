using System;
using System.Text;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Ortak mahallenin iletileri. İlk bayt türdür; konum ve ses ikili, ötekiler json gider.
    internal enum TownTag : byte
    {
        Hello, Welcome, Refused, Roster, Clock, Morning, Pose, Poses, Sleep, Seat, Money, Mail,
        Bid, Bids, Answer, BidDone, CancelBid, Table, Tables, AskHome, GiveHome, Shop, Shops, DropShops, Say, Voice, Look
    }

    [Serializable] internal sealed class TownHello { public string key, name; public int avatar, look, version; }
    [Serializable] internal sealed class TownWelcome { public int me, day; public string id; public float minute; }
    [Serializable] internal sealed class TownText { public string text; public int from, number; }
    [Serializable] internal sealed class TownFlag { public bool on; }
    [Serializable] internal sealed class TownFolk { public string name; public int avatar, look; public bool here, asleep, seated; }
    [Serializable] internal sealed class TownRoster { public TownFolk[] folk = new TownFolk[0]; }
    [Serializable] internal sealed class TownClock { public int day; public float minute; }
    [Serializable] internal sealed class TownPay { public int to, kind; public long amount; public string note; }
    [Serializable] internal sealed class TownPost { public TownMail[] mail = new TownMail[0]; }
    [Serializable] internal sealed class TownBid { public int id, founder, venue, shop, title; public bool sale; public long price, cut; public int[] partners = new int[0]; public bool[] paid = new bool[0]; public string name; }
    [Serializable] internal sealed class TownBids { public TownBid[] bids = new TownBid[0]; }
    [Serializable] internal sealed class TownAnswer { public int id; public bool yes; public long amount; }
    /// <summary>Arkadaşın açtığı masa: yeri, oyunu ve oraya nasıl bağlanılacağı.</summary>
    [Serializable]
    internal sealed class TownTable
    {
        public int owner, place, venue, game, stake, variant, seated, seats, port;
        public bool open, started;
        public Vector3 at;
        public float yaw;
        public string address = "", code = "";
        /// <summary>Evdeki masa: evin sahibi (üye sırası), başka yerde -1.</summary>
        public int flat = -1;
    }
    [Serializable] internal sealed class TownTables { public TownTable[] tables = new TownTable[0]; }
    [Serializable] internal sealed class TownHome { public int owner, to; public string data; }
    [Serializable] internal sealed class TownShops { public TownShop[] shops = new TownShop[0]; }

    internal static class TownMsg
    {
        internal const int Version = 1;

        internal static byte[] Pack(TownTag tag, object body = null)
        {
            string json = body == null ? "" : JsonUtility.ToJson(body);
            var bytes = new byte[1 + Encoding.UTF8.GetByteCount(json)];
            bytes[0] = (byte)tag;
            Encoding.UTF8.GetBytes(json, 0, json.Length, bytes, 1);
            return bytes;
        }

        internal static T Read<T>(byte[] bytes) where T : class, new()
        {
            try { return (bytes.Length > 1 ? JsonUtility.FromJson<T>(Encoding.UTF8.GetString(bytes, 1, bytes.Length - 1)) : null) ?? new T(); }
            catch (ArgumentException) { return new T(); }
        }
    }

    /// <summary>Bir arkadaşın o anki yeri ve duruşu, 14 bayt.</summary>
    internal struct TownPose
    {
        internal const int Size = 14;
        internal const byte Sitting = 1, Lying = 2, Talking = 4, Table = 8, Phone = 16;
        public byte Member, Place, Flat, Flags;   // Flat: evin içindeyse sahibinin sırası + 1
        public Vector3 At;                        // ayağın yeri, ev kökünün uzayında
        public float Yaw, Pitch;

        internal bool Has(byte flag) => (Flags & flag) != 0;

        static void Put(byte[] b, int i, float metres)
        {
            short v = (short)Mathf.Clamp(Mathf.RoundToInt(metres * 100), short.MinValue, short.MaxValue);
            b[i] = (byte)v;
            b[i + 1] = (byte)(v >> 8);
        }
        static float Get(byte[] b, int i) => (short)(b[i] | b[i + 1] << 8) / 100f;

        internal void Write(byte[] b, int i)
        {
            (b[i], b[i + 1], b[i + 2], b[i + 3]) = (Member, Place, Flat, Flags);
            Put(b, i + 4, At.x);
            Put(b, i + 6, At.y);
            Put(b, i + 8, At.z);
            Put(b, i + 10, Mathf.DeltaAngle(0, Yaw));
            Put(b, i + 12, Mathf.DeltaAngle(0, Pitch));
        }

        internal static TownPose Read(byte[] b, int i) => new()
        {
            Member = b[i], Place = b[i + 1], Flat = b[i + 2], Flags = b[i + 3],
            At = new Vector3(Get(b, i + 4), Get(b, i + 6), Get(b, i + 8)), Yaw = Get(b, i + 10), Pitch = Get(b, i + 12)
        };

        /// <summary>İkisi birbirini görebilir mi: aynı semtte, evdelerse aynı evde.</summary>
        internal bool With(TownPose o) => Place == o.Place && Flat == o.Flat;
    }
}
