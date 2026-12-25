using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>RichCity'nin yukarıdan çizilmiş haritası ve seçilen hedef. Köşe haritası ile telefon aynı resmi kullanır.</summary>
    internal static class CityMap
    {
        internal const float X0 = -174, Z0 = -232, Wide = 340, Tall = 452;     // ev kökünün yerelinde metre
        const int Scale = 4;
        // Depolar'ın damları ve konteynerleri, avlunun ortasına göre.
        static readonly (float, float, float, float, int)[] Sheds =
        {
            (-32, -15, 6, 17.6f, 0x7a8a8c), (-1, 15.5f, 6, 17.6f, 0x86989a), (16.5f, 32, 6, 17.6f, 0x7a8a8c),
            (-31.8f, -25.8f, -17.5f, -11.3f, 0x953e2e), (-24.4f, -18.4f, -17.5f, -11.3f, 0x3b687f), (-17, -11, -17.5f, -11.3f, 0xcd872a), (-3.6f, 2.4f, -17.5f, -11.3f, 0x207369), (3.8f, 9.8f, -17.5f, -11.3f, 0x8e5240)
        };
        static Texture2D picture;

        /// <summary>Noktanın resimdeki yeri, sol alttan 0–1.</summary>
        internal static Vector2 At(float x, float z) => new((x - X0) / Wide, (z - Z0) / Tall);

        internal static Texture2D Picture => picture ? picture : picture = Paint();

        static Texture2D Paint()
        {
            int w = (int)Wide * Scale, h = (int)Tall * Scale;
            var px = new Color32[w * h];
            Color32 C(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            var grass = C(0x26342e);
            for (int i = 0; i < px.Length; i++) px[i] = grass;
            // Dikdörtgen: mahallenin uzayında (street) ya da evinkinde.
            void Fill(float x0, float x1, float z0, float z1, int rgb, bool street = true)
            {
                float off = street ? StreetBuilder.Offset.x : 0;
                int a = Mathf.Clamp(Mathf.RoundToInt((x0 + off - X0) * Scale), 0, w), b = Mathf.Clamp(Mathf.RoundToInt((x1 + off - X0) * Scale), 0, w);
                int c = Mathf.Clamp(Mathf.RoundToInt((z0 - Z0) * Scale), 0, h), d = Mathf.Clamp(Mathf.RoundToInt((z1 - Z0) * Scale), 0, h);
                var k = C(rgb);
                for (int y = c; y < d; y++) for (int x = a; x < b; x++) px[y * w + x] = k;
            }
            void Dot(float x, float z, float r, int rgb, bool street = true)
            {
                float cx = (x + (street ? StreetBuilder.Offset.x : 0) - X0) * Scale, cy = (z - Z0) * Scale, rr = r * Scale;
                var k = C(rgb);
                for (int py = Mathf.Max(0, (int)(cy - rr)); py < Mathf.Min(h, cy + rr); py++)
                    for (int qx = Mathf.Max(0, (int)(cx - rr)); qx < Mathf.Min(w, cx + rr); qx++)
                        if ((qx - cx) * (qx - cx) + (py - cy) * (py - cy) < rr * rr) px[py * w + qx] = k;
            }
            // Bina sırası: aralarında ince boşluk olan kutular; tonları hafifçe değişir.
            var r = new System.Random(5);
            void Row(float x0, float x1, float z0, float z1, int n, bool along)
            {
                for (int i = 0; i < n; i++)
                {
                    int g = 0x46 + r.Next(14), rgb = g + 4 << 16 | g + 8 << 8 | g + 16;
                    if (along) Fill(Mathf.Lerp(x0, x1, i / (float)n) + .35f, Mathf.Lerp(x0, x1, (i + 1f) / n) - .35f, z0, z1, rgb);
                    else Fill(x0, x1, Mathf.Lerp(z0, z1, i / (float)n) + .35f, Mathf.Lerp(z0, z1, (i + 1f) / n) - .35f, rgb);
                }
            }
            float e = RichCity.Home - StreetBuilder.Offset.x, west = RichCity.West - StreetBuilder.Offset.x, no = RichCity.North, so = RichCity.South;
            float sx = RichCity.SquareX - StreetBuilder.Offset.x, sz = RichCity.SquareZ;
            const int Walk = 0x7c858c, Lane = 0xb4bcc2, Water = 0x24506e, Shine = 0x2c5c7c, Lawn = 0x35593c;
            Outside();
            // Dış halka: deniz, sahil yolu, Beylerbeyi, Fener Burnu, Fener Yolu ve Risk - Rich. x burada evinkidir.
            void Outside()
            {
                const float hx = RichCity.Home, ex = RichCity.East, cz = RichCity.Coast, we = RichCity.WestEnd, kx = RichCity.KahveX, fx = RichCity.FenerX, rx = RichCity.RichX;
                float right = X0 + Wide, top = Z0 + Tall;
                void F(float x0, float x1, float z0, float z1, int rgb) => Fill(x0, x1, z0, z1, rgb, false);
                F(X0, right, cz + 9, 214, Water);
                F(X0, -22, cz + 9, cz + 18.7f, 0x26342e);
                for (float z = cz + 24; z < 208; z += 13) for (float x = X0 + 8 + z * 7 % 23; x < right - 14; x += 31) F(x, x + 9, z, z + 1, Shine);
                F(X0, right, 214, top, 0x2e4436);
                // Köprü ve karadaki ayağı.
                for (float t = 0; t <= 1; t += .004f) { float z = Mathf.Lerp(46, 214, t), x = Mathf.Lerp(-99, -135, t); F(x - 3.4f, x + 3.4f, z, z + 1, 0x9aa2a8); }
                // Kaldırımlar ve yollar.
                F(hx - 5.5f, hx + 5.4f, 18, cz, Walk);
                F(we, ex + 5.5f, cz - 5.6f, cz + 5.4f, Walk);
                F(-22, ex + 5.5f, cz + 3, cz + 9, 0x9a94a0);
                F(ex - 5.5f, ex + 5.5f, so - 6.4f, cz + 5, Walk);
                F(hx, ex + 5.5f, so - 6.4f, so + 5.5f, Walk);
                F(hx - 3.5f, hx + 3.5f, 18, cz, Lane);
                F(we, ex + 3.5f, cz - 3.4f, cz + 3.4f, Lane);
                F(ex - 3.5f, ex + 3.5f, so - 3.8f, cz, Lane);
                F(hx, ex + 3.5f, so - 3.8f, so + 3.8f, Lane);
                F(we, we + 1.2f, cz - 3.4f, cz + 3.4f, 0xd0402c);
                // Beylerbeyi: yalılar ve kahvehane.
                foreach (var (x, w2, c) in new[] { (-18.5f, 9f, 0xa8705e), (-7.6f, 9.6f, 0xb4a684), (26.1f, 11.6f, 0x6a8290) }) F(kx + x - w2 / 2, kx + x + w2 / 2, cz + 5.7f, cz + 18.8f, c);
                F(kx, kx + 18, cz + 5.7f, cz + 18.7f, 0xc05a44);
                F(kx - 1, kx + 19, cz + 18.7f, cz + 21.6f, 0x9a7a54);
                F(kx + 31.9f, -22, cz + 9, cz + 18.7f, Lawn);
                // Fener Burnu: bahçe, avlu, saray, kule ve iskele.
                F(fx - 58, fx + 58, cz - 71.4f, cz - 6.8f, Lawn);
                F(fx - 19.6f, fx + 19.6f, cz - 33.4f, cz - 3.4f, 0xc8c0b0);
                F(fx - 18, fx + 18, cz - 61.4f, cz - 33.4f, 0xd8a890);
                Dot(fx, cz - 16.8f, 8, 0x8ec0d0, false);
                Dot(fx, cz - 16.8f, 3, 0xe8e2d0, false);
                F(fx + 21.6f, fx + 24.4f, cz + 9, cz + 33, 0x9a7a54);
                Dot(fx - 35, cz + 23.6f, 6, 0x6a645c, false);
                Dot(fx - 35, cz + 23.6f, 3, 0xe8e2d0, false);
                // Risk - Rich: meydan, siyah salon ve altın kubbe.
                F(rx - 9, rx + 49.5f, so + 3.8f, so + 10.2f, 0xa09a92);
                F(rx, rx + 40, so + 10.4f, so + 42.4f, 0x1a1c22);
                Dot(rx + 20, so + 24.6f, 7.4f, 0xd2a142, false);
                Dot(rx + 20, so + 24.6f, 5.6f, 0x2a5a48, false);
            }
            // Kaldırımlar, sonra yollar.
            Fill(e - 5.5f, e + 5.4f, so - 5.7f, 22, Walk);
            Fill(west - 5.5f, west + 5.5f, so - 5.7f, no + 5, Walk);
            Fill(west - 5.5f, e, no - 5, no + 5, Walk);
            Fill(west - 5.5f, e, so - 5.7f, so + 6.8f, Walk);
            Fill(sx - 26, sx + 26, sz, so, 0xc4b08a);
            Fill(sx - 45, sx + 45, sz, sz + 12, 0xc4b08a);
            Fill(e - 3.5f, e + 3.5f, so - 3.5f, 22, Lane);
            Fill(west - 3.5f, west + 3.5f, so - 3.5f, no + 3, Lane);
            Fill(west - 3.5f, e, no - 3, no + 3, Lane);
            Fill(west - 3.5f, e, so - 3.5f, so + 3.5f, Lane);
            // Evler.
            Row(-6.1f, 4.5f, -82, 18, 9, false);
            Row(-27.5f, -17, -42, 18, 5, false);
            Row(-27.5f, -17, -82, -56, 2, false);
            Row(e + 5.4f, e + 15, so + 19, RichCity.PassFrom, 4, false);
            Row(e + 5.4f, e + 15, RichCity.PassTo, -82, 1, false);
            Row(e - 15.5f, e - 5.5f, CityYard.North, -82, 2, false);
            Row(e - 15.5f, e - 5.5f, so + 6.8f, CityYard.South, 3, false);
            Row(west + 5.5f, west + 15.5f, so + 6.8f, no - 5, 8, false);
            Row(west - 15.5f, west - 5.5f, so - 5.7f, no + 5, 9, false);
            Row(west - 5.5f, -28, no + 5, no + 15, 8, true);
            Row(west + 16, -28, no - 15, no - 5, 6, true);
            Row(-118, -28.5f, so + 6.8f, so + 16, 8, true);
            Row(sx + 36, e + 3.5f, so - 15, so - 5.7f, 2, true);
            Row(west - 5.5f, sx - 36, so - 15, so - 5.7f, 2, true);
            Row(sx - 36, sx - 26, sz + 12, so - 3.5f, 3, false);
            Row(sx + 26, sx + 36, sz + 12, so - 3.5f, 3, false);
            Row(sx - 26, sx + 26, sz - 12, sz, 5, true);
            {
                float home = e, x2 = RichCity.East - StreetBuilder.Offset.x, cz = RichCity.Coast, k = -StreetBuilder.Offset.x;
                Row(home - 15.5f, home - 5.5f, 18, cz - 5.6f, 6, false);
                Row(home + 5.4f, home + 15.4f, 18, cz - 5.6f, 6, false);
                Row(25, 34, -68, 23, 6, false);
                Row(RichCity.WestEnd + 1 + k, home - 15.6f, cz - 14.6f, cz - 5.6f, 5, true);
                Row(x2 - 15.5f, x2 - 5.5f, so + 5.5f, -98, 4, false);
                Row(x2 - 15.5f, x2 - 5.5f, -70, RichCity.SmallFrom, 1, false);
                // Eski Şekerci: kiremit dam ve yan avlu.
                Fill(x2 - 18.5f, x2 - 5.5f, RichCity.SweetFrom, RichCity.SweetTo, 0xa89c86);
                Fill(x2 - 17.9f, x2 - 6.5f, -33, -20.2f, 0xc76a7e);
                Row(x2 - 15.5f, x2 - 5.5f, 6, RichCity.EstateFrom, 1, false);
                Row(x2 + 5.5f, x2 + 15.5f, so - 15, -44, 9, false);
                Row(x2 + 5.5f, x2 + 15.5f, -8, RichCity.CabsFrom, 2, false);
                Row(x2 + 5.5f, x2 + 15.5f, RichCity.CabsTo, RichCity.GardenFrom, 1, false);
                Row(x2 + 5.5f, x2 + 15.5f, RichCity.GardenTo, RichCity.VillaFrom, 1, false);
                Row(home + 15.4f, RichCity.RichX - 9 + k, so + 5.5f, so + 15.5f, 3, true);
                Row(RichCity.RichX + 49.5f + k, RichCity.DepotRoad - 4.4f + k, so + 5.5f, so + 15.5f, 1, true);
                Row(home + 3.5f, RichCity.GalleryFrom + k, so - 15.4f, so - 6.4f, 9, true);
                Row(RichCity.GalleryTo + k, x2 + 15.5f, so - 15.4f, so - 6.4f, 2, true);
                // Altın Galeri: taş avlu, siyah salon, altın saçak.
                Fill(RichCity.GalleryFrom + k, RichCity.GalleryTo + k, so - 24.4f, so - 6.4f, 0x8d8a84);
                Fill(RichCity.GalleryFrom + k + .6f, RichCity.GalleryTo + k - .6f, so - 23.8f, so - 11.1f, 0xc8963e);
                Fill(RichCity.GalleryFrom + k + 1.4f, RichCity.GalleryTo + k - 1.4f, so - 23.0f, so - 11.9f, 0x1c2026);
                // Sanayi: beton avlu, üç gözün sac damı. Benzinlik: sundurma, market ve pompalar. Karşıda hastane.
                Fill(x2 - 23.5f, x2 - 5.5f, RichCity.WorksFrom, RichCity.WorksTo, 0x8d8a84);
                for (int j = 0; j < 3; j++) Fill(x2 - 23.5f, x2 - 15.1f, RichCity.WorksFrom + .3f + j * 9.2f, RichCity.WorksFrom + 9.1f + j * 9.2f, j == 1 ? 0x6a4a9a : j == 0 ? 0x5a5e64 : 0x2a4a72);
                Fill(x2 - 22.5f, x2 - 5.5f, RichCity.StationFrom, RichCity.StationTo, 0x8d8a84);
                Fill(x2 - 22.5f, x2 - 18.7f, -16, -1, 0xd8d4c6);
                Fill(x2 - 17.5f, x2 - 7, -14.4f, .4f, 0xc8281e);
                Fill(x2 - 17.0f, x2 - 7.5f, -13.9f, -.1f, 0xf0efea);
                foreach (float z in new[] { -9.0f, -5.0f }) foreach (float x in new[] { 10.1f, 14.5f }) Dot(x2 - x, z, .9f, 0x16284e);
                Fill(x2 + 5.5f, x2 + 23.5f, RichCity.ClinicFrom, RichCity.ClinicTo, 0x6f9a58);
                Fill(x2 + 11.9f, x2 + 22.9f, -42, -18.4f, 0xeceeea);
                Fill(x2 + 5.5f, x2 + 19.5f, -17, -11, 0x9a9c98);
                Fill(x2 + 16.6f, x2 + 18.2f, -33.2f, -27.2f, 0x1f9a98);
                Fill(x2 + 14.4f, x2 + 20.4f, -31, -29.4f, 0xd63545);
                // Taksi durağı: beton avlu, sarı saçak ve iki taksi.
                Fill(x2 + 5.5f, x2 + 18.5f, RichCity.CabsFrom, RichCity.CabsTo, 0x8d8a84);
                Fill(x2 + 13.5f, x2 + 18.2f, RichCity.CabsFrom + .8f, RichCity.CabsTo - .8f, 0xe0a81c);
                Fill(x2 + 14.2f, x2 + 17.5f, RichCity.CabsFrom + 1.5f, RichCity.CabsTo - 1.5f, 0x2a2c30);
                foreach (float z in new[] { -.3f, -6.2f }) Fill(x2 + 8.4f, x2 + 12.6f, (RichCity.CabsFrom + RichCity.CabsTo) / 2 + z - 1, (RichCity.CabsFrom + RichCity.CabsTo) / 2 + z + 1, 0xf0b41c);
                // Emlak ofisi, bahçeli iki ev ve havuzlu villa.
                float ez = (RichCity.EstateFrom + RichCity.EstateTo) / 2;
                Fill(x2 - 17.5f, x2 - 5.5f, RichCity.EstateFrom, RichCity.EstateTo, 0xb8b0a0);
                Fill(x2 - 16.9f, x2 - 7.1f, ez - 6.6f, ez + 6.6f, 0x1f6a50);
                Fill(x2 - 19.5f, x2 - 5.5f, RichCity.SmallFrom, RichCity.SmallTo, 0x7fa055);
                Fill(x2 - 18.5f, x2 - 10.1f, -55.6f, -44.6f, 0xbf5a38);
                Fill(x2 + 5.5f, x2 + 25.5f, RichCity.GardenFrom, RichCity.GardenTo, 0x72a756);
                Fill(x2 + 11.4f, x2 + 23.1f, 44.6f, 59.6f, 0xbf5736);
                Fill(x2 + 11.9f, x2 + 18.1f, 60.2f, 65.7f, 0x6a5040);
                Fill(x2 + 5.5f, x2 + 35.5f, RichCity.VillaFrom, RichCity.VillaTo, 0x75a852);
                Fill(x2 + 5.5f, x2 + 15.5f, RichCity.VillaFrom, 99, 0xb8b0a0);
                Fill(x2 + 15.5f, x2 + 29.5f, 76.4f, 99, 0xf6f2e8);
                Fill(x2 + 17.1f, x2 + 27.4f, 80, 96, 0xdcd4c4);
                Fill(x2 + 17.5f, x2 + 27.5f, 101.4f, 107, 0x39afbe);
                Dot(x2 + 10.5f, 91, 3.8f, 0x8ec0d0);
                // Arka geçitler, Kapalı Çarşı ve Depolar. x burada evinkidir.
                void G(float x0, float x1, float z0, float z1, int rgb) => Fill(x0, x1, z0, z1, rgb, false);
                const float bzx = RichCity.BazaarX, bzz = RichCity.BazaarZ, dx = RichCity.DepotX, dz = RichCity.DepotZ, road = RichCity.DepotRoad;
                const int Path = 0xa89c86, Tent = 0xa85a3c, Lead = 0x6d7680;
                G(RichCity.Home + 5.4f, RichCity.Lane + 2.4f, RichCity.PassFrom, RichCity.PassTo, Path);
                G(RichCity.Lane - 2.4f, RichCity.Lane + 2.4f, RichCity.PassTo, -69.2f, Path);
                G(RichCity.Lane + 2.4f, 37.6f, -73.6f, -69.2f, Path);
                G(32.6f, 37.6f, -69.2f, bzz - 9.8f, Path);
                G(32.2f, bzx - 28, bzz - 9.8f, bzz + 2.6f, Path);
                G(bzx + 28, RichCity.East - 5.5f, RichCity.EastFrom, RichCity.EastTo, Path);
                G(bzx - 2.6f, bzx + 2.6f, dz + 18, bzz - 22, Path);
                G(bzx - 9, bzx + 9, bzz + 22, -4.5f, Path);
                Dot(bzx + 4.6f, -10.2f, 3.4f, 0x4e7a44, false);
                G(bzx - 28.4f, bzx + 28.4f, bzz - 9.6f, bzz + 9.6f, Tent);
                G(bzx - 9.6f, bzx + 9.6f, bzz - 22.4f, bzz + 22.4f, Tent);
                for (float u = -24.5f; u <= 24.5f; u += 3.5f) foreach (int s in new[] { -1, 1 })
                {
                    if (Mathf.Abs(u) > 7) Dot(bzx + u, bzz + s * 6.2f, 1.2f, Lead, false);
                    if (Mathf.Abs(u) is > 7 and < 22) Dot(bzx + s * 6.2f, bzz + u, 1.2f, Lead, false);
                }
                G(bzx - 28.4f, bzx + 28.4f, bzz - 2.2f, bzz + 2.2f, 0xc8863e);
                G(bzx - 2.2f, bzx + 2.2f, bzz - 22.4f, bzz + 22.4f, 0xc8863e);
                Dot(bzx, bzz, 7, Lead, false);
                Dot(bzx, bzz, 4.6f, 0x8a949e, false);
                Dot(bzx, bzz, 1, 0xf2c84a, false);
                G(dx - 33, dx + 33, dz - 18, dz + 18, 0x8d8a84);
                G(road - 3.6f, road + 3.6f, dz - 7, so + 3.8f, Lane);
                G(road - 3.6f, road + 3.6f, so + 3.8f, -99, Lane);
                G(dx + 33, road - 3.6f, dz - 16.5f, dz - 8.5f, Lane);
                foreach (var (x0, x1, z0, z1, c) in Sheds) G(dx + x0, dx + x1, dz + z0, dz + z1, c);
                // Balıkçı limanı: rıhtım, kollu iskele ve üç taka.
                float lx = RichCity.HarbourX + k, lz = cz + 9;
                Fill(lx - 13.5f, lx + 13.5f, lz, lz + 9, 0xb8b0a0);
                Fill(lx + 9.5f, lx + 13.5f, lz + 9, lz + 17.5f, 0xb8b0a0);
                Fill(lx - 6, lx + 13.5f, lz + 17.5f, lz + 21, 0xb8b0a0);
                foreach (var (bx, bz, c) in new[] { (-9.4f, 10.7f, 0xd8502c), (-1.6f, 10.7f, 0x2e6fa8), (2.6f, 15.0f, 0xe8e2d0) }) Fill(lx + bx - 2.4f, lx + bx + 2.4f, lz + bz - .9f, lz + bz + .9f, c);
                for (float z = so + 22; z < cz - 12; z += 18.5f) { if (z is not (> RichCity.StationFrom and < RichCity.StationTo or > RichCity.WorksFrom and < RichCity.WorksTo)) Dot(x2 - 4.4f, z, 1.6f, 0x4e7a44); Dot(x2 + 4.4f, z + 13, 1.6f, 0x4e7a44); }
            }
            // Eski Yokuş: yükselti çizgileri, yokuşlar ve evlerin damları.
            for (int y = Mathf.RoundToInt((RichCity.HillZ - 53 - Z0) * Scale); y < (RichCity.HillZ + 43 - Z0) * Scale; y++)
                for (int x = Mathf.RoundToInt((RichCity.HillX - 55 - X0) * Scale); x < (RichCity.HillX + 57 - X0) * Scale; x++)
                {
                    int c = CityHill.Tint(x / (float)Scale + X0, y / (float)Scale + Z0);
                    if (c >= 0) px[y * w + x] = C(c);
                }
            // Veysel Usta'nın arsası, meydandaki şadırvan ve çınar.
            Fill(e - 19.5f, e - 5.5f, CityYard.South, CityYard.North, 0x8a7458);
            Fill(e - 19.5f, e - 13, CityYard.South, CityYard.North, 0xa04a34);
            Dot(sx + 4.55f, sz + 20, 4.4f, 0x8ec0d0);
            Dot(sx + 4.55f, sz + 20, 2.6f, 0xe8e2d0);
            Dot(sx - 11, sz + 12, 5.6f, 0x4e7a44);
            for (float z = -58; z > so + 14; z -= 11) Dot(west - 4.4f, z, 1.5f, 0x4e7a44);
            foreach (float x in new[] { -66f, -82f, -100f, -116f }) Dot(x, no + 4, 1.5f, 0x4e7a44);
            foreach (float z in new[] { -100f, -138f, -149f }) Dot(e + 4.3f, z, 1.5f, 0x4e7a44);
            foreach (float z in new[] { -90f, -104f, -133f, -145f }) Dot(e - 4.3f, z, 1.5f, 0x4e7a44);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "RichCity haritası", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        // ---------- Hedef ----------

        internal static string GoalName { get; private set; }
        internal static Vector2 Goal { get; private set; }          // ev kökünün yerelinde (x, z)
        internal static List<(float x, float z)> Way { get; private set; } = new();
        internal static float Left { get; private set; }
        static float askAt;

        internal static void Aim(string name, float x, float z)
        {
            (GoalName, Goal, askAt) = (name, new Vector2(x, z), 0);
        }
        internal static void Forget()
        {
            GoalName = null;
            Way.Clear();
        }

        /// <summary>Yolu yarım saniyede bir yeniden çizer; hedefe varıldıysa true.</summary>
        internal static bool Track(Vector3 me)
        {
            if (GoalName == null || Time.unscaledTime < askAt) return false;
            askAt = Time.unscaledTime + .5f;
            Way = RichCity.Route(me.x, me.z, Goal.x, Goal.y);
            Left = RichCity.Length(Way);
            return new Vector2(me.x - Goal.x, me.z - Goal.y).magnitude < 7;
        }
    }

    /// <summary>Aracın küçük fotoğrafı: ayrı bir stüdyoda bir kez çekilir.</summary>
    internal static class MotorArt
    {
        static readonly Texture2D[] shots = new Texture2D[CareerState.RideModels.Length], own = new Texture2D[CareerState.RideModels.Length];
        static readonly RideLook[] looks = new RideLook[CareerState.RideModels.Length];

        /// <summary>Oyuncunun kendi aracı: boyası ve plakası değiştikçe yeniden çekilir.</summary>
        internal static Texture2D Of(RideData ride)
        {
            var look = new RideLook(ride);
            int m = ride.model;
            if (look.Equals(default)) return Of(m);
            if (own[m] && looks[m].Equals(look)) return own[m];
            if (own[m]) Object.Destroy(own[m]);
            looks[m] = look;
            return own[m] = Shoot(m, look);
        }

        internal static Texture2D Of(int model) => shots[model] ? shots[model] : shots[model] = Shoot(model, default);

        // Araba iki buçuk kat uzundur: kamera burundan bakar, geriden çeker.
        static Texture2D Shoot(int model, RideLook look)
        {
            bool car = CareerState.RideModels[model].Car;
            return Studio.Shot(CareerState.RideModels[model].Name, root => Vehicle.Make(root, model, look).Down(true),
                car ? new Vector3(8.2f, 2.7f, 7.4f) : new Vector3(4.3f, 1.55f, 1.9f), new Vector3(0, car ? .56f : .60f, 0), 24, new Color(.80f, .72f, .56f));
        }
    }

    /// <summary>Küçük fotoğraf stüdyosu: verilen modeli sahnenin çok uzağında kurar, bir kez çeker, kaldırır.</summary>
    internal static class Studio
    {
        const int Layer = 31;

        internal static Texture2D Shot(string name, System.Action<Transform> build, Vector3 eye, Vector3 focus, float fov, Color back)
        {
            const int W = 420, H = 280;
            var root = new GameObject("Stüdyo").transform;
            root.position = new Vector3(400, -330, 60);
            build(root);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.Layer(Layer);
            void Sun(float x, float y, float power, Color c)
            {
                var l = new GameObject("Işık").AddLight();
                l.transform.SetParent(root, false);
                l.transform.rotation = Quaternion.Euler(x, y, 0);
                l.type = LightType.Directional;
                l.intensity = power;
                l.color = c;
                l.Only(1 << Layer);
            }
            Sun(42, 250, 1.8f, new Color(1, .97f, .92f));
            Sun(18, 330, .9f, new Color(.86f, .92f, 1));
            var cam = new GameObject("Kamera").AddComponent<Camera>();
            cam.transform.SetParent(root, false);
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = back;
            cam.cullingMask = 1 << Layer;
            cam.fieldOfView = fov;
            cam.nearClipPlane = .05f;
            cam.farClipPlane = 20;
            cam.allowHDR = false;
            cam.aspect = (float)W / H;
            cam.transform.localPosition = eye;
            cam.transform.LookAt(root.position + focus);
            var target = RenderTexture.GetTemporary(W * 2, H * 2, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = target;
            var ambient = RenderSettings.ambientLight;
            bool fog = RenderSettings.fog;
            RenderSettings.ambientLight = new Color(.46f, .45f, .44f);
            RenderSettings.fog = false;
            cam.Render();
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fog;
            cam.targetTexture = null;
            var small = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(target, small);
            var was = RenderTexture.active;
            RenderTexture.active = small;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply(true, true);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(target);
            RenderTexture.ReleaseTemporary(small);
            Object.DestroyImmediate(root.gameObject);
            return tex;
        }
    }
}
