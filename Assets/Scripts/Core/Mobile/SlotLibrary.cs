namespace Okey.Core.Mobile
{
    /// <summary>Slotların tanımı. Oyunların numarası kayda yazıldığı için değişmez; yeni slotlar 24'ten başlar. Ödemeler bahsin yüzde biri cinsindendir; Knob değerleri ölçülerek bulunmuştur.</summary>
    public static class SlotLibrary
    {
        public static readonly int[] Ids = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 24, 25, 26, 27, 28, 29, 30, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70 };
        static readonly SlotGame[] made = new SlotGame[MobileWallet.Games];

        public static bool Has(int id) => System.Array.IndexOf(Ids, id) >= 0;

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
            11 => new ClusterSlot
            {
                Name = "Meyve Şenliği", Tagline = "Çarpanlar birbiriyle çarpılır", Reels = 7, Rows = 7, MaxWin = 10000, Volatility = 4,
                Symbols = new[] { "Çilek", "Portakal", "Erik", "Elma", "Üzüm", "Limon", "Yaban Mersini", "Altın Ananas" },
                Regular = 7, Scatter = 7, ScatterNeed = 3, Knob = new[] { 0.0524, 0.13046, 0.31819 }, Luckies = new[] { .04 },
                Scale = new[] { 1.5, 1.1, .75, .6, .45, .35, .3 }
            },
            24 => new FishingSlot
            {
                Name = "Oltacı Açık Denizde", Tagline = "Daha büyük deniz, sekiz çeşit balık", Rows = 4, MaxWin = 10000, Volatility = 5, Lines = SlotGame.Lines4, FishCell = .07, Cast = .5,
                Symbols = new[] { "Yat", "Dalgıç Başlığı", "Ahtapot", "Pelikan", "Yengeç", "Çapa", "Can Simidi", "Deniz Kabuğu", "Makara", "As", "Papaz", "Kız", "Vale", "On", "Balıkçı Reis", "Dümen", "Para Balığı" },
                Regular = 14, Wild = 14, Scatter = 15, Special = 16, Knob = new[] { 0.3444, 0.0495, 0.07599 },
                Pays = new[] { new[] { 50, 400, 2000, 20000 }, new[] { 0, 250, 1200, 7500 }, new[] { 0, 200, 1000, 5000 }, new[] { 0, 150, 750, 4000 }, new[] { 0, 125, 600, 3000 },
                    new[] { 0, 100, 500, 2500 }, new[] { 0, 100, 500, 2500 }, new[] { 0, 75, 400, 2000 }, new[] { 0, 75, 400, 2000 },
                    new[] { 0, 30, 150, 750 }, new[] { 0, 30, 150, 750 }, new[] { 0, 25, 125, 600 }, new[] { 0, 25, 100, 500 }, new[] { 0, 25, 100, 500 } },
                Values = new[] { 2, 3, 5, 8, 10, 15, 20, 25, 50, 100, 250, 1000, 2500 }, ValueWeights = new[] { 34, 22, 15, 9, 7, 5, 3.5, 2.4, 1.3, .5, .15, .03, .008 }
            },
            25 => new PirateSlot
            {
                Name = "Korsan Koyu", Tagline = "Üç harita parçası bir sandık açar", MaxWin = 10000, Volatility = 5, Lines = SlotGame.Lines3,
                Symbols = new[] { "Kaptan", "Papağan", "Kalyon", "Top", "Rom Fıçısı", "Pusula", "As", "Papaz", "Kız", "Vale", "On", "Korsan Bayrağı", "Hazine Sandığı", "Harita Parçası" },
                Regular = 11, Wild = 11, Scatter = 12, Special = 13, Knob = new[] { 0.29277, 0.03752, 0.10862 },
                Pays = new[] { new[] { 20, 200, 800, 4000 }, new[] { 0, 150, 500, 2500 }, new[] { 0, 125, 400, 2000 }, new[] { 0, 100, 250, 1200 }, new[] { 0, 75, 200, 1000 }, new[] { 0, 60, 150, 800 },
                    new[] { 0, 30, 80, 400 }, new[] { 0, 25, 60, 300 }, new[] { 0, 20, 50, 250 }, new[] { 0, 15, 40, 200 }, new[] { 0, 10, 30, 150 } },
                Values = new[] { 3, 5, 8, 10, 15, 25, 50, 100, 500 }, ValueWeights = new[] { 30, 26, 16, 12, 8, 5, 2.2, .7, .05 }
            },
            26 => new NudgeSlot
            {
                Name = "Viking Baltası", Tagline = "Her itiş çarpanı büyütür", MaxWin = 10000, Volatility = 5, Lines = SlotGame.Lines4,
                Symbols = new[] { "Kurt Başı", "Miğfer", "Balta", "Kalkan", "Boynuz Kadeh", "Kızıl Rün", "Mavi Rün", "Yeşil Rün", "Mor Rün", "Turuncu Rün", "Dev Viking", "Uzun Gemi" },
                Regular = 10, Wild = 10, Scatter = 11, Knob = new[] { 0.25966, 0.19415, 0.3476 },
                Pays = new[] { new[] { 0, 200, 800, 3000 }, new[] { 0, 125, 500, 2000 }, new[] { 0, 100, 400, 1500 }, new[] { 0, 80, 300, 1000 }, new[] { 0, 60, 200, 800 },
                    new[] { 0, 25, 100, 400 }, new[] { 0, 25, 100, 400 }, new[] { 0, 20, 75, 300 }, new[] { 0, 15, 60, 250 }, new[] { 0, 15, 60, 250 } }
            },
            27 => new HerdSlot
            {
                Name = "Bozkır Sürüsü", Tagline = "4.096 yol, üst üste bizonlar", MaxWin = 12500, Volatility = 5,
                Symbols = new[] { "Bizon", "Kartal", "Bozkurt", "Geyik", "Yılkı Atı", "Vaşak", "As", "Papaz", "Kız", "Vale", "On", "Dokuz", "Gün Batımı", "Altın Madalyon" },
                Regular = 12, Wild = 12, Scatter = 13, Knob = new[] { 0.1365, 0.0824, 0.10485 },
                Pays = new[] { new[] { 20, 80, 150, 250 }, new[] { 12, 50, 110, 180 }, new[] { 12, 45, 90, 150 }, new[] { 10, 35, 75, 120 }, new[] { 8, 30, 60, 100 }, new[] { 6, 25, 50, 90 },
                    new[] { 4, 12, 30, 60 }, new[] { 4, 12, 30, 60 }, new[] { 3, 10, 25, 50 }, new[] { 3, 10, 20, 40 }, new[] { 2, 8, 20, 40 }, new[] { 2, 8, 20, 40 } }
            },
            28 => new StarSlot
            {
                Name = "Elmas Yıldızı", Tagline = "İki yandan öder, yıldız yeniden çevirir", MaxWin = 5000, Volatility = 2, Lines = Ten,
                Symbols = new[] { "Yedi", "Altın Bar", "Elmas", "Yakut", "Safir", "Zümrüt", "Ametist", "Topaz", "Yıldız", "Kuyruklu Yıldız" },
                Regular = 8, Wild = 8, Scatter = 9, Knob = new[] { 0.00852, 0.07385, 0.11768 },
                Pays = new[] { new[] { 0, 250, 1000, 5000 }, new[] { 0, 150, 600, 2500 }, new[] { 0, 100, 400, 1200 }, new[] { 0, 80, 250, 800 }, new[] { 0, 70, 200, 600 },
                    new[] { 0, 50, 150, 500 }, new[] { 0, 50, 100, 400 }, new[] { 0, 50, 100, 400 } }
            },
            29 => new ClusterSlot
            {
                Name = "Uzay Madencisi", Tagline = "Lazerler satırları siler", Reels = 7, Rows = 7, MaxWin = 10000, Volatility = 4,
                Symbols = new[] { "Halkalı Gezegen", "Uzaylı", "Enerji Küpü", "Mavi Kristal", "Kızıl Gezegen", "Mor Kristal", "Göktaşı", "Roket", "Lazer" },
                Regular = 7, Scatter = 7, Special = 8, ScatterNeed = 3, Lasers = true, Knob = new[] { 0.06711, 0.01326, 0.0324 }, Luckies = new[] { .005 },
                Scale = new[] { 1.5, 1.1, .75, .6, .45, .35, .3 }
            },
            30 => new GoldSlot
            {
                Name = "Zümrüt Ejder", Tagline = "Ejder bütün altınları toplar", Rows = 4, MaxWin = 10000, Volatility = 4, Lines = SlotGame.Lines4, CoinCell = .045, BossChance = .07, Grand = 2000,
                Symbols = new[] { "Kaplumbağa", "Koi Balığı", "Yelpaze", "Nilüfer", "Kâğıt Fener", "Çaydanlık", "As", "Papaz", "Kız", "Vale", "On", "Ejder İncisi", "Altın Sikke", "Zümrüt Ejder" },
                Regular = 11, Wild = 11, Special = 12, Boss = 13, Knob = new[] { 0.41531, 0.05794, 0.06738 },
                Pays = new[] { new[] { 20, 150, 700, 3000 }, new[] { 0, 120, 500, 2000 }, new[] { 0, 100, 400, 1500 }, new[] { 0, 80, 300, 1200 }, new[] { 0, 60, 250, 1000 }, new[] { 0, 50, 200, 800 },
                    new[] { 0, 30, 100, 400 }, new[] { 0, 25, 90, 350 }, new[] { 0, 25, 80, 300 }, new[] { 0, 20, 75, 250 }, new[] { 0, 15, 75, 250 } },
                Values = new[] { 1, 2, 3, 4, 5, 6, 8, 10, 15, 20, 30, 50, 100, 500 },
                ValueWeights = new[] { 18, 18, 14, 11, 10, 7, 6, 5, 3, 2.4, 1.6, .9, .3, .03 },
                SuperValues = new[] { 10, 15, 20, 25, 30, 50, 100, 250, 500 },
                SuperWeights = new double[] { 26, 22, 18, 13, 9, 7, 3, 1, .3 }
            },
            34 => new PotSlot
            {
                Name = "Dört Küp Altın", Tagline = "Dört renkte dört ayrı küp", MaxWin = 15000, Volatility = 4, Lines = SlotGame.Lines3,
                Symbols = new[] { "Yonca Ustası", "Gökkuşağı", "Altın Nal", "Yeşil Şapka", "Arp", "As", "Papaz", "Kız", "Vale", "On", "Dört Yapraklı Yonca", "Yonca Altını", "Mor Küp", "Mavi Küp", "Kırmızı Küp", "Altın Küp" },
                Regular = 10, Wild = 10, Special = 11, Twice = 12, Gather = 13, Secret = 14, Gold = 15, Knob = new[] { 0.24427, 0.077, 0.11659 },
                Pays = new[] { new[] { 30, 200, 1000, 5000 }, new[] { 0, 150, 600, 2500 }, new[] { 0, 120, 400, 1500 }, new[] { 0, 100, 300, 1200 }, new[] { 0, 80, 250, 1000 },
                    new[] { 0, 50, 150, 500 }, new[] { 0, 40, 120, 400 }, new[] { 0, 40, 120, 400 }, new[] { 0, 25, 100, 300 }, new[] { 0, 20, 100, 300 } },
                Values = new[] { 1, 2, 3, 4, 5, 6, 8, 10, 15, 30, 100 }, ValueWeights = new[] { 24, 20, 15, 12, 9, 6, 5, 3.6, 1.6, .7, .1 },
                SuperValues = new[] { 8, 10, 12, 15, 20, 30, 50, 100 }, SuperWeights = new double[] { 26, 22, 17, 14, 10, 6, 3, 1 }
            },
            35 => new GiftSlot
            {
                Name = "Yılbaşı Hediyesi", Tagline = "Hediye açılır, makara jokere döner", MaxWin = 12500, Volatility = 5, Lines = SlotGame.Lines5,
                Symbols = new[] { "Kardan Adam", "Geyik", "Zencefilli Ev", "Eldiven", "Baston Şeker", "As", "Papaz", "Kız", "Vale", "On", "Buz Jokeri", "Kızak Çanı", "Hediye Paketi", "Kutup Yıldızı" },
                Regular = 10, Wild = 10, Scatter = 11, Special = 12, Boost = 13, Knob = new[] { 0.363, 0.12161, 0.19715 },
                Pays = new[] { new[] { 0, 200, 1000, 2000 }, new[] { 0, 150, 750, 1500 }, new[] { 0, 100, 500, 1000 }, new[] { 0, 60, 300, 750 }, new[] { 0, 50, 250, 600 },
                    new[] { 0, 20, 100, 200 }, new[] { 0, 20, 100, 200 }, new[] { 0, 10, 50, 100 }, new[] { 0, 10, 50, 100 }, new[] { 0, 10, 50, 100 } },
                Values = new[] { 1, 2, 3, 4, 5, 8, 10, 15, 25, 50, 100, 200 }, ValueWeights = new[] { 30, 24, 14, 10, 8, 5, 4, 2.2, 1.3, .6, .2, .05 }
            },
            36 => new RivalSlot
            {
                Name = "Gladyatör ve Goril", Tagline = "Arenada kim kazanırsa makara onun", MaxWin = 10000, Volatility = 5, Lines = SlotGame.Lines5,
                Symbols = new[] { "Altın Miğfer", "Goril Maskesi", "Kılıç", "Kalkan", "Muz", "As", "Papaz", "Kız", "Vale", "On", "Arena Jokeri", "Kolezyum", "Kapışma" },
                Regular = 10, Wild = 10, Scatter = 11, Special = 12, Knob = new[] { 0.39426, 0.03167, 0.05258 },
                Pays = new[] { new[] { 0, 200, 1000, 2000 }, new[] { 0, 150, 750, 1500 }, new[] { 0, 100, 500, 1000 }, new[] { 0, 60, 300, 750 }, new[] { 0, 50, 250, 600 },
                    new[] { 0, 20, 100, 200 }, new[] { 0, 20, 100, 200 }, new[] { 0, 10, 50, 100 }, new[] { 0, 10, 50, 100 }, new[] { 0, 10, 50, 100 } },
                Values = new[] { 5, 8, 10, 15, 20, 25, 50, 100 }, ValueWeights = new double[] { 34, 22, 16, 11, 8, 5, 3, 1 },
                ApeValues = new[] { 2, 3, 4, 5, 8, 10 }, ApeWeights = new double[] { 34, 25, 17, 13, 7, 4 }
            },
            37 => new ChilliSlot
            {
                Name = "Acı Biber Fiesta", Tagline = "Pinyata bütün biberleri toplar", MaxWin = 5000, Volatility = 4, Lines = SlotGame.Lines3,
                Symbols = new[] { "Fiesta Maskesi", "Gitar", "Marakas", "Kaktüs", "Acı Sos", "As", "Papaz", "Kız", "Vale", "On", "Joker Biber", "Fiesta Davulu", "Acı Biber", "Pinyata" },
                Regular = 10, Wild = 10, Scatter = 11, Special = 12, Pinata = 13, Knob = new[] { 0.26776, 0.43417, 0.34726 },
                Pays = new[] { new[] { 20, 200, 800, 4000 }, new[] { 0, 150, 500, 2500 }, new[] { 0, 120, 400, 1500 }, new[] { 0, 100, 300, 1200 }, new[] { 0, 75, 200, 1000 },
                    new[] { 0, 30, 100, 400 }, new[] { 0, 25, 80, 300 }, new[] { 0, 20, 75, 250 }, new[] { 0, 15, 60, 200 }, new[] { 0, 10, 50, 150 } },
                Values = new[] { 1, 2, 3, 5, 8, 10, 15, 25, 50, 100, 500 }, ValueWeights = new[] { 34, 24, 15, 10, 6, 4, 2.4, 1.2, .5, .15, .01 },
                SuperValues = new[] { 10, 15, 20, 25, 40, 60, 100, 500 }, SuperWeights = new[] { 34, 24, 16, 11, 8, 5, 1.8, .2 }
            },
            38 => new WaysSlot
            {
                Name = "Falcı Bacı", Tagline = "200.704 yol, kaderin çarkta", Reels = 6, Rows = 8, MaxWin = 5000, Volatility = 5, Tall = new[] { 7, 8, 8, 8, 8, 7 }, WildDoubles = true,
                Symbols = new[] { "Falcı Bacı", "Kristal Küre", "Nazar Tılsımı", "Baykuş", "Sihirli Mum", "As", "Papaz", "Kız", "Vale", "On", "Kahve Fincanı", "Kader Çarkı" },
                Regular = 10, Wild = 10, Scatter = 11, Knob = new[] { 0.02345, 0.17745, 0.29494 },
                Pays = new[] { new[] { 25, 60, 200, 1000 }, new[] { 8, 20, 50, 160 }, new[] { 6, 12, 30, 80 }, new[] { 5, 10, 20, 60 }, new[] { 4, 8, 16, 40 },
                    new[] { 2, 5, 10, 30 }, new[] { 2, 4, 8, 25 }, new[] { 1, 3, 6, 18 }, new[] { 1, 2, 5, 16 }, new[] { 1, 2, 4, 14 } },
                WheelSpins = new[] { 5, 6, 7, 8, 9, 10, 12 }, SpinWeights = new double[] { 16, 18, 18, 18, 12, 11, 7 },
                WheelFactors = new[] { 2, 3, 5, 8, 10, 12, 15, 20, 25 }, FactorWeights = new double[] { 26, 22, 18, 12, 9, 5, 4, 2.5, 1.5 }, SuperFactors = new double[] { 0, 0, 0, 0, 34, 24, 18, 14, 10 }
            },
            39 => new AnywhereSlot
            {
                Name = "Bilge Tanrıça", Tagline = "Her patlama bir mermeri kaldırır", Reels = 6, Rows = 6, MaxWin = 5000, Volatility = 4, Roof = true, Lock = 11,
                Symbols = new[] { "Bilge Baykuş", "Savaş Miğferi", "Altın Kalkan", "Amfora", "Zeytin Dalı", "Yakut", "Safir", "Zümrüt", "Topaz", "Tanrıça", "Bilgelik Küresi", "Mermer Kapak" },
                Regular = 9, Scatter = 9, Special = 10, Extra = AnywhereExtra.Orbs, FreeExtra = .012, SuperExtra = .025, BaseOrb = .0035, Knob = new[] { 0.12308, 0.12269, 0.17867 },
                Pays = new[] { new[] { 1000, 2500, 5000 }, new[] { 250, 1000, 2500 }, new[] { 200, 500, 1500 }, new[] { 150, 200, 1200 }, new[] { 100, 150, 1000 },
                    new[] { 80, 120, 800 }, new[] { 50, 100, 500 }, new[] { 40, 90, 400 }, new[] { 25, 75, 200 } },
                Values = new[] { 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 25, 50, 100, 250, 500 },
                ValueWeights = new[] { 30, 22, 15, 10, 7, 5, 4, 2, 1.6, 1.2, .9, .5, .22, .05, .02 }
            },
            40 => new CloverSlot
            {
                Name = "Kırk Ateş Yonca", Tagline = "Kırk çizgi, sonunda kart ikramiyesi", MaxWin = 4000, Volatility = 3, Lines = SlotGame.Lines40,
                Symbols = new[] { "Alevli Yedi", "Çan", "Karpuz", "Üzüm", "Erik", "Portakal", "Limon", "Kiraz", "Ateş Yoncası", "Altın Yıldız" },
                Regular = 8, Wild = 8, Scatter = 9, Knob = new[] { 0.19196, 0.25895, 0.33335 },
                Pays = new[] { new[] { 5, 100, 500, 2500 }, new[] { 0, 60, 250, 1000 }, new[] { 0, 40, 150, 600 }, new[] { 0, 40, 150, 600 }, new[] { 0, 20, 60, 250 },
                    new[] { 0, 20, 60, 250 }, new[] { 0, 10, 40, 150 }, new[] { 0, 10, 40, 150 } }
            },
            41 => new TikiSlot
            {
                Name = "Tiki Adası", Tagline = "Kazananlar durur, ötekiler yenilenir", MaxWin = 3000, Volatility = 3,
                Symbols = new[] { "Kızıl Tiki", "Mavi Tiki", "Papağan", "Ananas", "Kokteyl", "Hibiskus", "As", "Papaz", "Kız", "Vale", "Yanardağ", "Meşale", "Altın Maske", "Bambu Kapak" },
                Regular = 10, Wild = 10, Scatter = 11, Special = 12, Lock = 13, Knob = new[] { 0.01582, 0.00918, 0.03746 },
                Pays = new[] { new[] { 4, 14, 42, 180 }, new[] { 3, 9, 25, 85 }, new[] { 2, 7, 17, 50 }, new[] { 2, 5, 13, 35 }, new[] { 1, 4, 10, 25 }, new[] { 1, 3, 8, 20 },
                    new[] { 1, 2, 5, 13 }, new[] { 1, 2, 4, 10 }, new[] { 1, 2, 3, 8 }, new[] { 1, 2, 3, 7 } }
            },
            42 => new PortalSlot
            {
                Name = "Ateş Geçidi", Tagline = "Geçitler atladıkça büyür", MaxWin = 10000, Volatility = 5,
                Symbols = new[] { "Alev Kuşu", "Ejder Gözü", "Kor Kristali", "Lav Taşı", "Mavi Alev", "Yeşil Alev", "Mor Alev", "Alev Kapısı", "Geçit" },
                Regular = 7, Scatter = 7, Wild = 8, Knob = new[] { 0.07345, 0.03653, 0.06466 }, Scale = new[] { .5, .35, .25, .2, .14, .1, .09 }
            },
            43 => new TomeSlot
            {
                Name = "Delilik Kitabı", Tagline = "Kitap doldukça delilik artar", MaxWin = 5000, Volatility = 4,
                Symbols = new[] { "Derinlerin Gözü", "Altın Tılsım", "Kafatası Yüzük", "Yılan Kolye", "Mavi Taş", "Yeşil Taş", "Kızıl Taş", "Mor Taş", "Yasak Kitap", "Kadim Mühür" },
                Regular = 8, Wild = 8, Scatter = 9, Knob = new[] { 0.14569, 0.26221, 0.38183 }, Scale = new[] { 1.5, 1, .6, .45, .25, .2, .15, .12 }
            },
            44 => new OutlawSlot
            {
                Name = "Kovboy Tilki", Tagline = "Altıpatlar vurduğunu paraya çevirir", MaxWin = 15000, Volatility = 5,
                Symbols = new[] { "Kovboy Şapkası", "Mahmuzlu Çizme", "Matara", "Kement", "As", "Papaz", "Kız", "Vale", "On", "Şerif Rozeti", "Kovboy Tilki", "Altıpatlar",
                    "Bronz Para", "Gümüş Para", "Altın Para", "Elmas Para", "Uğurlu Yonca", "Para Kesesi" },
                Regular = 9, Wild = 9, Scatter = 10, Special = 11, FirstCoin = 12, Clover = 16, Bag = 17, Knob = new[] { 0.1828, 0.30789, 0.53241 }, Scale = new[] { 1.2, .9, .7, .55, .3, .25, .2, .15, .12 }
            },
            45 => new RollingSlot
            {
                Name = "Yuvarlanan Zarlar", Tagline = "Zar kaç gelirse o kadar joker", MaxWin = 5000, Volatility = 3, Lines = Ten,
                Symbols = new[] { "Uğurlu Yedi", "Altın Fiş", "Maça Ası", "Rulet Topu", "Kiraz", "As", "Papaz", "Kız", "Vale", "On", "Şans Yıldızı", "Joker Zar" },
                Regular = 10, Scatter = 10, Wild = 11, Knob = new[] { 0.18227, 0.02231, 0.02566 },
                Pays = new[] { new[] { 40, 300, 1500, 8000 }, new[] { 0, 200, 800, 4000 }, new[] { 0, 150, 600, 2500 }, new[] { 0, 120, 400, 1500 }, new[] { 0, 100, 300, 1200 },
                    new[] { 0, 50, 150, 600 }, new[] { 0, 40, 120, 500 }, new[] { 0, 30, 100, 400 }, new[] { 0, 25, 80, 300 }, new[] { 0, 20, 75, 250 } }
            },
            46 => new WolfSlot
            {
                Name = "Kurt Gecesi", Tagline = "Altı dolunay, bir uluma", MaxWin = 5000, Volatility = 4, Lines = SlotGame.Lines3,
                Symbols = new[] { "Bizon", "Kartal", "Puma", "Yaban Atı", "As", "Papaz", "Kız", "Vale", "On", "Kurt", "Kızıl Kanyon", "Dolunay" },
                Regular = 9, Wild = 9, Scatter = 10, Special = 11, Knob = new[] { .2105, .64087, .49956 },
                Pays = new[] { new[] { 20, 150, 600, 3000 }, new[] { 0, 120, 450, 2000 }, new[] { 0, 100, 350, 1500 }, new[] { 0, 80, 300, 1200 },
                    new[] { 0, 40, 120, 500 }, new[] { 0, 30, 100, 400 }, new[] { 0, 25, 80, 300 }, new[] { 0, 20, 75, 250 }, new[] { 0, 20, 75, 250 } },
                Values = new[] { 1, 2, 3, 4, 5, 6, 8, 10, 15, 30, 100 }, ValueWeights = new[] { 24, 22, 16, 12, 9, 6, 5, 3.4, 1.8, .7, .12 },
                Giants = new[] { 5, 6, 7, 8, 13, 13, 14, 14, 14, 5, 6.0 }, SuperGiants = new[] { 12, 13, 14, 14, 8, 8, 7, 7, 7, 14, 6.0 }
            },
            47 => new CloverSlot
            {
                Name = "Yirmi Süper Meyve", Tagline = "Sade, hızlı, kart ikramiyeli", MaxWin = 3000, Volatility = 2, Rows = 3, Lines = SlotGame.Lines3, CloverReel = .03, Spins = 8,
                Symbols = new[] { "Kızgın Yedi", "Karpuz", "Üzüm", "Armut", "Portakal", "Limon", "Erik", "Kiraz", "Ateşli Joker", "Yıldız" },
                Regular = 8, Wild = 8, Scatter = 9, Knob = new[] { .19738, .27633, .35672 },
                Pays = new[] { new[] { 10, 200, 1000, 5000 }, new[] { 0, 100, 400, 1500 }, new[] { 0, 100, 400, 1500 }, new[] { 0, 50, 200, 700 }, new[] { 0, 50, 200, 700 },
                    new[] { 0, 25, 80, 300 }, new[] { 0, 25, 80, 300 }, new[] { 0, 20, 75, 250 } }
            },
            48 => new GemsSlot
            {
                Name = "Aztek Taşları", Tagline = "Yandaki makara kazancı çarpar", MaxWin = 5000, Volatility = 3,
                Symbols = new[] { "Yakut", "Safir", "Zümrüt", "Ametist", "Kehribar", "Turkuaz", "Yeşim", "Altın Maske", "Güneş Taşı", "Çarpan Taşı" },
                Regular = 7, Wild = 7, Scatter = 8, Special = 9, Knob = new[] { .10442, .3099, .64485 },
                Pays = new[] { 500, 300, 200, 160, 120, 100, 80, 1000 },
                Values = new[] { 1, 2, 3, 5, 10, 15 }, ValueWeights = new double[] { 62, 20, 9, 5, 3, 1 }, FreeWeights = new double[] { 30, 32, 20, 11, 5, 2 }
            },
            49 => new BookSlot
            {
                Name = "Güneş Kitabı", Tagline = "Kâşif kitabı açar, ikiye katla", MaxWin = 5000, Volatility = 5, Lines = Ten,
                Symbols = new[] { "Kâşif", "Altın Lahit", "Güneş Kuşu", "Bok Böceği", "As", "Papaz", "Kız", "Vale", "On", "Güneş Kitabı" },
                Regular = 9, Wild = 9, Scatter = 9, Knob = new[] { .02674, .17525, .43705 },
                Pays = new[] { new[] { 50, 600, 6000, 50000 }, new[] { 25, 250, 2500, 20000 }, new[] { 20, 150, 750, 7500 }, new[] { 20, 150, 750, 7500 },
                    new[] { 0, 30, 220, 1500 }, new[] { 0, 30, 220, 1500 }, new[] { 0, 25, 150, 1000 }, new[] { 0, 25, 150, 1000 }, new[] { 0, 25, 150, 1000 } },
                ChoiceWeights = new[] { 6, 9, 11, 11, 12.6, 12.6, 12.6, 12.6, 12.6 }, SuperChoice = new double[] { 25, 25, 25, 25, 0, 0, 0, 0, 0 }
            },
            50 => new AnywhereSlot
            {
                Name = "Yıldız Prensesi", Tagline = "Yıldız küreler dileğini katlar", Reels = 6, Rows = 5, MaxWin = 10000, Volatility = 5, Spins = 15,
                Symbols = new[] { "Kalp Kolye", "Güneş Tacı", "Hilal", "Yıldız Asa", "Kırmızı Kristal", "Mor Kristal", "Sarı Kristal", "Yeşil Kristal", "Mavi Kristal", "Yıldız Prensesi", "Dilek Küresi" },
                Regular = 9, Scatter = 9, Special = 10, Extra = AnywhereExtra.Orbs, FreeExtra = .013, SuperExtra = .03, BaseOrb = .0045, Knob = new[] { .1607, .29236, .40936 },
                Pays = new[] { new[] { 1000, 2500, 5000 }, new[] { 250, 1000, 2500 }, new[] { 200, 500, 1500 }, new[] { 150, 200, 1200 }, new[] { 100, 150, 1000 },
                    new[] { 80, 120, 800 }, new[] { 50, 100, 500 }, new[] { 40, 90, 400 }, new[] { 25, 75, 200 } },
                Values = new[] { 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 25, 50, 100, 250, 500 },
                ValueWeights = new[] { 34, 24, 16, 10, 6, 4, 3, 1.6, 1.2, .9, .7, .4, .16, .03, .01 }
            },
            51 => new KennelSlot
            {
                Name = "Vahşi Altın Kasabası", Tagline = "Şerif yıldızları yerinde kalır", MaxWin = 10000, Volatility = 5, Rows = 4, Lines = SlotGame.Lines40, Spins = 8,
                Factors = new[] { 2, 3, 5 }, FactorWeights = new double[] { 56, 32, 12 }, MoreChance = .035,
                Symbols = new[] { "Altıpatlar Kız", "Haydut", "Nişancı", "Banker", "Altın Çuvalı", "Viski Şişesi", "As", "Papaz", "Kız", "Vale", "On", "Şerif Yıldızı", "Gün Batımı" },
                Regular = 11, Wild = 11, Scatter = 12, Knob = new[] { .22011, .03661, .05457 },
                Pays = new[] { new[] { 0, 100, 400, 1250 }, new[] { 0, 75, 250, 900 }, new[] { 0, 60, 175, 700 }, new[] { 0, 50, 125, 500 }, new[] { 0, 40, 100, 350 }, new[] { 0, 30, 75, 250 },
                    new[] { 0, 15, 40, 150 }, new[] { 0, 15, 40, 150 }, new[] { 0, 10, 25, 100 }, new[] { 0, 10, 25, 100 }, new[] { 0, 10, 25, 100 } }
            },
            52 => new WestSlot
            {
                Name = "Ölü ya da Diri", Tagline = "Üç kapı, üç ayrı düello", MaxWin = 20000, Volatility = 5, Lines = Take(SlotGame.Lines3, 9),
                Symbols = new[] { "Şerif Yıldızı", "Altıpatlar Kemeri", "Kovboy Şapkası", "Mahmuzlu Çizme", "Viski Kadehi", "As", "Papaz", "Kız", "Vale", "On", "Aranıyor İlanı", "Çapraz Tüfekler" },
                Regular = 10, Wild = 10, Scatter = 11, Knob = new[] { .3513, .02, .04 }, Packs = new[] { new[] { .02013, .03955 }, new[] { .02353, .04895 }, new[] { .02343, .03816 } },
                Pays = new[] { new[] { 0, 300, 1200, 10000 }, new[] { 0, 200, 800, 5000 }, new[] { 0, 150, 500, 2500 }, new[] { 0, 100, 300, 1500 }, new[] { 0, 80, 250, 1000 },
                    new[] { 0, 40, 120, 500 }, new[] { 0, 40, 120, 500 }, new[] { 0, 30, 100, 400 }, new[] { 0, 25, 80, 300 }, new[] { 0, 25, 80, 300 } }
            },
            53 => new ManorSlot
            {
                Name = "Gece Konağı", Tagline = "Dört ev sahibi, dört gece", MaxWin = 12000, Volatility = 4,
                Symbols = new[] { "Leydi", "Kont", "Yarasa Bey", "Gül Hanım", "Konak", "Eski Kitap", "As", "Papaz", "Kız", "Vale", "On", "Kızıl Mühür", "Aslan Tokmak" },
                Regular = 11, Wild = 11, Scatter = 12, Knob = new[] { .3438, .1, .1 }, Packs = new[] { new[] { .4984, .6409 }, new[] { .4966, .5643 }, new[] { .43752, .3627 }, new[] { .3573, .6464 } },
                Pays = new[] { new[] { 20, 80, 300 }, new[] { 18, 65, 250 }, new[] { 15, 50, 200 }, new[] { 12, 40, 180 }, new[] { 10, 30, 120 }, new[] { 10, 30, 120 },
                    new[] { 6, 18, 60 }, new[] { 6, 16, 50 }, new[] { 5, 14, 45 }, new[] { 4, 12, 40 }, new[] { 4, 12, 40 } }
            },
            54 => new ThroneSlot
            {
                Name = "Gök ile Yeraltı", Tagline = "Tarafını seç, tanrılar çarpışsın", MaxWin = 15000, Volatility = 5, Lines = SlotGame.Lines5,
                Symbols = new[] { "Göklerin Efendisi", "Yeraltının Efendisi", "Yıldırım Mızrağı", "Kanatlı At", "Üç Başlı Köpek", "As", "Papaz", "Kız", "Vale", "On", "Kadim Sütun", "Tanrılar Kapısı", "Çarpışma" },
                Regular = 10, Wild = 10, Scatter = 11, Special = 12, Knob = new[] { .316, .1, .3 }, Packs = new[] { new[] { .0872, .0923 }, new[] { .0688, .1623 } },
                Pays = new[] { new[] { 0, 150, 500, 2000 }, new[] { 0, 120, 400, 1500 }, new[] { 0, 80, 250, 1000 }, new[] { 0, 60, 200, 800 }, new[] { 0, 50, 150, 600 },
                    new[] { 0, 25, 80, 300 }, new[] { 0, 25, 80, 300 }, new[] { 0, 20, 60, 250 }, new[] { 0, 20, 60, 200 }, new[] { 0, 20, 60, 200 } },
                Values = new[] { 2, 3, 4, 5, 8, 10, 15, 25, 50, 100, 200 },
                Weights = new[] { new double[] { 26, 22, 17, 13, 9, 6, 4, 2, .7, 0, 0 }, new double[] { 0, 0, 8, 22, 22, 18, 13, 9, 5, 2, .5 } }
            },
            55 => new WaysSlot
            {
                Name = "Beş Aslan", Tagline = "Dönüşünü ve çarpanını sen seç", Reels = 6, Rows = 7, MaxWin = 10000, Volatility = 4, ScatterNeed = 3,
                Symbols = new[] { "Altın Aslan", "Ejder Davulu", "Altın Balık", "Yeşim Kaplumbağa", "Nilüfer", "As", "Papaz", "Kız", "Vale", "On", "Aslan Maskesi", "Kızıl Fener" },
                Regular = 10, Wild = 10, Scatter = 11, Knob = new[] { .0907, .1, .2 }, SuperStart = 3, SuperWild = .06,
                Packs = new[] { new[] { .2760, .1120 }, new[] { .2919, .1058 }, new[] { .2908, .0772 }, new[] { .2759, .0250 }, new[] { .28, .08 } },
                PackSpins = new[] { 20, 14, 10, 6, 0 }, WildSets = new[] { new[] { 2, 3, 5 }, new[] { 3, 5, 8 }, new[] { 5, 8, 12 }, new[] { 10, 15, 30 } },
                Pays = new[] { new[] { 40, 80, 150, 400 }, new[] { 20, 40, 80, 200 }, new[] { 15, 30, 60, 150 }, new[] { 12, 25, 50, 120 }, new[] { 10, 20, 40, 100 },
                    new[] { 4, 8, 15, 30 }, new[] { 4, 8, 15, 30 }, new[] { 3, 6, 12, 25 }, new[] { 2, 5, 10, 20 }, new[] { 2, 5, 10, 20 } }
            },
            56 => new PiggySlot
            {
                Name = "Zengin Domuzcuk", Tagline = "Az dönüş çok çarpan, çok dönüş az çarpan", MaxWin = 8000, Volatility = 3, Lines = Take(SlotGame.Lines3, 15),
                Symbols = new[] { "Domuz Hanım", "Altın Kumbara", "Spor Araba", "Elmas Yüzük", "Şampanya", "As", "Papaz", "Kız", "Vale", "On", "Domuz Bey", "Para Kesesi" },
                Regular = 10, Wild = 10, Scatter = 11, Knob = new[] { .25, .445, .445 }, Packs = new[] { new[] { .44485, .4448 }, new[] { .4458, .4459 }, new[] { .446, .4464 }, new[] { .4475, .4485 } }, PackSpins = new[] { 24, 16, 12, 8 }, PackFactors = new[] { 2, 3, 4, 6 },
                Pays = new[] { new[] { 10, 200, 700, 4000 }, new[] { 0, 150, 500, 2500 }, new[] { 0, 100, 350, 1500 }, new[] { 0, 80, 250, 1000 }, new[] { 0, 60, 200, 800 },
                    new[] { 0, 30, 100, 400 }, new[] { 0, 30, 100, 400 }, new[] { 0, 25, 80, 300 }, new[] { 0, 20, 60, 250 }, new[] { 0, 20, 60, 250 } }
            },
            57 => new WaysSlot
            {
                Name = "Gergedan Ovası", Tagline = "Üst üste gergedan, büyüyen ova", Reels = 6, Rows = 7, MaxWin = 20000, Volatility = 5, ScatterNeed = 4, StackReel = .05,
                Symbols = new[] { "Gergedan", "Fil", "Timsah", "Suaygırı", "Flamingo", "As", "Papaz", "Kız", "Vale", "On", "Savana Güneşi", "Akasya" },
                Regular = 10, Wild = 10, Scatter = 11, Knob = new[] { .0562, .2757, .1850 }, SuperStart = 3, SuperWild = .06, WildSets = new[] { new[] { 2, 3, 5 } }, Spins = 12,
                Pays = new[] { new[] { 30, 60, 120, 300 }, new[] { 15, 30, 60, 150 }, new[] { 12, 25, 50, 120 }, new[] { 10, 20, 40, 100 }, new[] { 8, 16, 30, 80 },
                    new[] { 4, 8, 15, 30 }, new[] { 4, 8, 15, 30 }, new[] { 3, 6, 12, 25 }, new[] { 2, 5, 10, 20 }, new[] { 2, 5, 10, 20 } }
            },
            58 => new LadderSlot
            {
                Name = "Aztek Merdiveni", Tagline = "Her patlama bir basamak", MaxWin = 5000, Volatility = 4, Lines = SlotGame.Lines3,
                Symbols = new[] { "Güneş Maskesi", "Jaguar Maskesi", "Kartal Maskesi", "Yılan Maskesi", "Kurbağa Maskesi", "Balık Taşı", "Ay Taşı", "Soru Taşı", "Altın Mühür" },
                Regular = 7, Wild = 7, Scatter = 8, Knob = new[] { .1426, .3583, .5441 },
                Pays = new[] { new[] { 0, 125, 625, 6250 }, new[] { 0, 50, 250, 2500 }, new[] { 0, 40, 125, 1250 }, new[] { 0, 25, 50, 500 }, new[] { 0, 10, 25, 190 }, new[] { 0, 10, 20, 125 }, new[] { 0, 10, 15, 100 } }
            },
            59 => new JewelSlot
            {
                Name = "Mücevher Ustası", Tagline = "Beş sürpriz, bir çılgınlık", MaxWin = 10000, Volatility = 5, Tilt = .8, Knob = new[] { .0895, .1051, .2007 },
                Symbols = new[] { "Kızıl Yakut", "Mor Ametist", "Mavi Safir", "Yeşil Zümrüt", "Turuncu Topaz", "Sarı Sitrin", "Pembe Kuvars", "Ustanın Yıldızı", "Altın Külçe" },
                Regular = 7, Wild = 7, Scatter = 8, Scale = new[] { .8, .5, .35, .28, .22, .18, .15 }
            },
            60 => new RabbitSlot
            {
                Name = "Obur Tavşan", Tagline = "Havuç yedikçe büyür", MaxWin = 7500, Volatility = 4, Lines = SlotGame.Lines5,
                Symbols = new[] { "Çiftlik Evi", "Traktör", "Korkuluk", "Süt Güğümü", "Mısır", "Kabak", "Domates", "Bezelye", "Turp", "Tavşan", "Ay Çiçeği", "Havuç" },
                Regular = 9, Wild = 9, Scatter = 10, Special = 11, Knob = new[] { .4191, .03064, .04406 },
                Pays = new[] { new[] { 0, 100, 400, 1500 }, new[] { 0, 80, 300, 1000 }, new[] { 0, 60, 200, 800 }, new[] { 0, 50, 150, 600 }, new[] { 0, 30, 90, 350 }, new[] { 0, 30, 90, 350 }, new[] { 0, 20, 70, 250 }, new[] { 0, 20, 60, 200 }, new[] { 0, 20, 60, 200 } }
            },
            61 => new TouchSlot
            {
                Name = "Altın Dokunuş", Tagline = "Dokunduğu yer altın olur", MaxWin = 5000, Volatility = 5, Lines = SlotGame.Lines3,
                Symbols = new[] { "Kral", "Altın Taç", "Altın Kadeh", "Altın Lir", "Altın Üzüm", "As", "Papaz", "Kız", "Vale", "On", "Altın El", "Hazine Kapısı" },
                Regular = 10, Wild = 10, Scatter = 11, Knob = new[] { .3069, .09815, .11128 },
                Pays = new[] { new[] { 0, 150, 500, 2500 }, new[] { 0, 100, 350, 1500 }, new[] { 0, 80, 250, 1000 }, new[] { 0, 60, 200, 750 }, new[] { 0, 50, 150, 500 },
                    new[] { 0, 25, 80, 300 }, new[] { 0, 25, 80, 300 }, new[] { 0, 20, 60, 250 }, new[] { 0, 20, 60, 200 }, new[] { 0, 20, 60, 200 } }
            },
            62 => new GiantSlot
            {
                Name = "Dev Meyveler", Tagline = "Meyve büyür, kazanç büyür", MaxWin = 5000, Volatility = 3, Lines = SlotGame.Lines5,
                Symbols = new[] { "Yedi", "Karpuz", "Üzüm", "Çilek", "Portakal", "Limon", "Erik", "Kiraz", "Yıldız", "Çan" },
                Regular = 8, Wild = 8, Scatter = 9, Knob = new[] { .3135, .3115, .4393 },
                Pays = new[] { new[] { 0, 135, 540, 2025 }, new[] { 0, 80, 270, 1080 }, new[] { 0, 80, 270, 1080 }, new[] { 0, 55, 160, 675 }, new[] { 0, 40, 110, 405 }, new[] { 0, 40, 110, 405 }, new[] { 0, 25, 80, 270 }, new[] { 0, 25, 80, 270 } }
            },
            63 => new StickSlot
            {
                Name = "Yapışkan İkili", Tagline = "Eşleşen kalır, ötekiler döner", MaxWin = 10000, Volatility = 4, Lines = Take(SlotGame.Lines4, 10),
                Symbols = new[] { "Sakız Makinesi", "Kırmızı Kasetçalar", "Paten", "Oyun Kolu", "Diskotek Topu", "Gazoz", "Hamburger", "Patates", "Dondurma", "Yapışkan El", "Balon Sakız" },
                Regular = 9, Wild = 9, Scatter = 10, Knob = new[] { .2212, .5298, .8356 },
                Pays = new[] { new[] { 0, 25, 100, 600 }, new[] { 0, 20, 80, 400 }, new[] { 0, 15, 60, 300 }, new[] { 0, 10, 50, 200 }, new[] { 0, 10, 30, 120 }, new[] { 0, 5, 20, 80 }, new[] { 0, 5, 20, 80 }, new[] { 0, 5, 15, 60 }, new[] { 0, 5, 15, 60 } }
            },
            64 => new TrainSlot
            {
                Name = "Para Treni", Tagline = "Vagonlar dolar, yük katlanır", Rows = 4, MaxWin = 20000, Volatility = 5, Lines = SlotGame.Lines4,
                Symbols = new[] { "Soyguncu Hanım", "Kasa Ustası", "Dinamitçi", "Tek Göz", "As", "Papaz", "Kız", "Vale", "On", "Makinist", "Altın Bilet", "Para Çuvalı", "Toplayan", "Katlayan", "Nişancı", "Kondüktör" },
                Regular = 9, Wild = 9, Scatter = 10, Special = 11, Knob = new[] { .3031, .09727, .08447 },
                Values = new[] { 1, 2, 3, 5, 8, 10, 25, 50, 100 }, ValueWeights = new[] { 40, 26, 16, 9, 4.5, 3, 1, .4, .1 },
                Pays = new[] { new[] { 0, 150, 600, 2250 }, new[] { 0, 120, 450, 1500 }, new[] { 0, 90, 300, 1200 }, new[] { 0, 75, 225, 900 },
                    new[] { 0, 40, 120, 450 }, new[] { 0, 40, 120, 450 }, new[] { 0, 30, 90, 375 }, new[] { 0, 30, 90, 300 }, new[] { 0, 30, 90, 300 } }
            },
            65 => new SharkSlot
            {
                Name = "Köpekbalığı Dalışı", Tagline = "Yosunun altında ne var?", MaxWin = 20000, Volatility = 5, Lines = SlotGame.Lines4,
                Symbols = new[] { "Mavi Köpekbalığı", "Çekiçbaş", "Benekli Köpekbalığı", "Testere Balığı", "Dalgıç Kaskı", "Oksijen Tüpü", "Palet", "Sualtı Kamerası", "Büyük Beyaz", "Su Mayını", "Altın Köpekbalığı", "Yosun" },
                Regular = 8, Wild = 8, Scatter = 9, Special = 10, Lock = 11, Knob = new[] { .12534, .03659, .06549 },
                Values = new[] { 1, 2, 3, 5, 10, 15, 25, 50, 100, 250, 500 }, ValueWeights = new[] { 50, 24, 12, 7, 3.6, 1.6, 1, .5, .2, .06, .02 },
                Pays = new[] { new[] { 0, 100, 400, 2000 }, new[] { 0, 80, 300, 1200 }, new[] { 0, 60, 250, 1000 }, new[] { 0, 50, 200, 800 }, new[] { 0, 25, 80, 300 }, new[] { 0, 20, 70, 250 }, new[] { 0, 20, 60, 200 }, new[] { 0, 15, 50, 150 } }
            },
            66 => new CakeSlot
            {
                Name = "Beyaz Tavşan", Tagline = "Pasta yiyen makara uzar", MaxWin = 13000, Volatility = 5,
                Symbols = new[] { "Kupa Kraliçesi", "Şapkacı", "Sırıtan Kedi", "Uykucu Fare", "Çaydanlık", "As", "Papaz", "Kız", "Vale", "On", "Beyaz Tavşan", "Cep Saati", "Pasta" },
                Regular = 10, Wild = 10, Scatter = 11, Special = 12, Knob = new[] { .21293, .18597, .13061 },
                Pays = new[] { new[] { 40, 100, 300 }, new[] { 25, 60, 160 }, new[] { 20, 50, 130 }, new[] { 15, 40, 100 }, new[] { 12, 30, 80 }, new[] { 6, 14, 35 }, new[] { 6, 14, 35 }, new[] { 5, 12, 30 }, new[] { 4, 10, 25 }, new[] { 4, 10, 25 } }
            },
            67 => new RaccoonSlot
            {
                Name = "Rakun Soyguncu", Tagline = "Gökkuşağı altını paraya çevirir", MaxWin = 10000, Volatility = 5, Tilt = .8,
                Symbols = new[] { "Mücevher Kutusu", "Fötr Şapka", "El Feneri", "Maymuncuk", "As", "Papaz", "Kız", "Vale", "Rakun", "Gökkuşağı", "Para", "Yonca", "Altın Çömlek" },
                Regular = 8, Scatter = 8, Special = 9, Knob = new[] { .20177, .16486, .42298 }, Scale = new[] { .8, .5, .35, .28, .16, .16, .12, .12 },
                Values = new[] { 1, 2, 3, 4, 5, 10, 15, 20, 25, 50, 100, 250, 500 }, ValueWeights = new[] { 40, 24, 14, 8, 6, 3.4, 1.6, 1, .8, .5, .16, .04, .01 }
            },
            68 => new SnakeSlot
            {
                Name = "Yılan Meydanı", Tagline = "Yedikçe uzar, uzadıkça kazandırır", MaxWin = 10000, Volatility = 4, Lines = SlotGame.Lines5,
                Symbols = new[] { "Şövalye", "Altın Miğfer", "Kalkan", "Çapraz Kılıç", "Meşale", "As", "Papaz", "Kız", "Vale", "On", "Yılan", "Meydan Kapısı", "Fare" },
                Regular = 10, Wild = 10, Scatter = 11, Special = 12, Knob = new[] { .33015, .1534, .27997 },
                Pays = new[] { new[] { 0, 200, 800, 3000 }, new[] { 0, 160, 600, 2000 }, new[] { 0, 120, 400, 1600 }, new[] { 0, 100, 300, 1200 }, new[] { 0, 80, 240, 1000 },
                    new[] { 0, 50, 160, 600 }, new[] { 0, 50, 160, 600 }, new[] { 0, 40, 120, 500 }, new[] { 0, 40, 120, 400 }, new[] { 0, 40, 120, 400 } }
            },
            69 => new BankSlot
            {
                Name = "Banka Soygunu", Tagline = "Kasa açılır, hepsi aynı çıkar", MaxWin = 20000, Volatility = 5,
                Symbols = new[] { "Soyguncu Reis", "Çilingir", "Şoför", "Pırlanta", "Altın Saat", "As", "Papaz", "Kız", "Vale", "On", "Para Destesi", "Banka", "Altın Külçe", "Kasa Kapısı" },
                Regular = 10, Wild = 10, Scatter = 11, Special = 12, Lock = 13, Knob = new[] { .30468, .11494, .12987 },
                Pays = new[] { new[] { 30, 60, 120, 300 }, new[] { 15, 30, 60, 150 }, new[] { 12, 25, 50, 120 }, new[] { 10, 20, 40, 100 }, new[] { 8, 16, 30, 80 },
                    new[] { 4, 8, 15, 30 }, new[] { 4, 8, 15, 30 }, new[] { 3, 6, 12, 25 }, new[] { 2, 5, 10, 20 }, new[] { 2, 5, 10, 20 } }
            },
            _ => new HiveSlot
            {
                Name = "Arı Kovanı", Tagline = "Kovan doldukça arılar yapışır", MaxWin = 7500, Volatility = 4, Lines = SlotGame.Lines4,
                Symbols = new[] { "Kraliçe Arı", "Ayı", "Bal Kavanozu", "Ayçiçeği", "Uğur Böceği", "As", "Papaz", "Kız", "Vale", "On", "Arı", "Kovan" },
                Regular = 10, Wild = 10, Scatter = 11, Knob = new[] { .28742, .04092, .07234 },
                Pays = new[] { new[] { 0, 150, 600, 2250 }, new[] { 0, 120, 450, 1500 }, new[] { 0, 90, 300, 1200 }, new[] { 0, 75, 225, 900 }, new[] { 0, 60, 180, 750 },
                    new[] { 0, 40, 120, 450 }, new[] { 0, 40, 120, 450 }, new[] { 0, 30, 90, 375 }, new[] { 0, 30, 90, 300 }, new[] { 0, 30, 90, 300 } }
            }
        };

        static readonly int[][] Ten = Take(SlotGame.Lines3, 10);
        static int[][] Take(int[][] lines, int n) { var a = new int[n][]; System.Array.Copy(lines, a, n); return a; }
    }
}
