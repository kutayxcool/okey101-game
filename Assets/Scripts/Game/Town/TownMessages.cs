using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Ortak mahallenin iletileri. İlk bayt türdür; konum ve ses ikili, ötekiler json gider.
    internal enum TownTag : byte
    {
        Hello, Welcome, Refused, Roster, Clock, Morning, Pose, Poses, Sleep, Seat, Money, Mail,
        Bid, Bids, Answer, BidDone, CancelBid, Table, Tables, AskHome, GiveHome, Shop, Shops, DropShops, Say, Voice, Look,
        // Ortak dünya: bütün hâli, değişen satırlar, alındı haberi, karşılaştırma, tam alan, ortak mesaj, dükkân haberi, arabalar, yayalar.
        World, Ops, Ack, Check, AskWhole, Whole, Shout, News, Cars, Folks,
        Fight // sokak kavgası: hamle, vuruş, can
    }

    [Serializable] internal sealed class TownHello { public string key, name; public int avatar, look, version; public RideLook[] rides; }
    [Serializable] internal sealed class TownWelcome { public bool world; public int me, day; public string id; public float minute; }
    [Serializable] internal sealed class TownText { public string text; public int from, number; }
    [Serializable] internal sealed class TownShout { public string from, text; }
    [Serializable] internal sealed class TownNews { public int kind, what, amount; public string text; }
    [Serializable] internal sealed class TownFlag { public bool on; }
    [Serializable] internal sealed class TownFolk { public string name; public int avatar, look; public bool here, asleep, seated; public RideLook[] rides; }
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
        internal const int Version = 5; // 2: meydan mahallenin yanına taşındı, motordaki arkadaş görünür; 3: on araç, model ayrı yazılır; 4: tek ortak dünya; 5: kavga

        internal static byte[] Pack(TownTag tag, object body = null)
        {
            string json = body == null ? "" : JsonUtility.ToJson(body);
            var bytes = new byte[1 + Encoding.UTF8.GetByteCount(json)];
            bytes[0] = (byte)tag;
            Encoding.UTF8.GetBytes(json, 0, json.Length, bytes, 1);
            return bytes;
        }

        // Eşitleme satırları: tür, alan, sıkıştırıldı mı, sonra yazı. Uzun olan sıkışır, bütün dünya on kat küçülür.
        internal static byte[] Lines(TownTag tag, int part, IEnumerable<string> lines)
        {
            var text = Encoding.UTF8.GetBytes(string.Join("\n", lines));
            bool tight = text.Length > 700;
            if (tight)
            {
                using var to = new MemoryStream();
                using (var zip = new GZipStream(to, System.IO.Compression.CompressionLevel.Fastest, true)) zip.Write(text, 0, text.Length);
                text = to.ToArray();
            }
            var bytes = new byte[text.Length + 3];
            (bytes[0], bytes[1], bytes[2]) = ((byte)tag, (byte)part, (byte)(tight ? 1 : 0));
            Buffer.BlockCopy(text, 0, bytes, 3, text.Length);
            return bytes;
        }

        const int MostText = 16000000;
        internal static string[] Lines(byte[] bytes)
        {
            if (bytes.Length <= 3) return Array.Empty<string>();
            if (bytes[2] == 0) return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3).Split('\n');
            try
            {
                using var zip = new GZipStream(new MemoryStream(bytes, 3, bytes.Length - 3), CompressionMode.Decompress);
                using var to = new MemoryStream();
                var some = new byte[16384];
                for (int n; (n = zip.Read(some, 0, some.Length)) > 0 && to.Length < MostText;) to.Write(some, 0, n);
                return Encoding.UTF8.GetString(to.GetBuffer(), 0, (int)to.Length).Split('\n');
            }
            catch (InvalidDataException) { return Array.Empty<string>(); }
        }

        internal static T Read<T>(byte[] bytes) where T : class, new()
        {
            try { return (bytes.Length > 1 ? JsonUtility.FromJson<T>(Encoding.UTF8.GetString(bytes, 1, bytes.Length - 1)) : null) ?? new T(); }
            catch (ArgumentException) { return new T(); }
        }
    }

    /// <summary>Bir arkadaşın o anki yeri ve duruşu, 16 bayt.</summary>
    internal struct TownPose
    {
        internal const int Size = 16;
        internal const byte Sitting = 1, Lying = 2, Talking = 4, Table = 8, Phone = 16, Riding = 32, Lift = 64;
        public byte Member, Place, Flat, Flags;   // Flat: evin içindeyse sahibinin sırası + 1; yolcuda sürenin sırası + 1
        public byte Mount;                        // sürdüğü aracın modeli, yolcuda koltuğu; Flat ile aynı baytta gider
        public Vector3 At;                        // ayağın yeri, ev kökünün uzayında
        public float Yaw, Pitch;

        internal bool Has(byte flag) => (Flags & flag) != 0;
        /// <summary>Yolcuysa sürenin sırası; değilse −1.</summary>
        internal int Driver => Has(Lift) ? Flat - 1 : -1;
        int House => Has(Lift) ? 0 : Flat;
        internal int Ride => Has(Riding) ? Mathf.Min(Mount, CareerState.RideModels.Length - 1) : -1;

        static void Put(byte[] b, int i, float metres)
        {
            short v = (short)Mathf.Clamp(Mathf.RoundToInt(metres * 100), short.MinValue, short.MaxValue);
            b[i] = (byte)v;
            b[i + 1] = (byte)(v >> 8);
        }
        static float Get(byte[] b, int i) => (short)(b[i] | b[i + 1] << 8) / 100f;

        // Yatay konum üç bayttır: semtler birbirinden kilometrelerce uzakta kurulu, iki bayt 327 metrede biter.
        static void PutFar(byte[] b, int i, float metres)
        {
            int v = Mathf.Clamp(Mathf.RoundToInt(metres * 100), -0x7fffff, 0x7fffff);
            (b[i], b[i + 1], b[i + 2]) = ((byte)v, (byte)(v >> 8), (byte)(v >> 16));
        }
        static float GetFar(byte[] b, int i) => ((b[i] | b[i + 1] << 8 | b[i + 2] << 16) << 8 >> 8) / 100f;

        internal void Write(byte[] b, int i)
        {
            (b[i], b[i + 1], b[i + 2], b[i + 3]) = (Member, Place, (byte)(Flat & 15 | Mount << 4), Flags);
            PutFar(b, i + 4, At.x);
            Put(b, i + 7, At.y);
            PutFar(b, i + 9, At.z);
            Put(b, i + 12, Mathf.DeltaAngle(0, Yaw));
            Put(b, i + 14, Mathf.DeltaAngle(0, Pitch));
        }

        internal static TownPose Read(byte[] b, int i) => new()
        {
            Member = b[i], Place = b[i + 1], Flat = (byte)(b[i + 2] & 15), Mount = (byte)(b[i + 2] >> 4), Flags = b[i + 3],
            At = new Vector3(GetFar(b, i + 4), Get(b, i + 7), GetFar(b, i + 9)), Yaw = Get(b, i + 12), Pitch = Get(b, i + 14)
        };

        /// <summary>İkisi birbirini görebilir mi: aynı semtte ya da birbirine bağlı sokaklarda, evdelerse aynı evde.</summary>
        internal bool With(TownPose o) => House == o.House && (Place == o.Place || RichCity.Joined((CareerPlace)Place) && RichCity.Joined((CareerPlace)o.Place));
    }
}
