using System;

namespace Okey.Core.Career
{
    /// <summary>Yetenekler. Sıra kayıt biçimidir (CareerData.skills bitleri).</summary>
    public enum Skill
    {
        BluffReader, CoolHead, QuickHands, DiceFriend, MasterHand,
        Haggler, Thrifty, BankFriend, MarketWolf, Merchant,
        Sleepless, Local, Nimble, GoBetween, Known
    }

    public readonly struct SkillInfo
    {
        public readonly string Name, Note;
        public readonly int Branch, Tier, Cost; // Branch: 0 masa, 1 cep, 2 yaşam. Tier: 0 alt, 2 üst sıra
        public SkillInfo(string name, int branch, int tier, int cost, string note) { Name = name; Branch = branch; Tier = tier; Cost = cost; Note = note; }
    }

    public static class SkillTree
    {
        public static readonly string[] Branches = { "Masa", "Cep", "Yaşam" };

        public static readonly SkillInfo[] All =
        {
            new SkillInfo("Blöf Okuma", 0, 0, 1, "Pokerde rakibin yüzü bazen elini ele verir. Dört ipucundan üçü doğrudur"),
            new SkillInfo("Soğukkanlı", 0, 0, 1, "Günde bir yenilgi, kazanma serini bozmaz"),
            new SkillInfo("Hızlı El", 0, 1, 2, "Masalar dörtte bir daha kısa sürer; güne daha çok maç sığar"),
            new SkillInfo("Zar Dostu", 0, 1, 2, "Günde üç zar maçı fazladan, zar sınırı iki katına çıkar"),
            new SkillInfo("Usta Eli", 0, 2, 3, "Masada kazanılan ün yarı yarıya artar"),
            new SkillInfo("Pazarlık", 1, 0, 1, "Eşya, telefon ve ev döşemesi yüzde on ucuza gelir"),
            new SkillInfo("Tutumlu", 1, 0, 1, "Sabah parana her gün 500 eklenir"),
            new SkillInfo("Bankacı Dostu", 1, 1, 2, "Kredi sınırın yarı yarıya artar, faizi yarıya iner"),
            new SkillInfo("Borsa Kurdu", 1, 1, 2, "Borsada komisyon ödemezsin, haberlerin çoğu doğru çıkar"),
            new SkillInfo("Esnaf Dili", 1, 2, 3, "Kendi mekânlarında her hesap yüzde on fazla gelir"),
            new SkillInfo("Uykusuz", 2, 0, 1, "Ayaktayken saat üçte bir daha yavaş akar"),
            new SkillInfo("Mahalleli", 2, 0, 1, "Otobüs bedava, taksi yarı fiyat; Cemal Dayı'nın işleri yarı yarıya fazla öder"),
            new SkillInfo("Çevik", 2, 1, 2, "Baskında kaçmak için daha çok süren olur, yakalanırsan ceza yarıya iner"),
            new SkillInfo("Arabulucu", 2, 1, 2, "Tefecinin faizi yüzde ona iner, adamları iki gün geç gelir"),
            new SkillInfo("Herkes Tanır", 2, 2, 3, "Her sabah +3 ün; müdavim yenmenin ünü yarı yarıya artar"),
        };
    }

    // Yetenek ağacı: puan unvandan, ödenen haftalardan ve başarımlardan gelir. Üst sıra, aynı daldan alttaki bir yeteneği ister.
    public sealed partial class CareerState
    {
        public const int PointsPerTitle = 2, BadgesPerPoint = 5, FinalePoints = 3;
        public const int ThriftyMoney = 500, HaggleOff = 10, MerchantPlus = 10, KnownFame = 3, DiceExtra = 3;

        public bool Has(Skill k) => (Data.skills >> (int)k & 1) != 0;

        public int SkillPointsEarned => Data.topTitle * PointsPerTitle + Data.paidWeeks + BadgeCount / BadgesPerPoint + (Data.finaleDay > 0 ? FinalePoints : 0);
        public int SkillPointsSpent { get { int n = 0; for (int i = 0; i < SkillTree.All.Length; i++) if (Has((Skill)i)) n += SkillTree.All[i].Cost; return n; } }
        public int SkillPoints => Math.Max(0, SkillPointsEarned - SkillPointsSpent);
        public int SkillCount { get { int n = 0; for (int i = 0; i < SkillTree.All.Length; i++) if (Has((Skill)i)) n++; return n; } }

        public bool CanLearn(Skill k, out string reason)
        {
            var info = SkillTree.All[(int)k];
            bool below = info.Tier == 0;
            for (int i = 0; i < SkillTree.All.Length && !below; i++)
                below = SkillTree.All[i].Branch == info.Branch && SkillTree.All[i].Tier == info.Tier - 1 && Has((Skill)i);
            reason = !Running ? "Kariyer bitti."
                : Has(k) ? "Bunu zaten biliyorsun."
                : !below ? $"Önce {SkillTree.Branches[info.Branch]} dalında bir alt sıradan yetenek al."
                : SkillPoints < info.Cost ? $"{info.Cost} puan ister, sende {SkillPoints} var." : null;
            return reason == null;
        }

        public bool Learn(Skill k)
        {
            if (!CanLearn(k, out _)) return false;
            Data.skills |= 1 << (int)k;
            return true;
        }

        // ---------- Yeteneklerin değiştirdiği kurallar ----------

        /// <summary>Pazarlık bilene satılan fiyat.</summary>
        public int Haggled(int price) => Has(Skill.Haggler) ? price - price * HaggleOff / 100 : price;
        public int DailyIncome => DailyMoney + (Has(Skill.Thrifty) ? ThriftyMoney : 0);
        public int DiceLimit => DicePerDay + (Has(Skill.DiceFriend) ? DiceExtra : 0);
        /// <summary>Oyunun bu oyuncu için kaç dakika sürdüğü.</summary>
        public int TableMinutes(int game) => Has(Skill.QuickHands) ? Duration(game) * 3 / 4 : Duration(game);
        public int CreditRate => Has(Skill.BankFriend) ? CreditInterest / 2 : CreditInterest;
        public int LoanRate => Has(Skill.GoBetween) ? 10 : LoanInterest;
        public int LoanTerm => LoanDays + (Has(Skill.GoBetween) ? 2 : 0);
        public int BusPrice => Has(Skill.Local) ? 0 : BusFare;
        public int NightTaxi => Has(Skill.Local) ? TaxiFare / 2 : TaxiFare;
        public int CabPrice => FirmOf(FirmKind.Cabs) != null ? 0 : Has(Skill.Local) ? CabFare / 2 : CabFare;
        public int FinePercent => Has(Skill.Nimble) ? RaidFine / 2 : RaidFine;
        /// <summary>Baskında kaçmak için verilen sürenin çarpanı.</summary>
        public float EscapeFactor => (Has(Skill.Nimble) ? 1.4f : 1) * (Cell.tip ? CellTipFactor / 100f : 1);
        /// <summary>Ayaktayken geçen sürenin çarpanı.</summary>
        public float WalkPace => Has(Skill.Sleepless) ? 2 / 3f : 1;
        /// <summary>Kendi mekânındaki hesap.</summary>
        internal int Billed(int bill) => Has(Skill.Merchant) ? bill + bill * MerchantPlus / 100 : bill;
        int TableFame(int fame) => Has(Skill.MasterHand) ? fame * 3 / 2 : fame;
        /// <summary>Müdavimi yenmenin getireceği ün.</summary>
        public int RivalFame(bool asRematch) => (asRematch ? RematchFame : RegularFame) * (Has(Skill.Known) ? 3 : 2) / 2;
    }
}
