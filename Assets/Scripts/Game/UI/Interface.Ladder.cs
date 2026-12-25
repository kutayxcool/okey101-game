using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Beceri masasında rakip seçme: çok kolaydan çok zora beş kişi, her birinin bahsi ve günlük maç hakkı ayrı.
    public sealed partial class Interface
    {
        static readonly string[] levelTones = { "3E8E4A", "6E9A2E", "C08A1E", "C2562A", "9A1F2A" };
        static readonly Dictionary<string, Texture2D> faces = new();

        /// <summary>Kişinin renkli vesikalığı; ilk istendiğinde çekilir.</summary>
        internal static Texture2D FaceOf(string name, int style, int outfit, int hair)
        {
            if (!faces.TryGetValue(name, out var t) || !t)
                faces[name] = t = PortraitStudio.Shoot(style, Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair), name.Length * 7 + 3, 176, 176, false);
            return t;
        }

        RawImage FaceBox(Transform p, float x, float y, float size, string rim)
        {
            var frame = Surface(p, x, y, size + 6, size + 6, "3A2716FF", radius: 10, rimHex: rim, gradient: .1f);
            var pic = Rect(frame, 0, 0, size, size).gameObject.AddComponent<RawImage>();
            pic.color = new Color(.45f, .40f, .34f);
            pic.raycastTarget = false;
            return pic;
        }

        // Yüzler sayfa açıldıktan sonra kare kare çekilir: sayfa beklemeden gelir.
        IEnumerator ShootFaces(List<(RawImage box, string name, int style, int outfit, int hair)> list)
        {
            foreach (var (box, name, style, outfit, hair) in list)
            {
                if (!faces.TryGetValue(name, out var t) || !t) yield return null;
                if (!box) yield break;
                box.texture = FaceOf(name, style, outfit, hair);
                box.color = Color.white;
            }
        }

        void LadderPage(int table, int game)
        {
            var s = CareerMode.State;
            var spot = careerRunner.Tables[table];
            bool friends = TownLife.On && !TownLife.Current.Lost && TownLife.Current.Friends.Any();
            bool cup = s.OpenToday && spot.Venue == CareerVenue.Salon && s.OpenGame == game && spot.Variant == 0 && !s.Cup.over;
            var side = CareerState.SideGames(spot.Venue);
            bool tabs = side.Length > 0;
            float high = tabs ? 716 : 676, top = high / 2 - 20;
            var p = CareerPaper(900, high, RoomRules.IsSportGame(game) ? CareerSportName(spot) : RoomRules.GameNames[game] + " Masası", CloseCareerPage);
            float y = top - 96;
            if (tabs)
            {
                var all = new[] { spot.Game }.Concat(side).Distinct().ToArray();
                float w = 780f / all.Length;
                for (int i = 0; i < all.Length; i++)
                {
                    int pick = all[i];
                    Action(p, RoomRules.GameNames[pick], y, () => CareerSitPanel(table, pick), x: 14 + (i - (all.Length - 1) * .5f) * w, w: w - 8, bg: pick == game ? Pine : Walnut, h: 34, fontSize: all.Length > 6 ? 13 : all.Length > 4 ? 14 : 16);
                }
                y -= 38;
            }
            string line = CareerStakes(game, spot.Variant).Split('\n')[0];
            CareerLine(p, $"{line}  ·  cebinde {Cash(s.Money)}  ·  saat {s.Clock}, maç {CareerTime(s.TableMinutes(game))} sürer", y - 5, 19, 800, NotebookDeep, FontStyle.Bold);
            y -= 62;
            // Kapalıysa ya da saat geçse tek neden bütün satırlar içindir.
            string shut = null;
            if (!s.IsOpen(spot.Venue)) shut = s.ClosedReason(spot.Venue);
            var shots = new List<(RawImage, string, int, int, int)>();
            for (int level = 0; level < Challengers.Levels; level++)
            {
                int pick = level, stake = Challengers.StakeOf(game, level), left = s.FacesLeft(game, level), beaten = s.TamedCount(game, level);
                var who = Challengers.Of(game, level);
                bool ok = s.CanFace(game, level, out var why, spot.Venue);
                var row = Surface(p, 14, y, 812, 84, "F3E7CBFF", radius: 12, rimHex: levelTones[level] + "88", gradient: .03f);
                Surface(row, -402, 0, 6, 62, levelTones[level], radius: 3, rimHex: null, gradient: 0);
                shots.Add((FaceBox(row, -352, 0, 70, levelTones[level]), who.Name, who.Style, who.Outfit, who.Hair));
                NoteLabel(row, who.Name, -156, 26, 23, 300, NotebookInk, 30, FontStyle.Bold, TextAnchor.MiddleLeft);
                var hello = NoteLabel(row, $"“{who.Hello}”", -76, 2, 16, 460, NotebookMuted, 24, FontStyle.Italic, TextAnchor.MiddleLeft);
                var trait = NoteLabel(row, who.Trait + (beaten > 0 ? $"  ·  {beaten} kez yendin" : $"  ·  ilk yenişte +{Challengers.FirstFame[level]} ün"), -76, -20, 15, 460, beaten > 0 ? NotebookGreen : NotebookDeep, 22, FontStyle.Normal, TextAnchor.MiddleLeft);
                // Uzun söz satıra sığana kadar küçülür.
                foreach (var t in new[] { hello, trait })
                {
                    t.resizeTextForBestFit = true;
                    t.resizeTextMinSize = 11;
                    t.resizeTextMaxSize = t.fontSize;
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;
                }
                var chip = Surface(row, 66, 22, 104, 26, levelTones[level], radius: 13, rimHex: null, gradient: .1f);
                Label(chip, Challengers.LevelNames[level], 0, 1, 15, 100, Cream, 24, FontStyle.Bold);
                NoteLabel(row, Cash(stake), 224, 13, 25, 150, s.Money >= stake ? NotebookRed : NotebookMuted, 34, FontStyle.Bold);
                NoteLabel(row, left > 0 ? $"bugün {left} maç" : "yarın gelir", 224, -18, 15, 150, NotebookMuted, 22);
                if (ok) Action(row, "Oyna", 0, () => { CloseCareerPage(); careerRunner.Face(table, game, pick); }, x: 344, w: 108, bg: Pine, h: 44, fontSize: 18);
                else NoteLabel(row, left == 0 ? "Bugünlük\nbu kadar" : s.Money < stake ? "Paran\nyetmiyor" : "Şu an\noynamıyor", 344, 0, 16, 112, NotebookRed, 48, FontStyle.Bold);
                y -= 92;
                shut ??= !ok && left > 0 && s.Money >= stake ? why : null;
            }
            app.StartCoroutine(ShootFaces(shots));
            float foot = -high / 2 + 46;
            CareerLine(p, shut ?? $"Bahis kişiye göredir. Maç bitmeden kalkarsan masada kalır, ünün {CareerState.FleePenalty} düşer.", foot + 33, 17, 800, shut != null ? NotebookRed : NotebookMuted, shut != null ? FontStyle.Bold : FontStyle.Normal);
            if (friends) Action(p, "Arkadaşlarla", foot - 2, () => FriendStake(table, game), x: cup ? -230 : -100, w: 190, bg: "B8893E", h: 40, fontSize: 17);
            if (cup) Action(p, s.OpenTitle, foot - 2, OpenPage, x: friends ? 4 : -110, w: 230, bg: Teal, h: 40, fontSize: 17);
            Action(p, "Vazgeç", foot - 2, CloseCareerPage, x: friends && cup ? 238 : friends || cup ? 130 : 14, w: 170, bg: Crimson, h: 40, fontSize: 17);
        }

        void FriendStake(int table, int game) => CareerSitPanel(table, game, true);
    }
}
