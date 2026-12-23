using System;
using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Duvar kaplamaları: dükkân da ev de aynı biçimlerle döşenir.
    internal static class DecorSkin
    {
        // Görünen duvar yüzü: at düzleminde, n yönüne (±) bakar. Y0: kendi katının zemini.
        internal struct Plane
        {
            public bool AlongX;
            public float At, From, To, Y0, Y1;
            public int N;
            public (float, float, float, float)[] Holes;
        }

        // Yüzün iki yükseklik arasını kaplar; proud kadar odaya taşar.
        internal static void Band(Transform p, in Plane w, float lo, float hi, Material m, float tile, float proud, string name)
        {
            float y0 = w.Y0 + lo, y1 = Mathf.Min(w.Y1, w.Y0 + hi);
            if (y1 <= y0) return;
            Wall(p, w.AlongX, w.At + w.N * (proud - .035f) / 2, w.From, w.To, y0, y1, .035f + proud, m, tile, name, w.Holes);
        }

        /// <summary>
        /// Duvar yüzlerini seçilen biçimle kaplar ve ana malzemeyi döndürür. paint: doku adı, renk kanalı (0 ikisi,
        /// 1 birinci, 2 ikinci renk) ve pürüzsüzlükten boyanabilir malzeme.
        /// </summary>
        internal static Material Walls(Transform g, int style, IEnumerable<Plane> planes, Func<string, int, float, Material> paint)
        {
            var wood = Finish(0x4a2c18, .5f);
            Material a, b = null;
            switch (style)
            {
                case 0: a = paint("eski sıva", 1, -1); b = paint("sıva", 2, .34f); break;
                case 1: a = paint("sıva", 1, -1); break;
                case 2: a = paint("sıva", 1, -1); b = paint("lambri", 2, -1); break;
                case 3: a = paint("tuğla", 1, -1); break;
                case 4: a = paint("çizgili", 0, -1); break;
                case 5: a = paint("damask", 0, -1); break;
                case 6: a = paint("sıva", 1, -1); b = paint("çini", 0, -1); break;
                default: a = paint("kadife", 1, -1); break;
            }
            foreach (var w in planes)
            {
                float top = Mathf.Min(3, w.Y1 - w.Y0); // resim çıtasının üstü
                switch (style)
                {
                    case 0:
                        Band(g, w, 0, 1.25f, b, 2, 0, "Yağlı boya");
                        Band(g, w, 1.25f, 9, a, 2.6f, 0, "Boya");
                        Band(g, w, 1.235f, 1.265f, Finish(0x2a2a22, .3f), 1, .003f, "Şerit");
                        break;
                    case 1:
                        Band(g, w, 0, 9, a, 2.6f, 0, "Boya");
                        Band(g, w, 0, .11f, Finish(0xf2ecdc, .4f), 1, .014f, "Süpürgelik");
                        break;
                    case 2:
                        Band(g, w, 0, 1.12f, b, .78f, .008f, "Lambri");
                        Band(g, w, 1.12f, 9, a, 2.6f, 0, "Boya");
                        Band(g, w, 1.10f, 1.16f, b, .78f, .03f, "Lambri başlığı");
                        Band(g, w, 0, .13f, b, .78f, .022f, "Süpürgelik");
                        break;
                    case 3:
                        Band(g, w, 0, 9, a, .86f, 0, "Tuğla");
                        Band(g, w, 0, .10f, Finish(0x2c2622, .3f), 1, .016f, "Süpürgelik");
                        break;
                    case 4:
                    case 5:
                        Band(g, w, 0, 9, a, style == 4 ? .72f : 1.15f, 0, "Kâğıt");
                        Band(g, w, 0, .14f, wood, 1, .018f, "Süpürgelik");
                        Band(g, w, top - .07f, top, wood, 1, .018f, "Resim çıtası");
                        break;
                    case 6:
                        Band(g, w, 0, 1.6f, b, .8f, .004f, "Çini");
                        Band(g, w, 1.6f, 9, a, 2.6f, 0, "Boya");
                        Band(g, w, 1.595f, 1.65f, Finish(0x1d3f80, .8f), 1, .014f, "Çini bordürü");
                        Band(g, w, 0, .09f, Finish(0xd8d2c4, .6f), 1, .012f, "Süpürgelik");
                        break;
                    default:
                        Band(g, w, 0, 9, a, 1.5f, 0, "Kadife");
                        foreach (float y in new[] { 0f, .92f, top - .06f }) Band(g, w, y, y + (y == 0 ? .16f : .05f), y == 0 ? wood : Gold, 1, .016f, "Çıta");
                        break;
                }
            }
            return a;
        }
    }
}
