using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>
    /// Mahallenin kurucudaki yüzü: üyeleri tanır, saati yürütür, para ve ortaklık işlerini kurala bağlar, konumları dağıtır.
    /// Kurucunun kendi oyunu da buraya ileti yollar; ona özel bir yol yoktur.
    /// </summary>
    internal sealed class TownRoom
    {
        const string SaveKey = "okey_mahalle_v1";
        const int VoiceReach = 22;

        internal readonly Town Town;
        readonly TownWire wire;
        readonly Action<byte[]> local;
        readonly Dictionary<int, int> members = new();        // hat → üye
        readonly Dictionary<int, TownPose> poses = new();
        readonly Dictionary<int, TownTable> tables = new();
        int founder = -1;
        float clockAt, poseAt, saveAt;
        readonly bool keep;
        readonly string key;
        /// <summary>Kurucunun kariyeri ortak dünya olarak açık.</summary>
        internal bool World;
        /// <summary>Ortak dünyada: yeni gelene dünyanın hâli gider, arkadaşların değişiklikleri işlenir.</summary>
        internal Action<int> Newcomer;
        internal Action<int, byte[]> FromFriend;

        /// <param name="local">Kurucunun kendi oyununa giden iletiler.</param>
        internal TownRoom(TownWire wire, TownData data, Action<byte[]> local, bool keep, string key = SaveKey)
        {
            (this.wire, this.local, this.keep, this.key) = (wire, local, keep, key);
            Town = new Town(data);
            wire.Gone += peer => { if (members.Remove(peer, out int m)) Left(m); };
            wire.Got += (peer, bytes) => Handle(peer, bytes);
        }

        // ---------- Kayıt ----------

        internal static TownData Saved(string key = SaveKey)
        {
            string json = PlayerPrefs.GetString(key, "");
            if (json.Length == 0) return null;
            try { return JsonUtility.FromJson<TownData>(json); }
            catch (ArgumentException) { return null; }
        }

        internal void Save()
        {
            if (!keep) return;
            PlayerPrefs.SetString(key, JsonUtility.ToJson(Town.Data));
            PlayerPrefs.Save();
        }

        // ---------- Gönderme ----------

        int PeerOf(int member) { foreach (var (p, m) in members) if (m == member) return p; return -1; }

        internal void To(int member, byte[] bytes, bool quick = false)
        {
            if (member == founder) { local(bytes); return; }
            int peer = PeerOf(member);
            if (peer >= 0) wire.Send(peer, bytes, quick);
        }

        void All(byte[] bytes, int except = -1, bool quick = false)
        {
            if (founder >= 0 && founder != except) local(bytes);
            foreach (var (p, m) in members) if (m != except) wire.Send(p, bytes, quick);
        }

        /// <summary>Yalnız arkadaşlara; kurucunun kendi oyununa gitmez.</summary>
        internal void Guests(byte[] bytes, int except = -1, bool quick = false)
        {
            foreach (var (p, m) in members) if (m != except) wire.Send(p, bytes, quick);
        }

        void Roster() => All(TownMsg.Pack(TownTag.Roster, new TownRoster
        {
            folk = Town.Data.members.Select((x, i) => new TownFolk { name = x.name, avatar = x.avatar, look = x.look, here = Town.Here(i), asleep = Town.Asleep(i), seated = Town.Seated(i), rides = x.rides }).ToArray()
        }));

        void Clock() => All(TownMsg.Pack(TownTag.Clock, new TownClock { day = Town.Data.day, minute = Town.Data.minute }));
        void Bids() => All(TownMsg.Pack(TownTag.Bids, new TownBids { bids = Town.Offers.Select(Show).ToArray() }));
        void Tables() => All(TownMsg.Pack(TownTag.Tables, new TownTables { tables = tables.Values.ToArray() }));
        void Shops() => All(TownMsg.Pack(TownTag.Shops, new TownShops { shops = Town.Data.shops.ToArray() }));

        TownBid Show(TownOffer o) => new()
        {
            id = o.Id, founder = o.Founder, venue = o.Venue, shop = o.Shop, title = o.Title, sale = o.Sale, price = o.Price, cut = o.Cut,
            partners = o.Partners, paid = o.Paid, name = Town.NameOf(o.Founder)
        };

        // Yatan para, alıcı oyundaysa hemen gider.
        void Deliver()
        {
            for (int m = 0; m < Town.Data.members.Count; m++)
            {
                var mail = Town.Collect(m);
                if (mail.Count > 0) To(m, TownMsg.Pack(TownTag.Mail, new TownPost { mail = mail.ToArray() }));
            }
        }

        // ---------- Gelen ----------

        /// <summary>Kurucunun kendi iletileri −1. hattan gelir.</summary>
        internal void Handle(int peer, byte[] bytes)
        {
            if (bytes.Length == 0) return;
            var tag = (TownTag)bytes[0];
            if (tag == TownTag.Hello) { Enter(peer, TownMsg.Read<TownHello>(bytes)); return; }
            int m = peer < 0 ? founder : members.TryGetValue(peer, out int found) ? found : -1;
            if (m < 0) return;
            if (tag >= TownTag.World) { if (World && peer >= 0) FromFriend(m, bytes); return; }
            switch (tag)
            {
                case TownTag.Pose:
                    if (bytes.Length != 1 + TownPose.Size) return;
                    var pose = TownPose.Read(bytes, 1);
                    pose.Member = (byte)m;
                    poses[m] = pose;
                    break;
                case TownTag.Sleep: Town.Sleep(m, TownMsg.Read<TownFlag>(bytes).on); Roster(); break;
                case TownTag.Seat: Town.Sit(m, TownMsg.Read<TownFlag>(bytes).on); Roster(); break;
                case TownTag.Look:
                    var hello = TownMsg.Read<TownHello>(bytes);
                    (Town.Data.members[m].avatar, Town.Data.members[m].look) = (hello.avatar, hello.look);
                    Garage(m, hello);
                    Roster();
                    break;
                case TownTag.Money:
                    var pay = TownMsg.Read<TownPay>(bytes);
                    // Alıcısı kalmamış para gönderene geri döner.
                    if (!Town.Send(m, pay.to, pay.amount, (MailKind)Mathf.Clamp(pay.kind, 0, 3), pay.note)) Town.Refund(m, pay.amount, "alıcı bulunamadı");
                    Deliver();
                    Save();
                    break;
                case TownTag.Bid: Bid(m, TownMsg.Read<TownBid>(bytes)); break;
                case TownTag.Answer: Answer(m, TownMsg.Read<TownAnswer>(bytes)); break;
                case TownTag.CancelBid:
                    foreach (var o in Town.Offers.Where(o => o.Founder == m).ToArray()) Drop(o, $"{Town.NameOf(m)} vazgeçti");
                    break;
                case TownTag.Table:
                    var t = TownMsg.Read<TownTable>(bytes);
                    t.owner = m;
                    if (peer >= 0 && !wire.Online) t.address = wire.AddressOf(peer);
                    if (t.open) tables[m] = t; else tables.Remove(m);
                    Tables();
                    break;
                case TownTag.AskHome: To(TownMsg.Read<TownHome>(bytes).owner, TownMsg.Pack(TownTag.AskHome, new TownHome { to = m })); break;
                case TownTag.GiveHome:
                    var home = TownMsg.Read<TownHome>(bytes);
                    home.owner = m;
                    To(home.to, TownMsg.Pack(TownTag.GiveHome, home));
                    break;
                case TownTag.Shop:
                    var shop = TownMsg.Read<TownShop>(bytes);
                    shop.owner = m;
                    if (!Town.Publish(shop)) return;
                    Shops();
                    Save();
                    break;
                case TownTag.DropShops: Town.DropShops(m); Shops(); break;
                case TownTag.Say:
                    var say = TownMsg.Read<TownText>(bytes);
                    say.from = m;
                    All(TownMsg.Pack(TownTag.Say, say), m);
                    break;
                case TownTag.Voice: Voice(m, bytes); break;
            }
        }

        void Garage(int m, TownHello hello) =>
            Town.Data.members[m].rides = (hello.rides ?? System.Array.Empty<RideLook>()).Take(CareerState.RideModels.Length).Select(x => x.Clean()).ToArray();

        void Enter(int peer, TownHello hello)
        {
            if (hello.version != TownMsg.Version) { Refuse(peer, "Oyununuzun sürümleri farklı. İkiniz de güncelleyin."); return; }
            // Hattı kopan arkadaş eskisi zaman aşımına uğramadan dönerse yerini yenisi alır.
            int known = Town.Data.members.FindIndex(x => x.key == hello.key);
            if (known >= 0 && Town.Here(known) && known != founder && PeerOf(known) is var old && old >= 0) wire.Close(old);
            int m = Town.Join(hello.key, hello.name, hello.avatar, hello.look);
            if (m < 0) { Refuse(peer, Town.Present >= Town.Crew ? "Yer kalmadı, en çok dört kişi oynanır." : "Bu oyuncu zaten içeride."); return; }
            if (peer < 0) founder = m; else members[peer] = m;
            Garage(m, hello);
            Debug.Log($"OKEY mahalle giriş {Town.NameOf(m)} sıra={m} kişi={Town.Present}");
            To(m, TownMsg.Pack(TownTag.Welcome, new TownWelcome { world = World, me = m, id = Town.Data.id, day = Town.Data.day, minute = Town.Data.minute }));
            if (World && peer >= 0) Newcomer(m);
            Roster();
            Tables();
            Bids();
            To(m, TownMsg.Pack(TownTag.Shops, new TownShops { shops = Town.Data.shops.ToArray() }));
            Deliver();
            Save();
        }

        void Refuse(int peer, string why)
        {
            wire.Send(peer, TownMsg.Pack(TownTag.Refused, new TownText { text = why }));
            wire.Close(peer);
        }

        /// <summary>Kurucu mahalleyi kapatıyor: herkes kaydıyla ayrılır.</summary>
        internal void Farewell()
        {
            foreach (int peer in members.Keys.ToArray())
                wire.Send(peer, TownMsg.Pack(TownTag.Refused, new TownText
                {
                    text = World ? "Arkadaşın dünyasını kapattı. Cebin ve kartın duruyor, yeniden açınca kaldığın yerden girersin."
                        : "Kurucu mahalleyi kapattı. Kaydın duruyor, yeniden açınca kaldığın yerden girersin."
                }));
        }

        void Left(int m)
        {
            Debug.Log($"OKEY mahalle çıkış {Town.NameOf(m)}");
            poses.Remove(m);
            foreach (var o in Town.Offers.Where(o => o.Founder == m || o.Partners.Contains(m)).ToArray()) Drop(o, $"{Town.NameOf(m)} ayrıldı");
            Town.Leave(m);
            if (tables.Remove(m)) Tables();
            Roster();
            Deliver();
            Save();
        }

        // ---------- Ortaklık ----------

        void Bid(int m, TownBid b)
        {
            var o = Town.Propose(m, b.venue, b.shop, b.title, b.price, b.partners, out var why, b.sale);
            if (o == null)
            {
                To(m, TownMsg.Pack(TownTag.BidDone, new TownBid { id = -1, founder = m, name = why }));
                return;
            }
            Bids();
        }

        void Answer(int m, TownAnswer a)
        {
            var o = Town.Answer(a.id, m, a.yes);
            if (o == null)
            {
                if (a.yes) { Town.Refund(m, a.amount, "teklif geri çekilmiş"); Deliver(); }
                return;
            }
            if (!a.yes) Over(o, $"{Town.NameOf(m)} istemedi");
            else if (o.Ready) All(TownMsg.Pack(TownTag.BidDone, Show(o)));
            Bids();
            Deliver();
        }

        void Drop(TownOffer o, string why)
        {
            Town.Cancel(o, why);
            Over(o, why);
            Bids();
            Deliver();
        }

        // Bozulan teklif: kurucusu kenara koyduğu parayı geri alır.
        void Over(TownOffer o, string why) => To(o.Founder, TownMsg.Pack(TownTag.BidDone, new TownBid { id = -1, founder = o.Founder, name = why }));

        // ---------- Ses ----------

        // Konuşan yalnızca yakınındakilere duyulur; aynı evde olmayan duymaz.
        void Voice(int m, byte[] bytes)
        {
            if (bytes.Length < 2 || !poses.TryGetValue(m, out var me)) return;
            var next = new byte[bytes.Length + 1];
            next[0] = (byte)TownTag.Voice;
            next[1] = (byte)m;
            Buffer.BlockCopy(bytes, 1, next, 2, bytes.Length - 1);
            foreach (var (o, p) in poses)
                if (o != m && Town.Here(o) && p.With(me) && (p.At - me.At).sqrMagnitude < VoiceReach * VoiceReach) To(o, next, true);
        }

        // ---------- Her kare ----------

        internal void Tick()
        {
            if (Town.Tick(Time.unscaledDeltaTime))
            {
                Debug.Log($"OKEY mahalle sabah gün={Town.Data.day}");
                All(TownMsg.Pack(TownTag.Morning, new TownClock { day = Town.Data.day, minute = Town.Data.minute }));
                Roster();
                Save();
            }
            float now = Time.unscaledTime;
            if (now >= clockAt) { clockAt = now + 1; Clock(); }
            if (now >= poseAt && poses.Count > 1)
            {
                poseAt = now + .1f;
                var bytes = new byte[1 + poses.Count * TownPose.Size];
                bytes[0] = (byte)TownTag.Poses;
                int i = 1;
                foreach (var p in poses.Values) { p.Write(bytes, i); i += TownPose.Size; }
                All(bytes, quick: true);
            }
            if (now >= saveAt) { saveAt = now + 20; Save(); }
        }
    }
}
