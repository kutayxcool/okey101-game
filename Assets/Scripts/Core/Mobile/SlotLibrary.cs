namespace Okey.Core.Mobile
{
    /// <summary>On iki slotun tanımı. Ödemeler bahsin yüzde biri cinsindendir; Knob değerleri ölçülerek bulunmuştur.</summary>
    public static class SlotLibrary
    {
        public const int Count = 12;
        static readonly SlotGame[] made = new SlotGame[Count];

        public static SlotGame Get(int id) => made[id] ??= Create(id);

        public static SlotGame Create(int id)
        {
            var g = Build(id);
            g.Id = id;
            g.Tune();
            return g;
        }

        static readonly int[] Bombs = { 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 25, 50, 100 };
        static readonly double[] BombWeights = { 30, 20, 14, 10, 8, 6, 5, 2.5, 2, 1.2, .8, .35, .15 };

        static SlotGame Build(int id) => id switch
        {
            0 => new AnywhereSlot
            {
                Name = "Şeker Yağmuru", Tagline = "Bombalar kazancı katlar", Reels = 6, Rows = 5, MaxWin = 20000, Volatility = 4,
                Symbols = new[] { "Kalp Şeker", "Mor Küp", "Yeşil Yıldız", "Mavi Damla", "Elma", "Erik", "Karpuz", "Üzüm", "Muz", "Lolipop", "Şeker Bombası" },
                Regular = 9, Scatter = 9, Special = 10, Extra = AnywhereExtra.Bombs, FreeExtra = .028, SuperExtra = .034, Knob = new[] { 0.26707, 0.42899, 0.40532 },
                Pays = new[] { new[] { 1000, 2500, 5000 }, new[] { 300, 1000, 2500 }, new[] { 200, 500, 1500 }, new[] { 150, 250, 1200 }, new[] { 100, 150, 1000 },
                    new[] { 80, 120, 800 }, new[] { 50, 100, 500 }, new[] { 40, 90, 400 }, new[] { 25, 75, 200 } },
                Values = Bombs, ValueWeights = BombWeights,
                SuperValues = new[] { 20, 25, 50, 100 }, SuperWeights = new double[] { 62, 26, 9, 3 }
            },
            1 => new ClusterSlot
            {
                Name = "Jöle Patlaması", Tagline = "İzler bedavada silinmez", Reels = 7, Rows = 7, MaxWin = 5000, Volatility = 4,
                Symbols = new[] { "Kalp Jöle", "Yıldız Jöle", "Fasulye Jöle", "Kırmızı Ayıcık", "Mor Ayıcık", "Turuncu Ayıcık", "Yeşil Ayıcık", "Sakız Makinesi" },
                Regular = 7, Scatter = 7, ScatterNeed = 3, Spots = true, Knob = new[] { 0.08344, 0.05895, 0.08148 },
                Scale = new[] { 1.5, 1.1, .75, .6, .45, .35, .3 }
            },
            2 => new AnywhereSlot
            {
                Name = "Şimşek Tanrısı", Tagline = "Küreler birikir, birikir", Reels = 6, Rows = 5, MaxWin = 15000, Volatility = 5, Spins = 15,
                Symbols = new[] { "Taç", "Kum Saati", "Yüzük", "Kadeh", "Yakut", "Ametist", "Topaz", "Zümrüt", "Safir", "Tanrı", "Çarpan Küresi" },
                Regular = 9, Scatter = 9, Special = 10, Extra = AnywhereExtra.Orbs, FreeExtra = .012, SuperExtra = .03, BaseOrb = .0035, Knob = new[] { 0.16874, 0.2883, 0.38784 },
                Pays = new[] { new[] { 1000, 2500, 5000 }, new[] { 250, 1000, 2500 }, new[] { 200, 500, 1500 }, new[] { 150, 200, 1200 }, new[] { 100, 150, 1000 },
                    new[] { 80, 120, 800 }, new[] { 50, 100, 500 }, new[] { 40, 90, 400 }, new[] { 25, 75, 200 } },
                Values = new[] { 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 25, 50, 100, 250, 500 },
                ValueWeights = new[] { 30, 22, 15, 10, 7, 5, 4, 2, 1.6, 1.2, .9, .5, .22, .05, .02 }
            },
            3 => new BookSlot
            {
                Name = "Firavunun Kitabı", Tagline = "Seçilen simge makarayı kaplar", MaxWin = 5000, Volatility = 5, Lines = Ten,
                Symbols = new[] { "Firavun", "Anubis", "Horus", "Skarabe", "As", "Papaz", "Kız", "Vale", "On", "Kitap" },
                Regular = 9, Wild = 9, Scatter = 9, Knob = new[] { 0.0327, 0.183, 0.44605 },
                Pays = new[] { new[] { 50, 500, 5000, 50000 }, new[] { 30, 200, 2000, 20000 }, new[] { 20, 150, 750, 7500 }, new[] { 20, 150, 750, 7500 },
                    new[] { 0, 30, 200, 1500 }, new[] { 0, 30, 200, 1500 }, new[] { 0, 30, 150, 1000 }, new[] { 0, 30, 150, 1000 }, new[] { 0, 30, 150, 1000 } },
                ChoiceWeights = new[] { 6, 9, 11, 11, 12.6, 12.6, 12.6, 12.6, 12.6 }, SuperChoice = new double[] { 25, 25, 25, 25, 0, 0, 0, 0, 0 }
            },
            4 => new FishingSlot
            {
                Name = "Büyük Oltacı", Tagline = "Her balıkçı bütün balıkları toplar", MaxWin = 5000, Volatility = 4, Lines = Ten,
                Symbols = new[] { "Tekne", "Olta", "Takım Çantası", "Şamandıra", "Martı", "As", "Papaz", "Kız", "Vale", "On", "Balıkçı", "Fener", "Para Balığı" },
                Regular = 10, Wild = 10, Scatter = 11, Special = 12, Knob = new[] { 0.28836, 0.05429, 0.08704 },
                Pays = new[] { new[] { 50, 500, 2000, 20000 }, new[] { 0, 300, 1500, 10000 }, new[] { 0, 200, 1000, 5000 }, new[] { 0, 200, 1000, 5000 }, new[] { 0, 150, 750, 4000 },
                    new[] { 0, 50, 250, 1000 }, new[] { 0, 50, 250, 1000 }, new[] { 0, 50, 250, 1000 }, new[] { 0, 50, 250, 1000 }, new[] { 0, 50, 250, 1000 } },
                Values = new[] { 2, 5, 10, 15, 20, 25, 50, 250, 1000 }, ValueWeights = new[] { 44, 26, 14, 7, 4.5, 3, 1.3, .15, .02 }
            },
            5 => new KennelSlot
            {
                Name = "Patili Mahalle", Tagline = "Kulübeler yerinde kalır", MaxWin = 12500, Volatility = 5, Lines = SlotGame.Lines3,
                Symbols = new[] { "Kangal", "Golden", "Karabaş", "Fino", "Tasma", "Kemik", "As", "Papaz", "Kız", "Vale", "On", "Kulübe", "Pati" },
                Regular = 11, Wild = 11, Scatter = 12, Knob = new[] { 0.23597, 0.03112, 0.03024 },
                Pays = new[] { new[] { 0, 250, 750, 3750 }, new[] { 0, 175, 500, 2500 }, new[] { 0, 125, 300, 1500 }, new[] { 0, 100, 200, 1000 }, new[] { 0, 60, 125, 750 },
                    new[] { 0, 40, 100, 500 }, new[] { 0, 25, 50, 250 }, new[] { 0, 25, 50, 250 }, new[] { 0, 15, 25, 125 }, new[] { 0, 15, 25, 125 }, new[] { 0, 10, 25, 125 } }
            },
            6 => new WaysSlot
            {
                Name = "Bin Yol Madeni", Tagline = "117.649 kazanma yolu", Reels = 6, Rows = 7, MaxWin = 25000, Volatility = 5,
                Symbols = new[] { "Elmas", "Yakut", "Zümrüt", "Safir", "Ametist", "As", "Papaz", "Kız", "Vale", "On", "Dinamit", "Altın Külçe" },
                Regular = 10, Wild = 10, Scatter = 11, Knob = new[] { 0.01428, 0.03728, 0.15447 },
                Pays = new[] { new[] { 60, 150, 500, 2500 }, new[] { 20, 50, 125, 400 }, new[] { 15, 30, 75, 200 }, new[] { 12, 25, 50, 150 }, new[] { 10, 20, 40, 100 },
                    new[] { 5, 12, 25, 75 }, new[] { 5, 10, 20, 60 }, new[] { 3, 8, 15, 45 }, new[] { 3, 5, 12, 40 }, new[] { 2, 5, 10, 35 } }
            },
            7 => new GoldSlot
            {
                Name = "Altın Küp", Tagline = "Altı küp makarayı kilitler", MaxWin = 5000, Volatility = 3, Lines = SlotGame.Lines3,
                Symbols = new[] { "Kaftan", "İbrik", "Nazar", "Lale", "Fincan", "As", "Papaz", "Kız", "Vale", "On", "Jöker", "Altın Küp" },
                Regular = 10, Wild = 10, Special = 11, Knob = new[] { 0.27577, 0.08799, 0.11963 },
                Pays = new[] { new[] { 30, 200, 1000, 5000 }, new[] { 0, 150, 600, 2500 }, new[] { 0, 120, 400, 1500 }, new[] { 0, 100, 300, 1200 }, new[] { 0, 80, 250, 1000 },
                    new[] { 0, 50, 150, 500 }, new[] { 0, 40, 120, 400 }, new[] { 0, 40, 120, 400 }, new[] { 0, 25, 100, 300 }, new[] { 0, 20, 100, 300 } },
                Values = new[] { 1, 2, 3, 4, 5, 6, 8, 10, 12, 15, 25, 50, 250 },
                ValueWeights = new[] { 14, 16, 14, 12, 11, 8, 7, 6, 4, 3, 3, 1.4, .1 },
                SuperValues = new[] { 15, 20, 25, 30, 40, 50, 75, 100, 250 },
                SuperWeights = new double[] { 22, 20, 18, 14, 10, 8, 4, 3, 1 }
            },
            8 => new DuelSlot
            {
                Name = "Kanunsuz Kasaba", Tagline = "Düelloyu kazanan makarayı alır", MaxWin = 12500, Volatility = 5, Lines = SlotGame.Lines5,
                Symbols = new[] { "Şerif", "Kanun Kaçağı", "Tabanca", "Şapka", "Çizme", "As", "Papaz", "Kız", "Vale", "On", "Düello Makarası", "Aranıyor", "Düello" },
                Regular = 10, Wild = 10, Scatter = 11, Special = 12, Knob = new[] { 0.36652, 0.09754, 0.11061 },
                Pays = new[] { new[] { 0, 200, 1000, 2000 }, new[] { 0, 150, 750, 1500 }, new[] { 0, 100, 500, 1000 }, new[] { 0, 60, 300, 750 }, new[] { 0, 50, 250, 600 },
                    new[] { 0, 20, 100, 200 }, new[] { 0, 20, 100, 200 }, new[] { 0, 10, 50, 100 }, new[] { 0, 10, 50, 100 }, new[] { 0, 10, 50, 100 } },
                Values = new[] { 2, 3, 4, 5, 7, 10, 15, 20, 25, 50, 100 }, ValueWeights = new[] { 34, 20, 13, 10, 7, 6, 4, 2.6, 1.8, 1.1, .5 }
            },
            9 => new FruitSlot
            {
                Name = "Alev Meyve", Tagline = "Eski usul, bol yıldız", MaxWin = 5000, Volatility = 2, Lines = Ten,
                Symbols = new[] { "Yedi", "Çan", "Karpuz", "Üzüm", "Erik", "Portakal", "Limon", "Kiraz", "Yıldız" },
                Regular = 8, Scatter = 8, Knob = new[] { 0.13997, 0.28843, 0.3716 },
                Pays = new[] { new[] { 50, 500, 2500, 50000 }, new[] { 0, 300, 1200, 8000 }, new[] { 0, 200, 800, 4000 }, new[] { 0, 200, 800, 4000 }, new[] { 0, 100, 300, 1500 },
                    new[] { 0, 100, 300, 1500 }, new[] { 0, 50, 200, 1000 }, new[] { 10, 50, 200, 1000 } }
            },
            10 => new AnywhereSlot
            {
                Name = "Lokum Diyarı", Tagline = "Her patlama merdiveni çıkarır", Reels = 6, Rows = 5, MaxWin = 10000, Volatility = 3, Spins = 12,
                Symbols = new[] { "Lokum Kutusu", "Baklava", "İnce Belli", "Gül Lokumu", "Fıstıklı", "Naneli", "Limonlu", "Hindistan Cevizi", "Cezve" },
                Regular = 8, Scatter = 8, Extra = AnywhereExtra.Ladder, Knob = new[] { 0.05173, 0.29583, 0.39848 }, MoreChance = .025,
                Pays = new[] { new[] { 800, 2000, 5000 }, new[] { 200, 600, 2000 }, new[] { 120, 300, 1000 }, new[] { 80, 200, 800 }, new[] { 50, 120, 500 },
                    new[] { 40, 100, 400 }, new[] { 25, 70, 300 }, new[] { 20, 50, 200 } },
                Ladder = new[] { 1, 2, 3, 5 }, FreeLadder = new[] { 3, 6, 9, 15, 30 }, SuperLadder = new[] { 10, 20, 30, 50, 100 }
            },
            _ => new ClusterSlot
            {
                Name = "Meyve Şenliği", Tagline = "Çarpanlar birbiriyle çarpılır", Reels = 7, Rows = 7, MaxWin = 10000, Volatility = 4,
                Symbols = new[] { "Çilek", "Portakal", "Erik", "Elma", "Üzüm", "Limon", "Yaban Mersini", "Altın Ananas" },
                Regular = 7, Scatter = 7, ScatterNeed = 3, Knob = new[] { 0.0524, 0.13046, 0.31819 }, Luckies = new[] { .04 },
                Scale = new[] { 1.5, 1.1, .75, .6, .45, .35, .3 }
            }
        };

        static readonly int[][] Ten = Take(SlotGame.Lines3, 10);
        static int[][] Take(int[][] lines, int n) { var a = new int[n][]; System.Array.Copy(lines, a, n); return a; }
    }
}
