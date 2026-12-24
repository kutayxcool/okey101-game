using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Başarımlar için sayılan işler. Sıra kayıt biçimidir (CareerData.deeds).</summary>
    public enum Deed
    {
        BoldWin,        // kazanılan en yüksek bahis
        BigWin,         // tek masadan en çok kazanılan
        MachineWin,     // makineden tek seferde en çok alınan
        MobileWin,      // Şans Cebimde'de tek turda en çok kazanılan
        Jackpots, EarlyPays, DebtsCleared, Broke, Comeback, AllNighters, Rides, PetLove,
        Guests, BestDay, RaidsEscaped, CupsWon, ShareBuys, RaidsCaught
    }

    public readonly struct Badge
    {
        public readonly string Name, Note;
        public readonly int Group, Tier;                   // Tier: 0 bronz, 1 gümüş, 2 altın
        public readonly long Goal;
        public readonly Func<CareerState, long> Count;
        public Badge(int group, int tier, string name, long goal, string note, Func<CareerState, long> count)
        { Group = group; Tier = tier; Name = name; Goal = goal; Note = note; Count = count; }
    }

    public static class CareerBadges
    {
        public const int PerGroup = 10;
        public static readonly string[] Groups = { "Masalar", "Para", "Ün", "Ev ve Yaşam", "Mekânlar", "Şans" };
        public static readonly string[] Tiers = { "Bronz", "Gümüş", "Altın" };
        public static readonly int[] TierFame = { 2, 5, 12 };

        /// <summary>Altmış başarım. Sıra kayıt biçimidir: yenisi sona eklenir.</summary>
        public static readonly Badge[] All =
        {
            new Badge(0, 0, "İlk Kan", 1, "İlk maçını kazan", s => s.Data.wins),
            new Badge(0, 0, "Eli Açıldı", 10, "10 maç kazan", s => s.Data.wins),
            new Badge(0, 1, "Masaların Tanıdığı", 40, "40 maç kazan", s => s.Data.wins),
            new Badge(0, 2, "Yüzler Kulübü", 100, "100 maç kazan", s => s.Data.wins),
            new Badge(0, 1, "Taş Ustası", 10, "Okeyde 10 maç kazan", s => s.WinsAt(RoomRules.Okey)),
            new Badge(0, 1, "Kâğıt Kurdu", 10, "Pişti ve batakta 10 maç kazan", s => s.WinsAt(RoomRules.Pisti) + s.WinsAt(RoomRules.Batak)),
            new Badge(0, 0, "Kapı Tutan", 5, "Tavlada 5 maç kazan", s => s.WinsAt(RoomRules.Tavla)),
            new Badge(0, 1, "Şah Mat", 5, "Satranç ve damada 5 maç kazan", s => s.WinsAt(RoomRules.Satranc) + s.WinsAt(RoomRules.Dama)),
            new Badge(0, 1, "Siyah Top", 5, "Bilardoda 5 maç kazan", s => s.WinsAt(RoomRules.Bilardo)),
            new Badge(0, 1, "On İkiden", 5, "Dartta 5 maç kazan", s => s.WinsAt(RoomRules.Dart)),

            new Badge(1, 0, "Cebi Dolu", 10000, "Cebinde 10.000 olsun", s => s.Data.money),
            new Badge(1, 1, "Kalın Cüzdan", 50000, "Cebinde 50.000 olsun", s => s.Data.money),
            new Badge(1, 1, "Altı Haneli", 100000, "Cebinde 100.000 olsun", s => s.Data.money),
            new Badge(1, 2, "Milyoner", 1000000, "Cebinde bir milyon olsun", s => s.Data.money),
            new Badge(1, 1, "Cesur El", 10000, "En az 10.000 bahisle kazan", s => s.Done(Deed.BoldWin)),
            new Badge(1, 2, "Kasa Ağlar", 50000, "Tek masadan 50.000 kazan", s => s.Done(Deed.BigWin)),
            new Badge(1, 0, "Erken Ödeyen", 1, "Haftalık borcu en az üç gün önce kapat", s => s.Done(Deed.EarlyPays)),
            new Badge(1, 2, "Dört İmza", CareerState.Weeks, "Dört haftalık ödemeyi de yap", s => s.Data.paidWeeks),
            new Badge(1, 1, "Küllerinden", 1, "100'ün altına düş, sonra 10.000'e çık", s => s.Done(Deed.Comeback)),
            new Badge(1, 0, "Sözünün Eri", 1, "Bankaya ya da tefeciye borcunu bitir", s => s.Done(Deed.DebtsCleared)),

            new Badge(2, 0, "Tanıdık Yüz", 1, "Tanıdık unvanına yüksel", s => s.Data.topTitle),
            new Badge(2, 1, "Usta İşi", 2, "Usta unvanına yüksel", s => s.Data.topTitle),
            new Badge(2, 1, "Kurt Bakışı", 3, "Kurt unvanına yüksel", s => s.Data.topTitle),
            new Badge(2, 2, "Efsane", 4, "Efsane unvanına yüksel", s => s.Data.topTitle),
            new Badge(2, 0, "Üst Üste", 3, "Art arda 3 maç kazan", s => s.Data.bestStreak),
            new Badge(2, 2, "Durdurulamaz", 7, "Art arda 7 maç kazan", s => s.Data.bestStreak),
            new Badge(2, 0, "Hamarat", 5, "Cemal Dayı'nın 5 işini bitir", s => s.Data.questsDone),
            new Badge(2, 1, "Cemal'in Sağ Kolu", 15, "Cemal Dayı'nın 15 işini bitir", s => s.Data.questsDone),
            new Badge(2, 1, "Rakip Tanımaz", 4, "4 müdavimi yen", s => s.RegularsBeaten),
            new Badge(2, 2, "Sekizde Sekiz", CareerRegulars.Count, "Bütün müdavimleri yen", s => s.RegularsBeaten),

            new Badge(3, 1, "Su Sızdırmaz", 4, "Evin dört tamiratını da yaptır", s => s.CountGoods(GoodsKind.Repair)),
            new Badge(3, 0, "Rahat Uyku", 1, "Sağlam bir yatak al", s => s.Owns(CareerGoods.Bed) ? 1 : 0),
            new Badge(3, 1, "Çok Şık", 2, "Takım elbise ve altın saat al", s => s.CountGoods(GoodsKind.Wear)),
            new Badge(3, 1, "Dört Teker", 1, "Kendi arabanı al", s => s.Owns(CareerGoods.Car) ? 1 : 0),
            new Badge(3, 0, "Pati Dostu", 1, "Eve bir kedi ya da köpek al", s => s.CountGoods(GoodsKind.Pet)),
            new Badge(3, 1, "Sevgi Dolu", 10, "Hayvanını 10 ayrı gün sev", s => s.Done(Deed.PetLove)),
            new Badge(3, 0, "Akıllı Devir", 1, "Akıllı telefona geç", s => s.PhoneModel.Smart ? 1 : 0),
            new Badge(3, 2, "İç Mimar", 20, "Evine 20 süs eşyası koy", s => s.HomeExtras),
            new Badge(3, 0, "Gece Kuşu", 3, "3 gece uyumadan sabahla", s => s.Done(Deed.AllNighters)),
            new Badge(3, 0, "Yollar Benim", 20, "20 yolculuk yap", s => s.Done(Deed.Rides)),

            new Badge(4, 1, "İlk Kepenk", 1, "Kendi mekânını al", s => s.Venues.Count),
            new Badge(4, 1, "Meydanın Sahibi", 1, "Kahvehaneyi al", s => s.VenueOf(VenueKind.Kahvehane) != null ? 1 : 0),
            new Badge(4, 2, "Palasın Sahibi", 1, "Kumarhaneyi al", s => s.VenueOf(VenueKind.Kumarhane) != null ? 1 : 0),
            new Badge(4, 2, "Büyük Final", 1, "Üç mekânı da al, finali kutla", s => s.Data.finaleDay > 0 ? 1 : 0),
            new Badge(4, 1, "Güler Yüz", 80, "Bir mekânının puanı 80 olsun", s => s.BestRating),
            new Badge(4, 1, "Kalabalık", 100, "Toplam 100 misafir ağırla", s => s.Done(Deed.Guests)),
            new Badge(4, 2, "Herkes Burada", 1000, "Toplam 1.000 misafir ağırla", s => s.Done(Deed.Guests)),
            new Badge(4, 1, "Kazançlı Gün", 5000, "Bir mekânın tek günde 5.000 bıraksın", s => s.Done(Deed.BestDay)),
            new Badge(4, 0, "Patron", 3, "Bir mekânında 3 kişi çalışsın", s => s.BiggestCrew),
            new Badge(4, 2, "Kupa Bizde", 1, "Kendi turnuvanı kazan", s => s.Done(Deed.CupsWon)),

            new Badge(5, 1, "Yedi Yedi Yedi", 5000, "Makineden tek seferde 5.000 al", s => s.Done(Deed.MachineWin)),
            new Badge(5, 2, "Kulenin Sırrı", 1, "Risk - Rich'in büyük ikramiyesini kazan", s => s.Done(Deed.Jackpots)),
            new Badge(5, 1, "Arızalı Kabin", 1, "Gizli alt kata in", s => s.Data.cellarSeen ? 1 : 0),
            new Badge(5, 1, "Kırmızı Halı", 1, "Risk - Rich'in kapısından gir", s => s.Data.casinoSeen ? 1 : 0),
            new Badge(5, 2, "Özel Davet", 1, "VIP odaya davet al", s => s.Data.vip ? 1 : 0),
            new Badge(5, 1, "Tabanları Yağla", 1, "Polis baskınından kaç", s => s.Done(Deed.RaidsEscaped)),
            new Badge(5, 0, "Şans Cebimde", 500, "Mobil oyunda tek turda 500 kazan", s => s.Done(Deed.MobileWin)),
            new Badge(5, 1, "Cepten Servet", 10000, "Mobil oyunda tek turda 10.000 kazan", s => s.Done(Deed.MobileWin)),
            new Badge(5, 0, "İlk Kâğıt", 1, "Borsadan ilk kâğıdını al", s => s.Done(Deed.ShareBuys)),
            new Badge(5, 2, "Borsa Tilkisi", 10000, "Borsadan toplam 10.000 kâr et", s => s.Market.gained / 100),
        };
    }

    // Başarımlar: sayaçlar kayıttan okunur, kazanılan bir daha geri alınmaz.
    public sealed partial class CareerState
    {
        /// <summary>İşi sayar.</summary>
        internal void Do(Deed d, long n = 1) => Data.deeds[(int)d] += n;
        /// <summary>En büyüğü tutulan işler.</summary>
        internal void Best(Deed d, long n) => Data.deeds[(int)d] = Math.Max(Data.deeds[(int)d], n);
        public long Done(Deed d) => Data.deeds[(int)d];
        public int WinsAt(int game) => (uint)game < Data.gameWins.Length ? Data.gameWins[game] : 0;

        public int BadgeCount => Data.badges.Count;
        public bool HasBadge(int i) => Data.badges.Contains(i);
        /// <summary>Kaçta kaçı tamam: hedefi geçmez.</summary>
        public long BadgeStep(int i) => HasBadge(i) ? CareerBadges.All[i].Goal : Math.Max(0, Math.Min(CareerBadges.All[i].Goal, CareerBadges.All[i].Count(this)));

        public int CountGoods(GoodsKind kind) { int n = 0; foreach (int id in Data.goods) if ((uint)id < CareerGoods.All.Length && CareerGoods.All[id].Kind == kind) n++; return n; }
        /// <summary>Eve sonradan alınan süs eşyası.</summary>
        public int HomeExtras { get { int n = 0; foreach (var i in Home.items) if (!HomePieces.Is(i.id)) n++; return n; } }
        public int BestRating { get { float r = 0; foreach (var v in Venues) r = Math.Max(r, v.D.rating); return (int)r; } }
        public int BiggestCrew { get { int n = 0; foreach (var v in Venues) n = Math.Max(n, v.D.staff.Count); return n; } }

        void OpenBadges()
        {
            Data.badges ??= new List<int>();
            Data.badges.RemoveAll(i => (uint)i >= CareerBadges.All.Length);
            int kinds = Enum.GetValues(typeof(Deed)).Length;
            if (Data.deeds == null || Data.deeds.Length < kinds) Array.Resize(ref Data.deeds, kinds);
            if (Data.gameWins == null || Data.gameWins.Length < RoomRules.GameNames.Length) Array.Resize(ref Data.gameWins, RoomRules.GameNames.Length);
            Data.topTitle = Math.Max(Data.topTitle, Title);
        }

        /// <summary>Yeni kazanılan başarımlar; ünleri hemen eklenir. Hile açılan kariyerde de verilir, puana yazılmaz.</summary>
        public List<int> NewBadges()
        {
            var list = new List<int>();
            if (!Running && Phase != CareerPhase.Won) return list;
            if (Data.money < MinStake) Data.deeds[(int)Deed.Broke] = 1;
            else if (Done(Deed.Broke) > 0 && Data.money >= 10000) { Data.deeds[(int)Deed.Broke] = 0; Do(Deed.Comeback); }
            Best(Deed.MobileWin, Mobile.Data.best);
            for (int i = 0; i < CareerBadges.All.Length; i++)
            {
                var b = CareerBadges.All[i];
                if (HasBadge(i) || b.Count(this) < b.Goal) continue;
                Data.badges.Add(i);
                AddFame(CareerBadges.TierFame[b.Tier]);
                list.Add(i);
            }
            return list;
        }
    }
}
