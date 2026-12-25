using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Okey.Core;

namespace Okey.Game
{
    // Oyun rehberi: her oyuna ilk oturuşta açılan, sayfa sayfa resimli kitapçık.
    // Solda görsel (Resources/Rehber/g{oyun}_{sayfa}), sağda başlık ve anlatım. Duraklat menüsünden yeniden açılır.
    public sealed partial class Interface
    {
        internal readonly struct GuidePage
        {
            public readonly string Title, Body;
            public GuidePage(string title, string body) { Title = title; Body = body; }
        }

        static readonly string[] GuideNames =
        {
            "Okey 101", "Pişti", "Yirmibir", "Texas Hold'em Poker", "Rulet", "Batak",
            "King", "Pis Yedili", "Konken", "Büyük Zar", "Barbut", "Tavla", "Türk Daması", "Satranç", "Dart", "Bilardo",
            "Tombala", "Kızma Birader", "Blöf", "Bilek Güreşi", "Amiral Battı"
        };

        internal static readonly GuidePage[][] Guides =
        {
            // 0 · Okey 101
            new GuidePage[]
            {
                new("Masaya hoş geldin",
                    "Okey 101 dört kişiyle oynanır. Torbada 106 taş vardır: dört renk (kırmızı, sarı, mavi, siyah), her renkte 1'den 13'e ikişer taş ve iki sahte okey.\n\n" +
                    "Amacın ıstakandaki taşları perlere dizip elini açmak, sonra da elindeki bütün taşları bitirmektir.\n\n" +
                    "Puanlar düşük olan kazanır: maç sonunda toplamı en az olan masanın birincisidir."),
                new("Gösterge ve okey",
                    "Dağıtımdan sonra ortada bir taş açılır: buna gösterge denir.\n\n" +
                    "Okey, göstergenin aynı renkte bir üstüdür. Gösterge kırmızı 7 ise okey kırmızı 8'dir; gösterge 13 ise okey aynı rengin 1'idir.\n\n" +
                    "Okey joker gibidir, istediğin taşın yerine geçer. Sahte okey ise okeyin kendisinin yerini tutar."),
                new("Perler: seri ve grup",
                    "Seri: aynı renkten en az üç ardışık taş. Örnek: mavi 4-5-6-7. Seri 13'te biter; 12-13-1 geçerli değildir.\n\n" +
                    "Grup: aynı sayının farklı renkleri, üç ya da dört taş. Örnek: kırmızı 9, sarı 9, siyah 9.\n\n" +
                    "Bir perde aynı renkten iki taş olamaz. Okey eksik olan taşın yerine konabilir."),
                new("Eli açmak: 101 ya da en az 5 çift",
                    "Elini açmak için indirdiğin perlerin taş değerleri toplamı en az 101 olmalı. Taşın üstündeki sayı kadar puan sayılır; okey yerine geçtiği taşın değerini alır.\n\n" +
                    "Diğer yol: aynı renk ve aynı sayıdan en az 5 çift ile çiftten açmak. Bir elde ikisi birden olmaz: perle açan çift, çiftle açan per indiremez.\n\n" +
                    "Eli açtıktan sonraki turlarda masadaki perlere uygun taşları işleyebilirsin."),
                new("Sıran gelince",
                    "1. Ortadan bir taş çek ya da solundaki oyuncunun attığı son taşı al.\n" +
                    "2. İstersen elini aç ya da masadaki perlere taş işle.\n" +
                    "3. Sağına bir taş at; taş atmadan sıra geçmez.\n\n" +
                    "Soldan aldığın taşı o tur bir perde kullanmalısın. Kullanmayacaksan, henüz bir şey indirmediysen taşı geri koyup ortadan çekebilirsin.\n\n" +
                    "Dağıtıcının sağındaki oyuncu 22 taşla başlar: çekmeden oynar, eli yetiyorsa hemen açabilir.\n\n" +
                    "Deste bitince el biter. Yalnız son atılan taş sıradaki oyuncunun işine yarıyorsa onu alıp oynayabilir."),
                new("Puanlar ve cezalar",
                    "Biten oyuncu −101 yazar. Okey atarak ya da elden (tek seferde) biterse −202 yazar, ötekilerin puanı iki katına çıkar.\n\n" +
                    "Elini açmayan +202 yazar. Açan oyuncu elinde kalan taşların toplamını yazar; elde kalan okey 101 sayılır.\n\n" +
                    "Cezalı masada okey atmak ya da masadaki bir pere işlenecek taşı (işlek) atmak +101 yazdırır. Attığın taşı sağındaki alıp elini açarsa taşın 10 katını yazarsın: 2 için 20, 13 için 130. Çiftten açanın cezaları iki katıdır. Bitiş taşı cezasızdır."),
                new("Kural seti",
                    "Masayı kuran iki kural setinden birini seçer.\n\n" +
                    "Yaygın: işlek cezası masadaki her per içindir. Okeyle ya da elden bitiş ötekilerin puanını katlar.\n\n" +
                    "Ev Kuralları: işlek cezası yalnızca sağındakinin perlerine bakar, bitiş katlamaz. Masadaki perden aldığın okeyi her iki kural setinde de elinde tutabilirsin."),
                new("Kontroller",
                    "Sol tık: taşı al, bırak, at ya da işle. Taşa 2 sn basılı tut: ters çevir.\n" +
                    "G / H: ıstakayı perlere ya da çiftlere göre diz (yardımlı masada).\n" +
                    "Ctrl + sol tık: çoklu taş seç · F: seçili taşları indir / işle · V: yere ser.\n" +
                    "Boşluk: kuş bakışı · Shift: yakınlaş, atık yığınlarını aç · Alt: etrafa bak.\n" +
                    "Tab: puan tablosu · K: el sonunu onayla · Esc: oyun menüsü.\n\n" +
                    "Bu kitapçığa Esc menüsündeki \"Nasıl Oynanır?\" düğmesinden yeniden bakabilirsin."),
            },
            // 1 · Pişti
            new GuidePage[]
            {
                new("Pişti masası",
                    "Pişti 52'lik desteyle iki kişi karşılıklı ya da dört kişi eşli oynanır.\n\n" +
                    "Yere dört kart konur: üçü kapalı, en üstteki açık. Herkese dörder kart dağıtılır; eller bitince deste bitene kadar yeniden dörder kart gelir.\n\n" +
                    "Kurucu hedefi seçer: 51, 101 ya da 151 sayı. Hedefi geçip önde olan taraf maçı alır."),
                new("Yığını almak",
                    "Sırayla elinden bir kart atarsın.\n\n" +
                    "Attığın kart yerdeki en üst kartla aynı sayıdaysa bütün yığını alırsın.\n\n" +
                    "Vale her zaman yığını alır; bu yüzden Valeyi kalabalık bir yığına saklamak iyi bir hamledir.\n\n" +
                    "Deste bitince yerde kalan kartlar son yığını alan tarafa gider."),
                new("Pişti!",
                    "Yerde tek kart varken aynı sayıyı atarsan pişti yaparsın: 10 sayı.\n\n" +
                    "Yerde tek Vale varken Vale atarsan Vale piştisi olur: 20 sayı.\n\n" +
                    "Pişti olunca masada kıvılcım patlar, ekranda kutlama bandı çıkar."),
                new("Kart puanları",
                    "As: 1 sayı · Vale: 1 sayı\n" +
                    "Sinek 2'li: 2 sayı\n" +
                    "Karo 10'lu: 3 sayı\n" +
                    "En çok kartı toplayan taraf: +3 sayı (eşitlikte kimse almaz)\n\n" +
                    "El sonunda aldığın kartların puanı, piştiler ve çoğunluk bonusu toplanır."),
                new("Kontroller",
                    "Elindeki kartlar sana dönük durur. Atmak istediğin karta bakıp sol tıkla.\n\n" +
                    "Boşluk: kuş bakışı · Shift: yakınlaş · Alt basılı: etrafa bak.\n" +
                    "Tab: puan tablosu · T: sözler · Enter: sohbet · Esc: oyun menüsü."),
            },
            // 2 · Yirmibir
            new GuidePage[]
            {
                new("Krupiyeye karşı",
                    "Yirmibir'de (blackjack) masadaki oyunculara karşı değil, krupiyeye karşı oynarsın.\n\n" +
                    "Amaç elindeki kartların toplamını 21'i geçmeden krupiyeden yüksek tutmaktır. 21'i geçen \"patlar\" ve bahsini kaybeder.\n\n" +
                    "Altı desteyle oynanır; masada en çok dört oyuncu vardır."),
                new("Kartların değeri",
                    "2'den 10'a kadar kartlar üstlerinde yazan kadar sayılır.\n" +
                    "Vale, Kız ve Papaz 10 sayılır.\n" +
                    "As 1 ya da 11 sayılır; hangisi işine geliyorsa.\n\n" +
                    "İlk iki kartın As ve 10'luk bir kartsa \"blackjack\" yaptın: bahsinin 1,5 katını kazanırsın (3:2)."),
                new("Hamleler",
                    "Kart Çek: bir kart daha al.\n" +
                    "Dur: elindeki toplamla kal.\n" +
                    "İkiye Katla: bahsini ikiye katla, tek bir kart daha al ve dur.\n" +
                    "Böl: iki aynı kartı ayrı ellere böl (en çok 4 el).\n" +
                    "Sigorta: krupiyenin açık kartı As ise, blackjack'e karşı yarım bahisle sigorta yaptır (2:1 öder)."),
                new("Krupiye nasıl oynar?",
                    "Herkes oynadıktan sonra krupiye kapalı kartını açar.\n\n" +
                    "Krupiye 16 ve altında kart çekmek, 17 ve üstünde durmak zorundadır.\n\n" +
                    "Krupiye patlarsa elinde kalan herkes kazanır. Toplamın krupiyeden yüksekse bahsin kadar kazanırsın; eşitse bahsin geri verilir."),
                new("Bahis koymak",
                    "Alttaki çubuktan bahis miktarını seç: çubuğu sürükle ya da kutuya yaz. En az masa limiti, en çok cüzdanındaki para kadar koyabilirsin.\n\n" +
                    "Önündeki bahis halkasına sol tık fiş koyar, sağ tık geri alır. Hazır olunca \"Dağıt\"a bas.\n\n" +
                    "1-5 tuşları hamle düğmelerinin kısayoludur. Alt basılı: etrafa bak."),
            },
            // 3 · Poker
            new GuidePage[]
            {
                new("Texas Hold'em",
                    "Herkese iki kapalı kart dağıtılır. Ortaya beş ortak kart açılır.\n\n" +
                    "Kendi iki kartınla ortadaki beş karttan en iyi beşli eli kuran potu alır.\n\n" +
                    "Limitsiz oynanır: sıran gelince istediğin kadar artırabilirsin, hatta bütün fişlerini sürebilirsin (all-in)."),
                new("El sıralaması",
                    "En güçlüden en zayıfa:\n" +
                    "1. Floş Royal (aynı renk 10-J-Q-K-A)\n2. Sıralı Floş\n3. Kare (dört aynı)\n4. Full (üçlü + ikili)\n5. Floş (beş aynı renk)\n" +
                    "6. Kent (beş sıralı)\n7. Üçlü\n8. Döper (iki çift)\n9. Per (bir çift)\n10. Yüksek kart"),
                new("Bahis turları",
                    "Küçük ve büyük kör oyunu başlatır. Sonra dört tur bahis yapılır:\n" +
                    "• Kartlar dağıtılınca\n• Flop: ortaya 3 kart\n• Turn: 4. kart\n• River: 5. kart\n\n" +
                    "Her turda Pas, Gör, Artır ya da Çekil diyebilirsin. Son turdan sonra kalanlar kartlarını açar."),
                new("Nakit masa ve turnuva",
                    "Nakit masada istediğin zaman kalkar, kazancını cüzdanına alırsın.\n\n" +
                    "Turnuvada herkes aynı fişle başlar, körler her 6 elde artar. Fişi biten masadan düşer; dört ve daha fazla kişide ödül 65/35 paylaşılır.\n\n" +
                    "Büyük kör, masa limitinin beşte biridir."),
                new("Kontroller",
                    "Hamle düğmeleri alttaki çubuktadır; 1-5 tuşları kısayoldur.\n\n" +
                    "Artırırken miktarı çubukla sürükleyerek ya da kutuya yazarak seç.\n\n" +
                    "Alt basılı: etrafa bak · Enter: sohbet · Esc: oyun menüsü."),
            },
            // 4 · Rulet
            new GuidePage[]
            {
                new("Avrupa ruleti",
                    "Çarkta 0'dan 36'ya 37 sayı vardır; tek sıfırlıdır. Krupiye topu çarka atar, top hangi sayıda durursa o sayı kazanır.\n\n" +
                    "Bahisler büyük ortak halıya konur. Her oyuncunun fiş rengi farklıdır, böylece kimin fişi olduğu belli olur."),
                new("Bahisler ve ödemeler",
                    "Tek sayı: 35'e 1 · İkili (iki komşu sayı): 17'ye 1\n" +
                    "Sıra (üç sayı): 11'e 1 · Köşe (dört sayı): 8'e 1\n" +
                    "İlk dört (0-1-2-3): 8'e 1 · Altılı: 5'e 1\n" +
                    "Düzine ya da sütun: 2'ye 1\n" +
                    "Kırmızı/Siyah, Tek/Çift, 1-18/19-36: 1'e 1\n\n" +
                    "Top 0'a düşerse sıfırı kapsamayan bahisler kaybeder."),
                new("Fiş koymak",
                    "Alttaki çubuktan fiş miktarını seç.\n\n" +
                    "Bir sayının ortasına tıklarsan o sayıya, iki sayının sınırına tıklarsan ikiliye, dört sayının birleştiği köşeye tıklarsan köşeye oynarsın.\n\n" +
                    "Sağ tık son fişini geri alır. \"Tekrarla\" önceki turun bahislerini yeniden koyar."),
                new("Sonuç",
                    "Çark dururken top yavaşlar ve bir cebe düşer. Kazanan sayının üstüne işaret konur, ekranda sonuç belirir.\n\n" +
                    "Çarkın yanındaki tabela son çıkan sayıları gösterir.\n\n" +
                    "Kazançlar fiş olarak önüne gelir, kaybeden fişleri krupiye toplar."),
            },
            // 5 · Batak
            new GuidePage[]
            {
                new("Batak masası",
                    "Dört kişi, 52 kart; herkese 13 kart dağıtılır. Her turda herkes bir kart atar, en büyük kartı atan levhayı (eli) alır.\n\n" +
                    "Kurucu çeşidi seçer: İhaleli Tekli, İhaleli Eşli, Gömmeli ya da Koz Maça. Maç 5, 11 ya da 21 el sürer; en çok puanı toplayan kazanır."),
                new("İhale",
                    "Dağıtımdan sonra herkes kaç levha alacağını söyler. Tekli oyunda ihale en az 5, eşlide en az 7'dir.\n\n" +
                    "En yüksek ihaleyi veren kozu seçer ve ilk kartı atar.\n\n" +
                    "İhaleyi tutturan aldığı levha kadar artı yazar; tutturamayan ihale kadar eksi yazar."),
                new("Oynama kuralları",
                    "Açılan renge uymak zorundasın; elinde o renkten varsa onu atarsın.\n\n" +
                    "Yerdekinden büyük kartın varsa yükseltmek zorundasın.\n\n" +
                    "O renkten hiç yoksa koz atmak zorundasın. Koz kırılmadan (biri koz atmadan) koz açılmaz."),
                new("Gömmeli ve Koz Maça",
                    "Gömmeli: ihaleyi alan ortadaki 4 kartı eline alır, sonra istemediği 4 kartı gömer.\n\n" +
                    "Koz Maça: koz her zaman maçadır, ihale yoktur. Herkes kaç levha alacağını söyler, söylediğini tutturmaya çalışır."),
                new("Kontroller",
                    "Elindeki kart yelpazesinden atmak istediğine sol tıkla. Gömmede kartları seç, sağ tık seçimi bırakır.\n\n" +
                    "İhale, koz ve diğer seçimler alttaki çubuktadır.\n\n" +
                    "Alt basılı: etrafa bak · Tab: puanlar · Esc: oyun menüsü."),
            },
            // 6 · King
            new GuidePage[]
            {
                new("King masası",
                    "Dört kişi, 52 kart, 20 el oynanır. Her el başında sırası gelen oyuncu o elde ne oynanacağını seçer.\n\n" +
                    "Her oyuncunun 3 ceza ve 2 koz seçme hakkı vardır. Bir ceza oyunu maç boyunca en çok iki kez oynanabilir."),
                new("Ceza oyunları",
                    "El Almaz: aldığın her levha −50\n" +
                    "Kupa Almaz: aldığın her kupa −30\n" +
                    "Erkek Almaz: her Papaz ve Vale −60\n" +
                    "Kız Almaz: her Kız −100\n" +
                    "Rıfkı: Kupa Papazı −320\n" +
                    "Son İki: son iki levhanın her biri −180\n\n" +
                    "Yerdeki renk sende yoksa ceza kartını atmak zorundasın: Kupa Almaz'da kupa, Kız Almaz'da kız gibi."),
                new("Koz oyunu",
                    "Koz seçen oyuncu koz rengini belirler. Aldığın her levha +50 yazar.\n\n" +
                    "Renge uymak zorunludur. Renk yoksa koz atmalısın.\n\n" +
                    "Cezalarda amaç kötü kartları almamak, kozda ise olabildiğince çok levha toplamaktır."),
                new("Kontroller",
                    "Oyun seçimi alttaki çubuktan yapılır.\n\n" +
                    "Atacağın karta sol tıkla.\n\n" +
                    "Alt basılı: etrafa bak · Tab: puanlar · Esc: oyun menüsü."),
            },
            // 7 · Pis Yedili
            new GuidePage[]
            {
                new("Pis Yedili",
                    "Amaç elindeki kartları ilk bitirmektir.\n\n" +
                    "Sıran gelince yerdeki karta aynı renkten ya da aynı sayıdan bir kart atarsın. Atacak kartın yoksa desteden çekersin.\n\n" +
                    "Eli bitiren dışındakiler elinde kalan kartları ceza yazar."),
                new("Özel kartlar",
                    "7: sıradaki oyuncu 3 kart çeker. Elinde 7 varsa üstüne 7 atıp cezayı büyütür ve bir sonrakine aktarır.\n" +
                    "8 ve As: sıradaki oyuncu atlanır (Ev Kuralları'nda yalnızca 8).\n" +
                    "10: oyunun yönü değişir.\n" +
                    "Vale: her kartın üstüne atılır; atan oyuncu yeni rengi seçer."),
                new("Elenme",
                    "Her el sonunda ceza puanları toplanır.\n\n" +
                    "Toplamı 101'i geçen oyuncu elenir.\n\n" +
                    "Masada son kalan oyuncu maçı ve potu kazanır."),
                new("Kontroller",
                    "Atacağın karta sol tıkla, desteye tıklayınca kart çekersin.\n\n" +
                    "Vale atınca rengi alttaki çubuktan seç.\n\n" +
                    "Alt basılı: etrafa bak · Tab: puanlar · Esc: oyun menüsü."),
            },
            // 8 · Konken
            new GuidePage[]
            {
                new("Konken",
                    "İki deste ve 4 jokerle oynanır, herkese 14'er kart dağıtılır.\n\n" +
                    "Okeydeki gibi perler kurulur: aynı renk sıralı kartlar (seri) ya da aynı sayının farklı renkleri (grup). Joker her kartın yerine geçer."),
                new("Sıran gelince",
                    "Desteden bir kart çek ya da yerdeki son kartı al. Yerden aldığın kartı o el kullanmak zorundasın.\n\n" +
                    "Sonra bir kartı yere at."),
                new("Açmak ve işlemek",
                    "İlk açılış için indirdiğin perlerin toplamı en az 51 olmalı.\n\n" +
                    "Açtıktan sonra yeni perler koyabilir, masadaki perlere de kart işleyebilirsin.\n\n" +
                    "Elindeki bütün kartları bitiren eli kazanır."),
                new("Ceza ve elenme",
                    "Eli bitiren dışındakiler elinde kalan kartların toplamını ceza yazar; hiç açmayan iki katını (en çok 100) yazar.\n\n" +
                    "Deste bitince yerdeki kartlar karılıp yeniden deste olur.\n\n" +
                    "Toplamı 101'i geçen elenir; son kalan maçı alır."),
                new("Kontroller",
                    "Kartlara sol tıkla seç; sağ tık seçimi bırakır. Desteye ya da yere tıklayınca çeker ya da alırsın.\n\n" +
                    "Per Ayır, Aç, Per Koy ve At düğmeleri alttaki çubuktadır. Seçili kartla bir pere tıklarsan işlersin."),
            },
            // 9 · Büyük Zar
            new GuidePage[]
            {
                new("Büyük Zar",
                    "Masadaki herkes sırayla iki zar atar.\n\n" +
                    "En büyük toplamı atan potu alır.\n\n" +
                    "Berabere kalırsanız yalnızca berabere kalanlar yeniden atar."),
                new("Pot",
                    "Maç başında herkesten masa bahsi alınır; kasa yoktur, kazanan hepsini alır.\n\n" +
                    "Zarlar gerçekten yuvarlanır; durunca her zarın üstünde sayısı kısa süre görünür."),
                new("Kontroller",
                    "Sıran gelince sol tık, Enter ya da \"Zar At\" düğmesiyle atarsın.\n\n" +
                    "Alt basılı: etrafa bak · Esc: oyun menüsü."),
            },
            // 10 · Barbut
            new GuidePage[]
            {
                new("Barbut",
                    "Oyuncular sırayla iki zar atar. Atılan zara göre ya kazanırsın, ya yanarsın ya da sıra geçer.\n\n" +
                    "Maç başında herkesten masa bahsi alınır; kazanan potun hepsini alır."),
                new("Kazandıran ve yakan zarlar",
                    "Kazandırır: 6-6 (düşeş), 5-5 (dübeş), 3-3 (dese), 6-5 (şeşbeş).\n\n" +
                    "Yakar: 1-1 (hepyek), 2-2 (dubara), 1-2.\n\n" +
                    "Ötekilerde sıra bir sonraki oyuncuya geçer. Herkes yanıp tek oyuncu kalırsa o kazanır.\n\n" +
                    "İlk atan biraz avantajlıdır; bu yüzden başlayan oyuncu her oyunda bir koltuk kayar."),
                new("Kontroller",
                    "Sıran gelince sol tık, Enter ya da \"Zar At\" düğmesiyle atarsın.\n\n" +
                    "Alt basılı: etrafa bak · Esc: oyun menüsü."),
            },
            // 11 · Tavla
            new GuidePage[]
            {
                new("Tavla",
                    "İki kişi karşılıklı oynanır. Herkesin 15 pulu vardır, tahtada 24 hane bulunur.\n\n" +
                    "Amaç bütün pullarını kendi evine (son altı haneye) getirip tahtadan çıkarmaktır. İlk bitiren kazanır.\n\n" +
                    "Açılışta herkes bir zar atar, büyük atan o iki zarla başlar."),
                new("Pulları oynamak",
                    "İki zar atarsın; her zar ayrı bir hamledir. Çift atarsan (düşeş, dübeş…) dört hamle yaparsın.\n\n" +
                    "Rakibin iki ya da daha fazla pulu olan haneye pul koyamazsın.\n\n" +
                    "Rakibin tek pulu olan haneye gelirsen onu kırarsın: kırık pul bara gider."),
                new("Kırık pul ve zorunlu hamle",
                    "Kırık pulun varsa önce onu rakibin evinden içeri sokmalısın.\n\n" +
                    "Atılan zarlardan olabildiğince çoğunu kullanmak zorundasın. Yalnız biri kullanılabiliyorsa büyük olanı oynarsın."),
                new("Mars",
                    "Kaybeden oyuncu hiç pul çıkaramadıysa mars olur: masa bahsi iki kat ödenir.\n\n" +
                    "Tek oyun oynanır, katlama zarı yoktur."),
                new("Kontroller",
                    "Sıran gelince zarı sol tık, Enter ya da \"Zar At\" ile at.\n\n" +
                    "Oynanabilir pulların hanesinde sarı halka yanar: önce pulun hanesine, sonra yeşil halkaya tıkla. Sağ tık vazgeçer."),
            },
            // 12 · Türk Daması
            new GuidePage[]
            {
                new("Türk Daması",
                    "Türk Daması 8×8 kareli (64 kare) tahtada iki kişiyle oynanır. Her oyuncunun 16 taşı vardır ve taşlar 2. ile 3. sıralara dizilir; arka sıra (1. sıra) başlangıçta boştur.\n\n" +
                    "Oyuna her zaman Beyaz (1. koltuk) başlar."),
                new("Yoz taş hareketi ve yeme",
                    "Normal taş (yoz taş) yalnızca ileri, sola ya da sağa 1 kare yürür; asla geri gitmez ve çapraz oynamaz.\n\n" +
                    "Bitişiğindeki (ileri/sol/sağ) rakip taşın arkası boşsa üzerinden atlayıp onu hemen tahtadan kaldırır.\n\n" +
                    "Yeme zorunludur! Birden fazla yeme yolu varsa en çok taş yiyen hamleyi yapmak zorundasın."),
                new("Dama terfisi ve hareketi",
                    "Rakibin en arka sırasına ulaşan yoz taş Dama olur (çift katlı altın halkalı taş).\n\n" +
                    "Dama dört dik yönde (ileri, geri, sağa, sola) boş kareler boyunca istediği kadar ilerler. Bir rakip taşın üzerinden atlayıp arkasındaki herhangi bir boş kareye inebilir.\n\n" +
                    "Çoklu yemede Dama düz devam edebilir veya 90° dönebilir; ancak geldiği yöne 180° geri dönemez."),
                new("Kazanma ve beraberlik",
                    "Rakibin bütün taşlarını yiyen ya da rakibine hiç yasal hamle bırakmayan kazanır.\n\n" +
                    "Her iki tarafta da tam 1 taş kaldığında (yoz ya da Dama fark etmez) oyun otomatik berabere biter."),
                new("Kontroller",
                    "Sıran gelince kendi taşına sol tıkla; gidebileceğin kareler yeşil parlar. Zorunlu yeme varsa yalnızca turuncu halkalı taş(lar) oynar.\n\n" +
                    "Sağ tık: seçimi bırak · Alt (basılı): etrafa bak · Boşluk: kuş bakışı · Tab: skor defteri · Esc: menü."),
            },
            // 13 · Satranç
            new GuidePage[]
            {
                new("Satranç",
                    "İki kişi karşılıklı oynar; beyaz başlar. Her yeni maçta renkler değişir.\n\n" +
                    "Amaç rakibin şahını mat etmektir: şah tehdit altındadır ve kurtulacak hiçbir hamle yoktur.\n\n" +
                    "Kişi başı 10 dakika vardır. Süre yalnızca sırası gelenden düşer; süresi biten kaybeder."),
                new("Taşlar nasıl gider?",
                    "Piyon bir ileri gider, ilk hamlede iki gidebilir; çaprazdaki taşı alır.\n\n" +
                    "Kale düz, fil çapraz, vezir ikisi gibi istediği kadar gider. Şah her yöne bir kare gider.\n\n" +
                    "At iki düz bir yana, L biçiminde gider; aradaki taşların üstünden atlar."),
                new("Özel hamleler",
                    "Rok: şah kaleye doğru iki kare gider, kale öbür yanına geçer. İkisi de hiç oynamamış, araları boş olmalı; şah tehdit altından geçemez.\n\n" +
                    "Geçerken alma: iki kare süren piyonu, yanındaki piyon bir sonraki hamlede çaprazdan alabilir.\n\n" +
                    "Terfi: son sıraya ulaşan piyon vezir, kale, fil ya da at olur."),
                new("Beraberlik",
                    "Sırası gelenin hamlesi yoksa ve şahı tehdit altında değilse oyun pattır.\n\n" +
                    "Aynı konum üç kez tekrarlanırsa, elli hamle taş alınmaz ve piyon sürülmezse ya da mat edecek taş kalmazsa da berabere biter.\n\n" +
                    "Beraberlikte masa bahisleri geri paylaşılır."),
                new("Kontroller",
                    "Önce taşına, sonra yeşil noktalı kareye sol tıkla. Alınabilecek taşlar kırmızı halkayla gösterilir. Sağ tık vazgeçer.\n\n" +
                    "Alttaki çubuktan beraberlik önerebilir ya da pes edebilirsin.\n\n" +
                    "Boşluk: kuş bakışı · Alt basılı: etrafa bak · Esc: oyun menüsü."),
            },
            // 14 · Dart
            new GuidePage[]
            {
                new("Dart",
                    "İki, üç ya da dört kişi oynar. Herkes aynı puanla başlar: 501 ya da 301.\n\n" +
                    "Sırası gelen üç ok atar, tutturduğu puan kalanından düşer.\n\n" +
                    "Amaç puanı tam sıfıra indirmektir. Bunu önce yapan legi alır; masayı kuran kaç leg gerektiğini seçer."),
                new("Tahta nasıl okunur?",
                    "Dilimlerin sayısı kenarda yazar. En yüksek dilim 20'dir, iki yanı 1 ve 5'tir.\n\n" +
                    "Dıştaki ince halka çifttir: sayıyı ikiyle çarpar (D). Ortadaki ince halka üçlüdür: üçle çarpar (T).\n\n" +
                    "Merkezin yeşili 25, kırmızısı 50'dir ve kırmızı çift sayılır. Bir okla en çok 60 (T20), bir turda en çok 180 alınır."),
                new("Ok atmak: iki çubuk",
                    "Sıra sana gelince tahtanın önünde dik bir çubuk hızla sağa sola kayar. Sol tıkla ya da Boşluk tuşuyla durdur.\n\n" +
                    "Sonra yatay çubuk yukarı aşağı kayar. Onu da durdurunca ok iki çubuğun kesiştiği yere saplanır.\n\n" +
                    "Shift basılıyken tahtaya yakınlaşırsın. Rakipler ustalaştıkça çubuklar hızlanır."),
                new("Çiftle bitir",
                    "Turnuva kuralı geçerlidir: son ok bir çifte ya da kırmızı merkeze girmelidir. 40 kaldıysa D20, 32 kaldıysa D16 gerekir.\n\n" +
                    "Sıfırın altına inersen, 1 bırakırsan ya da çiftsiz sıfırlarsan patlarsın: o turun puanı geri döner, sıra geçer.\n\n" +
                    "170 ve altında, üç okla bitirme yolu sağ üstteki tabloda yazar."),
            },
            // 15 · Bilardo
            new GuidePage[]
            {
                new("Bilardo",
                    "İki kişi oynar. Masayı kuran iki oyundan birini seçer: delikli masada Sekiz Top ya da deliksiz masada Üç Bant.\n\n" +
                    "Toplar masada gerçekte olduğu gibi yuvarlanır, bantta hız kaybeder, falso alır.\n\n" +
                    "Vuruşun geçerliyse ve top soktuysan (Üç Bant'ta sayı yaptıysan) yeniden vurursun."),
                new("Sekiz Top",
                    "Açılıştan sonra ilk giren top takımını belirler: düzler (1-7) ya da çizgililer (9-15).\n\n" +
                    "Yedi topunu da soktuktan sonra siyah sekizi sokan kazanır.\n\n" +
                    "Siyahı erken sokan ya da siyahla birlikte beyazı da sokan maçı kaybeder."),
                new("Nişan ve vuruş",
                    "Fareyi sağa sola götürünce ıstaka döner; Shift basılıyken çok ince döner. Beyaz çizgi topun gideceği yolu, sarı çizgi vurulan topun yönünü gösterir.\n\n" +
                    "Sol tuşu basılı tutup fareyi geri çek: güç dolar. Bırakınca vurur; sağ tık vazgeçer.\n\n" +
                    "WASD beyaza nereden vuracağını seçer: alttan vurunca top geri döner, yandan vurunca banttan sapar. Boşluk masaya yukarıdan baktırır."),
                new("Faul",
                    "Beyazı deliğe sokmak, hiçbir topa değmemek, önce rakibin topuna değmek ya da değdikten sonra hiçbir topu banda ulaştırmamak fauldür.\n\n" +
                    "Faulden sonra beyaz top rakibin eline geçer: masada istediği yere koyup vurur.\n\n" +
                    "Sıra sana böyle geldiyse masa yukarıdan görünür; yeri seçip sol tıkla. F ile yeniden taşıyabilirsin."),
                new("Üç Bant",
                    "Masada delik yoktur, üç top vardır. Beyaz ve sarı oyuncuların toplarıdır, kırmızı ortaktır.\n\n" +
                    "Kendi topun öteki iki topa da değmeli, ikincisine değmeden önce en az üç kez banda çarpmalıdır. O zaman bir sayı alırsın.\n\n" +
                    "Beş sayıya ilk ulaşan kazanır. Burada faulün cezası yalnızca sıranın geçmesidir."),
            },
            // 16 · Tombala
            new GuidePage[]
            {
                new("Tombala",
                    "Altı kişiye kadar oynanır. Herkesin önünde on beş sayılı bir kart vardır: üç satır, her satırda beş sayı.\n\n" +
                    "Torbadan sırayla 1'den 90'a kadar numaralı kütükler çekilir. Çekilen sayı ortadaki tahtada yerine konur, sağ üstte de yazar.\n\n" +
                    "Herkes aynı anda oynar, sıra beklenmez."),
                new("Kartını kapat",
                    "Çekilen sayı kartında varsa üstüne tıkla: üstüne halka konur. Çekilmemiş sayı kapanmaz.\n\n" +
                    "Kaçırdığın sayıyı sonradan da kapatabilirsin, ortadaki tahta hangi taşların çıktığını gösterir.\n\n" +
                    "Rakiplerinin kartları da masada açık durur; kimin yaklaştığını görebilirsin."),
                new("Çinko ve tombala",
                    "Bir satırını dolduran “Çinko!” diye bağırır ve havuzun %15'ini alır. İki satırını ilk dolduran ikinci çinkoyu, %25'i alır.\n\n" +
                    "Bütün kartını dolduran “Tombala!” der, kalan %60'ı alır ve oyun biter.\n\n" +
                    "Bağırmak için alttaki düğmeye ya da Enter'a bas. Satırın dolmadan bağırırsan beş taş boyunca susarsın."),
            },
            // 17 · Kızma Birader
            new GuidePage[]
            {
                new("Kızma Birader",
                    "Dört kişiye kadar oynanır. Piyonların kendi rengindeki köşede bekler; tahtayı bir tur dönüp önündeki eve girerler.\n\n" +
                    "Kısa oyunda ikişer, uzun oyunda dörder piyon vardır. Masayı kuran seçer.\n\n" +
                    "Bütün piyonlarını eve ilk sokan kazanır."),
                new("Zar ve yürüyüş",
                    "Sıran gelince zarı at, sonra yürüteceğin piyona tıkla. Oynayabilen piyonların altında sarı halka yanar; üstüne gelince gideceği yer yeşille görünür.\n\n" +
                    "Piyon çıkarmak için 6 gerekir. Bütün piyonların bekliyorsa üç kez deneyebilirsin.\n\n" +
                    "6 atan bir daha atar."),
                new("Kırmak ve ev",
                    "Rakibin durduğu haneye gelirsen piyonunu kırarsın, o da köşesine geri döner. Aynı şey senin başına da gelir.\n\n" +
                    "Kendi piyonunun üstüne gelemezsin.\n\n" +
                    "Eve tam sayıyla girilir ve evin içinde piyon atlanmaz. Evdeki piyona kimse dokunamaz."),
            },
            // 18 · Blöf
            new GuidePage[]
            {
                new("Blöf",
                    "Dört kişiye kadar, bir desteyle oynanır. Elindeki kartları ilk bitiren kazanır.\n\n" +
                    "Turu açan 1 ile 4 arası kartı kapalı atar ve bir sayı söyler: “iki tane yedi” gibi. Söylediği doğru olmak zorunda değildir.\n\n" +
                    "Sıradaki aynı sayıdan attığını söyleyerek ekler, pas geçer ya da inanmaz."),
                new("Kart atmak",
                    "Elindeki kartlara tıklayıp seç (en çok dört). Turu sen açıyorsan alttan söyleyeceğin sayıyı seç; elinde gerçekten olan sayılar yeşildir.\n\n" +
                    "Tur açıksa seçtiğin kartlar o turun sayısından sayılır. İster doğru at, ister blöf yap.\n\n" +
                    "Herkes pas geçerse yığın kenara gider, son atan yeni turu açar."),
                new("“Blöf!”",
                    "İnanmıyorsan “Blöf!” de: son atılan kartlar açılır.\n\n" +
                    "Yalansa yığının tamamını atan alır, doğruysa sen alırsın. Haklı çıkan yeni turu açar.\n\n" +
                    "Elini bitiren hemen kazanmaz: son attığına inanılırsa ya da doğruysa kazanır. Elinde o sayıdan üç kart varken biri “iki tane” diyorsa yalan söylüyordur."),
            },
            // 19 · Bilek güreşi
            new GuidePage[]
            {
                new("Bilek Güreşi",
                    "İki kişi oynar, iki raunt alan kazanır.\n\n" +
                    "Alttaki göstergede bir ibre sağa sola gider gelir. İbre yeşil dilimdeyken Space'e ya da sol tuşa bas: bileğin rakibininkini iter.\n\n" +
                    "Rakibinin elini yastığa yatırınca raundu alırsın. Otuz saniyede yatan olmazsa önde olan kazanır."),
                new("Güç ve ritim",
                    "Sarı orta dilim en güçlü itiştir. Her isabette dilim daralır, ibre hızlanır; kaçırınca eski haline döner ama gücünden yer.\n\n" +
                    "Gücün azaldıkça itişin zayıflar. Birkaç saniye basmazsan toparlanır, ama bilek de yavaşça ortaya döner.\n\n" +
                    "Acele etme: iki isabet, üç kaçırılmış basıştan iyidir."),
            },
            // 20 · Amiral Battı
            new GuidePage[]
            {
                new("Amiral Battı",
                    "İki kişi oynar. Önündeki kutunun alt gözü kendi denizin, dik kapağı rakibin denizidir.\n\n" +
                    "İkinizin de beş gemisi vardır: 5, 4, 3, 3 ve 2 karelik. Rakibin gemilerinin yerini göremezsin, o da seninkileri göremez.\n\n" +
                    "Rakibin beş gemisini ilk batıran kazanır."),
                new("Gemilerini diz",
                    "Oyun başında gemiler hazır dizilmiştir. Yerini değiştirmek için gemiye tıkla, götür, tekrar tıkla. R ya da sağ tık çevirir, Karıştır yeniden dizer.\n\n" +
                    "Gemiler birbirine değemez, aralarında en az bir boş kare kalır.\n\n" +
                    "Beğenince Hazırım'a bas."),
                new("Ateş et",
                    "Sıran gelince dik kapaktan bir kare seç. Beyaz çivi karavana, kırmızı çivi isabettir.\n\n" +
                    "Vuran bir daha atar. Batan geminin çevresindeki kareler boş olduğu için kendiliğinden işaretlenir.\n\n" +
                    "İsabetten sonra komşu kareleri dene; kısa gemileri de bulmak için karelere birer atlayarak bak."),
            },
        };

        GameObject booklet;
        Text bookTitle, bookBody, bookPageNo, bookHeader, bookNextLabel;
        RawImage bookPicture;
        RectTransform bookLeft, bookRight;
        CanvasGroup bookFade;
        int bookGame = -1, bookPage;
        float bookTurnAt = -1, bookTurnDir;
        bool bookFromMenu;
        readonly HashSet<int> bookAsked = new();
        string bookShots;
        bool bookShotsStarted;

        public bool BookletOpen => booklet && booklet.activeSelf;

        static string GuideKey(int game) => "rehber_" + game;

        static bool GuideArg(string name) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), name) >= 0;

        // Tick'in başında çağrılır. true dönerse kitapçık açık: masa girdisi işlenmez.
        bool BookletTick(Snapshot v)
        {
            if (v == null || v.game < 0 || v.game >= Guides.Length) return false;
            if (!BookletOpen && bookAsked.Add(v.game))
            {
                bookShots ??= GuideShotsFolder();
                bool auto = !Application.isBatchMode && !GuideArg("-okeySmoke") && !GuideArg("-okeyShots") && !GuideArg("-okeyCareerShots")
                    && PlayerPrefs.GetInt(GuideKey(v.game), 0) == 0;
                if (auto || bookShots != null) OpenBooklet(v.game, false);
            }
            if (!BookletOpen) return false;
            BookletInput();
            return true;
        }

        static string GuideShotsFolder()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-okeyBookShots");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        void OpenBooklet(int game, bool fromMenu)
        {
            if (game < 0 || game >= Guides.Length) return;
            if (!booklet) BuildBooklet();
            bookGame = game;
            bookPage = 0;
            bookFromMenu = fromMenu;
            if (bookShots == null) // görsel doğrulama çalıştırması oyuncunun "gördüm" kaydına dokunmaz
            {
                PlayerPrefs.SetInt(GuideKey(game), 1);
                PlayerPrefs.Save();
            }
            if (resume) resume.SetActive(false);
            booklet.transform.SetAsLastSibling();
            booklet.SetActive(true);
            ShowGuidePage(0);
            if (bookShots != null && !bookShotsStarted)
            {
                bookShotsStarted = true;
                app.StartCoroutine(CaptureGuide());
            }
        }

        void CloseBooklet()
        {
            if (!BookletOpen) return;
            booklet.SetActive(false);
            Lock();
        }

        void BookletInput()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (dot) dot.SetActive(false);
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame) { CloseBooklet(); return; }
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
                    TurnGuidePage(1);
                else if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame)
                    TurnGuidePage(-1);
            }
            // Sayfa çevirme: sağ sayfa ortadaki sırta doğru katlanıp açılır.
            if (bookTurnAt >= 0)
            {
                float t = (Time.unscaledTime - bookTurnAt) / .32f;
                if (t >= 1)
                {
                    bookTurnAt = -1;
                    bookRight.localScale = bookLeft.localScale = Vector3.one;
                    bookFade.alpha = 1;
                }
                else
                {
                    float fold = Mathf.Abs(Mathf.Cos(t * Mathf.PI));
                    var sheet = bookTurnDir > 0 ? bookRight : bookLeft;
                    sheet.localScale = new Vector3(Mathf.Max(.02f, fold), 1, 1);
                    bookFade.alpha = Mathf.Lerp(.35f, 1, Mathf.Abs(t * 2 - 1));
                }
            }
        }

        void TurnGuidePage(int dir)
        {
            var pages = Guides[bookGame];
            int next = bookPage + dir;
            if (next >= pages.Length) { CloseBooklet(); return; }
            if (next < 0) return;
            bookPage = next;
            bookTurnDir = dir;
            bookTurnAt = Time.unscaledTime;
            ShowGuidePage(next);
        }

        void ShowGuidePage(int index)
        {
            var pages = Guides[bookGame];
            var p = pages[index];
            bookHeader.text = GuideNames[bookGame].ToUpperInvariant() + "  ·  NASIL OYNANIR?";
            bookTitle.text = p.Title;
            bookBody.text = p.Body;
            bookPageNo.text = $"{index + 1} / {pages.Length}";
            bookNextLabel.text = index == pages.Length - 1 ? (bookFromMenu ? "Kapat" : "Oyuna Başla") : "Sonraki  ›";
            var tex = Resources.Load<Texture2D>($"Rehber/g{bookGame}_{index + 1}");
            bookPicture.texture = tex;
            bookPicture.color = tex ? Color.white : new Color(0, 0, 0, 0);
        }

        void BuildBooklet()
        {
            var root = Rect(canvas, 0, 0, 1280, 720);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            booklet = root.gameObject;
            booklet.name = "Rehber kitapçığı";
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, .72f);
            dim.raycastTarget = true;
            bookFade = root.gameObject.AddComponent<CanvasGroup>();

            // Deri kapak, iki kâğıt sayfa ve ortada sırt.
            var cover = Surface(root, 0, -8, 1080, 620, "4A2C1BFF", radius: 18, rimHex: "C89F6255", shadow: true, gradient: .1f);
            Surface(cover, 0, 0, 1060, 600, "3A2214FF", radius: 14, rimHex: null, gradient: .05f);
            bookLeft = Surface(cover, -262, 0, 516, 584, "EFE3C6FF", radius: 8, rimHex: "8A6A4044", gradient: .07f);
            bookRight = Surface(cover, 262, 0, 516, 584, "F3E8CEFF", radius: 8, rimHex: "8A6A4044", gradient: .07f);
            bookLeft.pivot = new Vector2(1, .5f);
            bookLeft.anchoredPosition = new Vector2(-4, 0);
            bookRight.pivot = new Vector2(0, .5f);
            bookRight.anchoredPosition = new Vector2(4, 0);
            var spine = Box(cover, 0, 0, 14, 590, "2A170DFF");
            Box(spine, -4, 0, 2, 590, "00000055");
            Box(spine, 4, 0, 2, 590, "FFFFFF14");
            Box(bookLeft, -2, 0, 6, 584, "00000018").anchoredPosition = new Vector2(255, 0);
            Box(bookRight, 2, 0, 6, 584, "00000018").anchoredPosition = new Vector2(-255, 0);

            // Sol sayfa: fotoğraf köşebentli bir çerçevede, altında oyun adı.
            var frame = Box(bookLeft, 0, 34, 468, 356, "FFFFFFFF");
            frame.anchoredPosition = new Vector2(0, 40);
            frame.localEulerAngles = new Vector3(0, 0, -1.2f);
            var shade = Box(frame, 5, -6, 468, 356, "00000030");
            shade.SetAsFirstSibling();
            bookPicture = Rect(frame, 0, 0, 448, 336).gameObject.AddComponent<RawImage>();
            bookPicture.raycastTarget = false;
            foreach (var (x, y, rot) in new[] { (-222f, 166f, 45f), (222f, 166f, -45f), (-222f, -166f, -45f), (222f, -166f, 45f) })
                Box(frame, x, y, 46, 14, "6B4A2EDD").localEulerAngles = new Vector3(0, 0, rot);
            bookHeader = Label(bookLeft, "", 0, -200, 15, 470, "5A3A22", 30, FontStyle.Bold);
            Label(bookLeft, "Çiçek Kıraathanesi oyun rehberi", 0, -226, 12, 470, "8A6A46", 24, FontStyle.Italic);

            // Sağ sayfa: başlık, süslü çizgi, anlatım, sayfa numarası, düğmeler.
            bookTitle = Label(bookRight, "", 0, 236, 24, 450, "3A2414", 44, FontStyle.Bold);
            Box(bookRight, 0, 210, 380, 2, "8A6A4088");
            Box(bookRight, 0, 210, 10, 10, "8A6A40CC").localEulerAngles = new Vector3(0, 0, 45);
            bookBody = Label(bookRight, "", 0, 8, 18, 452, "2E2116", 384);
            bookBody.alignment = TextAnchor.UpperLeft;
            bookBody.lineSpacing = 1.15f;
            bookBody.resizeTextForBestFit = true;
            bookBody.resizeTextMinSize = 11;
            bookBody.resizeTextMaxSize = 18;
            bookPageNo = Label(bookRight, "", 0, -262, 13, 120, "7A5A3A", 24, FontStyle.Italic);
            Action(bookRight, "‹  Önceki", -224, () => TurnGuidePage(-1), -150, 150, Amber, 38, accentHex: null, fontSize: 15);
            var next = Action(bookRight, "Sonraki  ›", -224, () => TurnGuidePage(1), 150, 150, Pine, 38, accentHex: null, fontSize: 15);
            bookNextLabel = next.GetComponentInChildren<Text>();
            var close = Action(cover, "X", 290, CloseBooklet, 520, 36, Crimson, 36, accentHex: null, fontSize: 16);
            close.name = "Kapat";
            Label(root, "← → ya da A / D: sayfa çevir   ·   Esc: kapat", 0, -336, 12, 600, "D7C3A5", 22);
            booklet.SetActive(false);
        }

        // -okeyBookShots <klasör>: kitapçığın her sayfasını kaydedip çıkar (görsel doğrulama).
        System.Collections.IEnumerator CaptureGuide()
        {
            Directory.CreateDirectory(bookShots);
            yield return new WaitForSecondsRealtime(1.5f);
            int count = Guides[bookGame].Length;
            for (int i = 0; i < count; i++)
            {
                bookPage = i;
                ShowGuidePage(i);
                bookTurnAt = -1;
                bookRight.localScale = bookLeft.localScale = Vector3.one;
                bookFade.alpha = 1;
                yield return new WaitForSecondsRealtime(.4f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(bookShots, $"rehber_g{bookGame}_{i + 1}.png"));
                Debug.Log($"OKEY rehber sayfası: g{bookGame} {i + 1}/{count}");
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.6f);
            Application.Quit();
        }
    }
}
