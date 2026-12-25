using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Okey.Core;

namespace Okey.Tests.EditMode
{
    public sealed class TestLang
    {
        const string Path = "Assets/Resources/Dil/en.txt";
        static string[] Rows => File.ReadAllText(Path).Split('\n').Select(r => r.TrimEnd('\r')).Where(r => r.Length > 0).ToArray();

        [TearDown] public void Close() => Lang.Off();

        [Test]
        public void SozlukSatirlariSaglam()
        {
            var seen = new HashSet<string>();
            foreach (string row in Rows)
            {
                var side = row.Split('\t');
                Assert.AreEqual(2, side.Length, row);
                Assert.IsTrue(seen.Add(side[0]), "iki kez: " + side[0]);
                string Slots(string s) => string.Join(",", Regex.Matches(s, @"\{\d\}").Cast<Match>().Select(m => m.Value).Distinct().OrderBy(x => x));
                Assert.AreEqual(Slots(side[0]), Slots(side[1]), row);
            }
            Assert.Greater(seen.Count, 6000);
        }

        [Test]
        public void TurkceKapaliykenDokunmaz()
        {
            Assert.IsFalse(Lang.On);
            Assert.AreEqual("Ayarlar", Lang.T("Ayarlar"));
        }

        [TestCase("Ayarlar", "Settings")]
        [TestCase("Masada {0} bıraktın.", "You left {0} at the table.")]
        [TestCase("Masada $1.250 bıraktın.", "You left $1,250 at the table.")]
        [TestCase("Cüzdan: 12.500   •   Masada: 2.000", "Wallet: 12,500   •   On the table: 2,000")]
        [TestCase("AYARLAR", "SETTINGS")]
        [TestCase("<color=#FFD27A>Muhtar Rıza:</color> Yaşlılık…", "<color=#FFD27A>Headman Rıza:</color> Old age…")]
        [TestCase("Garson: Kulenin rakamına baktınız mı? Bu gece yine büyüdü.", "Waiter: Have you looked at the number on the tower? It grew again tonight.")]
        [TestCase("[E] Hafta sonu turnuvaları", "[E] Weekend tournaments")]
        [TestCase("Salı, 2. gün", "Tuesday, day 2")]
        [TestCase("bugün 3 maç", "3 left today")]
        [TestCase("Birinciye $8.000", "Winner gets $8,000")]
        [TestCase("Kapıda geldi: Döner dürüm, 2 Simit. Çantanı C ile aç.", "DoorStep delivered: Doner wrap, 2 Simit. Press C to open your bag.")]
        [TestCase("$392.500", "$392,500")]
        [TestCase("1,00x", "1.00x")]
        [TestCase("[E] Al", "[E] Take")]
        [TestCase("[Sol Tık] Taş seç (C3)", "[Left Click] Select piece (C3)")]
        [TestCase("Kutay", "Kutay")]
        [TestCase("192.168.1.100", "192.168.1.100")]
        [TestCase("%40", "40%")]
        [TestCase("1.250,50", "1,250.50")]
        [TestCase("08.30", "08.30")]
        public void Cevirir(string tr, string en)
        {
            Lang.Load(File.ReadAllText(Path));
            Assert.AreEqual(en, Lang.T(tr));
        }

        [Test]
        public void HerSatirKendiKarsiliginiVerir()
        {
            Lang.Load(File.ReadAllText(Path));
            foreach (string row in Rows)
            {
                var side = row.Split('\t');
                if (!side[0].Any(char.IsLetter)) continue;
                Assert.AreEqual(side[1].Replace("\\n", "\n"), Lang.T(side[0].Replace("\\n", "\n")));
            }
        }
    }
}
