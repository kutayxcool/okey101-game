using System.Collections.Generic;
using Okey.Core.Mobile;

namespace Okey.Game
{
    internal enum GameKind { Slot, Quick, Live }

    /// <summary>Mobil kumar uygulamasındaki oyunların listesi: adı, bölümü, müziği, açılış rengi ve karttaki en büyük kazancı.</summary>
    internal sealed class GameList
    {
        internal readonly int Id;
        internal readonly string Name, Tune, Tone, Top;
        internal readonly GameKind Kind;

        GameList(int id, string tune, GameKind kind = GameKind.Slot, string name = null, string tone = null, string top = null)
        {
            (Id, Tune, Kind) = (id, tune, kind);
            Name = name ?? SlotLibrary.Get(id).Name;
            Tone = tone ?? SlotLook.Of(id).Accent;
            Top = top ?? SlotLibrary.Get(id).MaxWin.ToString("N0", ScreenKit.Turkish) + "x";
        }

        static readonly GameList[] all =
        {
            new(0, "m_seker"), new(1, "m_seker"), new(2, "m_epik"), new(3, "m_dogu"), new(4, "m_bati"), new(5, "m_seker"),
            new(6, "m_epik"), new(7, "m_dogu"), new(8, "m_bati"), new(9, "m_retro"), new(10, "m_dogu"), new(11, "m_seker"),
            new(12, "m_retro", GameKind.Quick, "Uçak", "FF6A5A", "5.000x"),
            new(13, "m_salon", GameKind.Quick, "Mayın Tarlası", "4AC8FF", "5.000x"),
            new(14, "m_retro", GameKind.Quick, "Plinko", "FF6AC8", "970x"),
            new(15, "m_bati", GameKind.Quick, "Yol Geçen Tavuk", "8AE05A", "5.000x"),
            new(16, "m_epik", GameKind.Quick, "Kule", "FFB84A", "5.000x"),
            new(17, "m_salon", GameKind.Quick, "Yüksek mi Alçak mı", "4AE08A", "5.000x"),
            new(18, "m_salon", GameKind.Quick, "Zar", "FF5A6A", "48x"),
            new(19, "m_retro", GameKind.Quick, "Penaltı", "7AE86A", "5.000x"),
            new(20, "m_seker", GameKind.Quick, "Kazı Kazan", "FFC84A", "1.000x"),
            new(21, "m_retro", GameKind.Quick, "Çarkıfelek", "FF7AE0", "410x"),
            new(22, "m_salon", GameKind.Live, "Canlı Rulet", "FFA04A", "36x"),
            new(23, "m_salon", GameKind.Live, "Canlı Yirmibir", "5AE0A0", "2,5x"),
            new(24, "m_deniz"), new(25, "m_deniz"), new(26, "m_kuzey"), new(27, "m_kuzey"), new(28, "m_uzay"), new(29, "m_uzay"), new(30, "m_ejder"),
            new(31, "m_retro", GameKind.Quick, "Keno", "5AA0FF", "5.000x"),
            new(32, "m_seker", GameKind.Quick, "Bardak Altı", "FF7A4A", "5.000x"),
            new(33, "m_yaris", GameKind.Quick, "At Yarışı", "7AD85A", "678x"),
            new(34, "m_irlanda"), new(35, "m_noel"), new(36, "m_epik"), new(37, "m_meksika"), new(38, "m_gizem"), new(39, "m_epik"),
            new(40, "m_retro"), new(41, "m_tiki"), new(42, "m_uzay"), new(43, "m_gizem"), new(44, "m_bati"), new(45, "m_salon"),
            new(46, "m_gece"), new(47, "m_retro"), new(48, "m_tiki"), new(49, "m_dogu"), new(50, "m_yildiz"), new(51, "m_bati"),
            new(52, "m_bati"), new(53, "m_konak"), new(54, "m_epik"), new(55, "m_ejder"), new(56, "m_salon"), new(57, "m_savana"),
            new(58, "m_tiki"), new(59, "m_yildiz"), new(60, "m_ciftlik"), new(61, "m_dogu"), new(62, "m_seker"), new(63, "m_neon"),
            new(64, "m_tren"), new(65, "m_deniz"), new(66, "m_masal"), new(67, "m_soygun"), new(68, "m_epik"), new(69, "m_soygun"), new(70, "m_ciftlik")
        };

        internal static int Count => all.Length;
        internal static GameList Of(int id) => all[id];
        /// <summary>Bir bölümün oyunları; yeni gelenler önde durur.</summary>
        internal static List<GameList> In(GameKind kind)
        {
            var list = new List<GameList>();
            foreach (var g in all) if (g.Kind == kind && g.Fresh) list.Add(g);
            foreach (var g in all) if (g.Kind == kind && !g.Fresh) list.Add(g);
            return list;
        }

        const int FirstNew = 34;
        /// <summary>Kartında YENİ yazan oyunlar.</summary>
        internal bool Fresh => Id >= FirstNew;
    }
}
