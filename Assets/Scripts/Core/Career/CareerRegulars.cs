using System;

namespace Okey.Core.Career
{
    public readonly struct Regular
    {
        public readonly string Name, Trait, Greeting, Lost, Rematch;
        public readonly int Game, Style, Outfit, Hair;
        public readonly CareerVenue Venue;

        public Regular(string name, int game, CareerVenue venue, int style, int outfit, string trait, string greeting, string lost, string rematch, int hair = 0)
        {
            Name = name;
            Game = game;
            Venue = venue;
            Style = style;
            Outfit = outfit;
            Hair = hair;
            Trait = trait;
            Greeting = greeting;
            Lost = lost;
            Rematch = rematch;
        }
    }

    /// <summary>Beylerbeyi'nin müdavimleri. Sıra kayıt biçimidir.</summary>
    public static class CareerRegulars
    {
        public const int Count = 8, Hoca = 0;
        // Style, Outfit ve Hair görünüştür (CharacterSetup.Styles sırası, kıyafet rengi, Cosmetics.Hair).
        public static readonly Regular[] All =
        {
            new Regular("Emekli Hoca Nazmi", RoomRules.Satranc, CareerVenue.Beylerbeyi, 4, 0, "Ağır oynar, ders verir",
                "Otur evladım. Satranç sabır işidir.", "Güzel plan kurdun. Yarın devamını konuşuruz.", "Dünkü oyunu evde çalıştım. Bu kez açılışı ben seçerim."),
            new Regular("Balıkçı Temel", RoomRules.Dama, CareerVenue.Beylerbeyi, 1, 4, "Şakacı, iyi kaybeder",
                "Gel uşağum, balık yok, dama var!", "Ula ne ettun bana! Yarın gene gel.", "Denizde düşündüm, taşı nereye koyacağımı buldum."),
            new Regular("Bıyıklı Rıza", RoomRules.Okey, CareerVenue.Beylerbeyi, 5, 1, "Kaybedince masaya vurur",
                "Otur bakalım. Benim masamda taş saklanmaz.", "Olmaz böyle şey! Yarın bunun hesabını görürüz.", "Geldin mi? Dünkü taşların acısı duruyor."),
            new Regular("Terzi Leman", RoomRules.Pisti, CareerVenue.Beylerbeyi, 2, 2, "Her kartı aklında tutar",
                "Hoş geldin. Ben kart sayarım, haberin olsun.", "Bir kartı atladım. Yarın atlamam.", "Dün hangi vale kimdeydi, hepsi aklımda.", hair: 1),
            new Regular("Kaptan Orhan", RoomRules.Tavla, CareerVenue.Beylerbeyi, 6, 3, "Zarla konuşur",
                "Zarlar bugün bana söz verdi.", "Zar küstü bana. Yarın barışırız.", "Zarı dün gece koynumda uyuttum."),
            new Regular("Şoför Dursun", RoomRules.Barbut, CareerVenue.Beylerbeyi, 7, 5, "Hep yüksek oynar",
                "Küçük oynayacaksan hiç oturma abi.", "Bugün senin günün. Yarın benim.", "Kontağı kapattım, seni bekliyordum."),
            new Regular("Sessiz Kenan", RoomRules.Poker, CareerVenue.Cellar, 0, 4, "Hiç konuşmaz, blöfçü",
                "…", "…İyi.", "…Yine sen."),
            new Regular("Madam Suzan", RoomRules.Roulette, CareerVenue.Cellar, 2, 4, "Şık ve batıl inançlı",
                "On yediye dokunma şekerim, o benim.", "Uğurumu çaldın. Yarın geri alırım.", "Bugün kırmızı giydim. Şans bende.", hair: 3),
        };

        internal static void Fit(ref int[] list)
        {
            if (list == null || list.Length != Count) Array.Resize(ref list, Count);
        }
    }

    public enum CareerQuest { None, Beat, Tea, Parcel }

    // Müdavimler, rövanş ve Cemal Dayı'nın günlük işleri.
    public sealed partial class CareerState
    {
        public const int RegularFame = 8, RematchFame = 18, TeaCups = 4;

        public int RegularsBeaten
        {
            get
            {
                int n = 0;
                foreach (int wins in Data.beaten) if (wins > 0) n++;
                return n;
            }
        }

        /// <summary>Müdavim bugün rövanş bekliyor mu? İstediği bahis stake'tedir.</summary>
        public bool WantsRematch(int regular, out int stake)
        {
            stake = Data.rematchStake[regular];
            return Data.rematch[regular] > 0 && Data.day >= Data.rematch[regular] - 1;
        }

        /// <summary>
        /// Müdavimin masasında maç bitti. Yenilen müdavim ertesi gün iki kat bahisle rövanş ister.
        /// Rövanş bir maçtır: kazanılsa da kaybedilse de kapanır.
        /// </summary>
        /// <returns>Kazanılan ek ün.</returns>
        public int MeetRegular(int regular, int stake, bool won, bool asRematch)
        {
            if (asRematch) Data.rematch[regular] = 0;
            if (Data.quest == (int)CareerQuest.Beat && Data.questTarget == regular && won) Data.questStep = 1;
            if (!won) return 0;
            Data.beaten[regular]++;
            if (regular == CareerRegulars.Hoca) StoryHit(StoryStep.BeatHoca);
            int gain = RivalFame(asRematch);
            AddFame(gain);
            if (!asRematch)
            {
                int cap = StakeCap(CareerRegulars.All[regular].Game);
                Data.rematch[regular] = Data.day + 2; // yarın
                Data.rematchStake[regular] = (int)Math.Min(cap, Math.Max(2L * stake, 2 * MinStake));
            }
            return gain;
        }

        // ---------- Cemal Dayı'nın işleri ----------

        public CareerQuest Quest => (CareerQuest)Data.quest;
        public bool QuestOffered => Running && Quest == CareerQuest.None && Data.questDay < Data.day;
        public bool QuestReady => Quest switch
        {
            CareerQuest.Beat => Data.questStep > 0,
            CareerQuest.Tea => Data.questStep >= TeaCups,
            CareerQuest.Parcel => Data.questStep > 1, // 1: paket elde, 2: teslim edildi
            _ => false
        };

        public static (int money, int fame) QuestReward(CareerQuest quest) => quest switch
        {
            CareerQuest.Beat => (1000, 20),
            CareerQuest.Tea => (300, 8),
            CareerQuest.Parcel => (500, 12),
            _ => (0, 0)
        };

        /// <summary>Bu oyuncuya ödenecek karşılık: Mahalleli yarı yarıya fazla alır, hikâyeyi bitirene iki katı ödenir.</summary>
        public (int money, int fame) RewardOf(CareerQuest quest)
        {
            var (money, fame) = QuestReward(quest);
            if (StoryDone) money *= 2;
            return (Has(Skill.Local) ? money * 3 / 2 : money, fame);
        }

        /// <summary>Bugünün işi: gün gün sırayla çay, paket ve "şu adamı yen".</summary>
        public CareerQuest TodaysQuest(out int target)
        {
            var kind = (CareerQuest)(1 + (Data.day + 1) % 3);
            target = Data.day / 3 % 6; // alt kattaki müdavimler görev olmaz
            return kind;
        }

        public void TakeQuest()
        {
            if (!QuestOffered) return;
            Data.quest = (int)TodaysQuest(out Data.questTarget);
            Data.questStep = Quest == CareerQuest.Parcel ? 1 : 0;
            Data.questDay = Data.day;
        }

        /// <summary>Çay dağıtma ya da paket teslimi bir adım ilerledi.</summary>
        public void StepQuest(CareerQuest kind)
        {
            if (Quest == kind && kind is CareerQuest.Tea or CareerQuest.Parcel) Data.questStep++;
        }

        public bool FinishQuest(out int money, out int fame)
        {
            (money, fame) = RewardOf(Quest);
            if (!QuestReady) return false;
            Data.money += money;
            Note("Cemal Dayı'nın işi");
            AddFame(fame);
            Data.quest = Data.questStep = 0;
            Data.questsDone++;
            return true;
        }
    }
}
