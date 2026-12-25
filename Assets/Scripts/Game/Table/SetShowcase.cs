using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // "Masa Takımım" vitrini: kahvehanenin uzağında, üstünde ıstaka, taşlar ve deste duran bir masa köşesi.
    internal sealed class SetShowcase : MonoBehaviour
    {
        static readonly Vector3 Stage = new(0, -70f, 0);
        internal static readonly Vector3 CameraPosition = Stage + new Vector3(-.50f, 1.78f, -2.10f);
        internal static readonly Quaternion CameraRotation = Quaternion.Euler(38, -1.5f, 0);

        Transform rack;
        bool fog;
        Color ambient;

        internal static SetShowcase Open()
        {
            var s = new GameObject("Takım vitrini").AddComponent<SetShowcase>();
            s.transform.position = Stage;
            (s.fog, s.ambient) = (RenderSettings.fog, RenderSettings.ambientLight);
            RenderSettings.fog = false;
            RenderSettings.ambientLight = new Color(.20f, .18f, .16f);
            s.Build();
            return s;
        }

        internal void Close()
        {
            (RenderSettings.fog, RenderSettings.ambientLight) = (fog, ambient);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void Build()
        {
            var t = transform;
            Disc(t, new(0, -.02f, 0), 9, .04f, 0x2a1d14);
            Room.OpenTable(t);
            rack = Root(t, "Istaka", new(0, .787f, -1.055f));
            rack.localRotation = Quaternion.Euler(19, 0, 0);
            Board.Raise(rack);
            // Istakada açılmış bir el: dört per ve bir çift.
            int[] hand = { Id(0, 3), Id(0, 4), Id(0, 5), Id(0, 6), -2, Id(1, 9), Id(2, 9), Id(3, 9), -2, Id(3, 1), Id(3, 2), Id(3, 3), -2, Id(2, 12), Id(2, 13),
                Id(1, 7), Id(1, 8), Id(1, 10), -2, Id(0, 11), Id(3, 11), -2, Id(2, 5), Id(2, 6) };
            for (int i = 0; i < hand.Length; i++) if (hand[i] != -2) Tiles.Make(rack, Board.Slot(i), hand[i], .074f);
            // Ortada gösterge ve kapalı taşlar.
            const float up = .776f;
            for (int c = 0; c < 4; c++)
                for (int k = 0; k < (c == 3 ? 3 : 5); k++) Tiles.Make(t, new(-.36f + c * .105f, up + k * .0232f, -.02f), -1, .080f, true).localRotation = Quaternion.Euler(-90, 0, 0);
            Tiles.Make(t, new(-.36f + 3 * .105f, up + 3 * .0232f, -.02f), Id(1, 6), .080f, true);
            for (int i = 0; i < 4; i++) Tiles.Make(t, new(.98f + i * .003f, up + i * .0232f, -.95f), Id(i, 10 - i), .080f, true).Rotate(0, 0, i * 3 - 4, Space.Self);
            // Deste, kapalı bir yelpaze ve iki açık kart.
            for (int i = 0; i < 26; i++) Card(-1, new(.36f, .7625f + i * .0031f, -.12f), 12, 0);
            for (int i = 0; i < 5; i++) Card(-1, new(.72f + (i - 2) * .078f, .766f + i * .0024f, -.34f - Mathf.Abs(i - 2) * .018f), (i - 2) * 13, 0);
            Card(39, new(.30f, .766f, -.50f), -16, 180);
            Card(12, new(.46f, .769f, -.55f), 8, 180);
            Lit("Ana", new(-1.6f, 3.0f, -.6f), new(.1f, .78f, -.4f), 34, 62, new Color(1, .88f, .72f), true);
            Lit("Dolgu", new(1.9f, 2.2f, -2.2f), new(.2f, .8f, -.5f), 13, 74, new Color(.78f, .86f, 1), false);
            Refresh();
        }

        static int Id(int color, int number) => (color * 13 + number - 1) * 2;

        void Card(int id, Vector3 at, float yaw, float flip) => CardTable.NewCard(transform, id, (at, Quaternion.Euler(flip, yaw, 0))).transform.localScale = Vector3.one * 1.9f;

        void Lit(string name, Vector3 at, Vector3 to, float power, float angle, Color color, bool shadows)
        {
            var l = Root(transform, name, at).gameObject.AddLight();
            l.transform.localRotation = Quaternion.LookRotation(to - at);
            l.type = LightType.Spot;
            l.intensity = power;
            l.range = 8;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * .6f;
            l.color = color;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        internal void Refresh() => Board.Dress(rack, TableSet.Get(TableSet.Part.Rack));
    }
}
