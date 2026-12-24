using System;

namespace Okey.Core.Career
{
    [Serializable]
    public sealed class CellData
    {
        public int nights, day = -1;       // kaç gece yatıldı, sonuncusu hangi gün
        public int fine, wins, games;      // bu gecenin cezası ve koğuşta kazanılan eller
        public bool tip;                   // koğuş arkadaşının verdiği tüyo: sıradaki baskında kaçmak için daha çok süre
    }

    /// <summary>Koğuş arkadaşı.</summary>
    public readonly struct CellMate
    {
        public readonly string Name, Role;
        public readonly int Style, Outfit;
        public readonly string[] Lines;
        public CellMate(string name, string role, int style, int outfit, params string[] lines) { Name = name; Role = role; Style = style; Outfit = outfit; Lines = lines; }
    }

    public static class CellMates
    {
        public static readonly CellMate[] All =
        {
            new CellMate("Dilaver Ağa", "Koğuşun ağası", 5, 6,
                "Geçmiş olsun. Bu koğuşta iki kural var: çaya şeker sorulmaz, okeyde taş saklanmaz.",
                "Eline güveniyorsan otur. Beni yenersen cezanın yarısı benden, söz ağızdan bir kere çıkar.",
                "Otuz senedir oynarım, taşı sesinden tanırım. Sen yine de dene."),
            new CellMate("Cımbız Nuri", "Yankesici, ama tövbeli", 2, 3,
                "Abi benim suçum yok, cüzdan kendisi atladı elime.",
                "Baskın mı yediniz? Işıklar titreyince beklemeyeceksin, çelik kapı hep kuzeyde.",
                "Elini cebinden çıkarma derim. Alışkanlık işte, benden değil parmaklarımdan."),
            new CellMate("Şair Muzaffer", "Borçtan içeride", 1, 2,
                "Dört duvar, bir ampul, üç bardak çay. Şiirin yarısı hazır.",
                "Borç dediğin gölge gibidir, akşam uzar. Sabah ödersen kısalır.",
                "Duvardaki çizgileri sayma. Ben saydım, bir faydası olmadı.")
        };
    }

    // Nezarethane gecesi: alt katın baskınında yakalanan sabaha kadar içeridedir. Koğuşta okey döner, isteyen kefaletini öder.
    public sealed partial class CareerState
    {
        public const int CellFame = 6, CellTipFactor = 130;

        public CellData Cell => Data.cell ??= new CellData();
        public bool InCell => Place == CareerPlace.Cell;
        /// <summary>Koğuşta geçen gece bir ağayla tanışmaya yeter: ilk galibiyet cezanın yarısını geri getirir.</summary>
        public bool CellHalf => InCell && Cell.wins == 0 && Cell.fine > 0;
        public int BailPrice => 2500 + 1500 * Title;

        /// <summary>Baskında yakalandı: işlemler bitince koğuşa konur.</summary>
        public void Arrest(int fine)
        {
            var c = Cell;
            c.nights++;
            c.day = Data.day;
            c.fine = fine;
            c.wins = c.games = 0;
            Data.place = (int)CareerPlace.Cell;
            if (!InTown) Data.minute = Math.Min(DayEnd - 180, Math.Max(Data.minute, 22 * 60) + 30);
        }

        public bool CanBail(out string reason)
        {
            reason = !InCell ? "İçeride değilsin." : Seated ? "Önce eli bitir." : Data.money < BailPrice ? "Kefalete paran yetmiyor." : null;
            return reason == null;
        }

        /// <summary>Kefaletini öder, aynı gece evine döner.</summary>
        public bool PayBail()
        {
            if (!CanBail(out _)) return false;
            Note("Nakit");
            Data.money -= BailPrice;
            Data.lost += BailPrice;
            Note("Kefalet");
            Data.place = (int)CareerPlace.Home;
            if (!InTown) Data.minute = Math.Min(DayEnd - 5, Data.minute + 40);
            return true;
        }

        void CellResult(bool won)
        {
            var c = Cell;
            c.games++;
            if (!won) return;
            c.wins++;
            AddFame(c.wins == 1 ? CellFame : CellFame / 2);
            if (c.wins == 1 && c.fine > 0)
            {
                Note("Nakit");
                Data.money += c.fine / 2;
                Note("Dilaver Ağa'nın sözü");
            }
            else if (c.wins == 2) c.tip = true;
        }
    }
}
