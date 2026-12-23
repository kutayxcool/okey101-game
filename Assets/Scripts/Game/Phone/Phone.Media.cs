using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    // Müzik çalar, kamera ve galeri.
    internal sealed partial class Phone
    {
        // ---------- Müzik ----------

        // clip: Mobil/Ses adı; boşsa müzik setinin kaseti (tape).
        static readonly (string name, string by, string clip, int tape, int cover)[] songs =
        {
            ("Mahalle Oyunu", "Çiçek Sokağı Topluluğu", null, 0, 5), ("Boğaz Akşamı", "Lodos Dörtlüsü", null, 1, 0), ("Salon Tangosu", "Risk Orkestrası", null, 2, 7),
            ("Neon Sokak", "Gece Vardiyası", "m_retro", 0, 4), ("Kristal Avize", "Salon Beşlisi", "m_salon", 0, 3), ("Kervan Yolu", "Doğu Rüzgârı", "m_dogu", 0, 6),
            ("Tozlu Kasaba", "Kanun Dışı", "m_bati", 0, 1), ("Pamuk Şeker", "Panayır", "m_seker", 0, 2), ("Dağların Sesi", "Büyük Orkestra", "m_epik", 0, 1)
        };
        AudioSource music;
        int song = -1;
        bool playing;

        void StartMusic()
        {
            music = canvas.gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = false;
            music.spatialBlend = 0;
        }

        static AudioClip Song(int i) => songs[i].clip != null ? ScreenSound.Clip(songs[i].clip) : HomeStereo.Tape(songs[i].tape);

        void PlaySong(int i)
        {
            song = (i + songs.Length) % songs.Length;
            music.Stop();
            music.clip = null; // kaset hazır olunca MusicStep başlatır
            playing = true;
        }

        void MusicStep()
        {
            if (song < 0) return;
            // Masada ve mobil oyunlarda susar, kalkınca kaldığı yerden sürer.
            bool quiet = !playing || Runner.Table >= 0 || casino;
            float to = quiet ? 0 : .5f * Bootstrap.Current.settings.musicVolume;
            music.volume = Mathf.MoveTowards(music.volume, to, Time.unscaledDeltaTime * 1.2f);
            if (!music.clip && !quiet)
            {
                music.clip = Song(song);
                if (music.clip) { music.time = 0; music.Play(); }
                return;
            }
            if (quiet) { if (music.volume <= 0 && music.isPlaying) music.Pause(); return; }
            if (music.isPlaying) return;
            if (music.clip && music.time > 0 && music.time < music.clip.length - .1f) music.UnPause();
            else if (music.clip) PlaySong(song + 1);
        }

        void MusicApp()
        {
            HomeStereo.Compose();
            var c = App("Müzik", "D03A78", Home);
            var deck = c.Card(196, ScreenKit.Hex("2A1A34"));
            void Deck()
            {
                ScreenKit.Wipe(deck);
                int at = Mathf.Max(0, song);
                RoundPic.On(deck, "w" + songs[at].cover, -c.Wide / 2 + 78, 14, 128, 128, 18);
                ScreenKit.Txt(deck, song < 0 ? "Bir parça seç" : songs[at].name, 72, 58, c.Wide - 172, 32, 23, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(deck, song < 0 ? "Telefon cebindeyken de çalar" : songs[at].by, 72, 30, c.Wide - 172, 24, 16, soft, TextAnchor.MiddleLeft);
                float w = c.Wide - 40;
                ScreenKit.Plate(deck, 0, -76, w, 6, new Color(1, 1, 1, .18f), 3);
                var line = ScreenKit.Plate(deck, 0, -76, 6, 6, ScreenKit.Hex("FF6AA8"), 3);
                ScreenKit.Btn(deck, 0, -14, 50, 46, "‹‹", ScreenKit.Hex("4A2A54"), () => { PlaySong(at - 1); MusicApp(); }, 22, 18);
                ScreenKit.Btn(deck, 74, -14, 78, 54, playing ? "II" : "►", ScreenKit.Hex("E0408A"), () => { if (song < 0) PlaySong(0); else playing = !playing; MusicApp(); }, 24, 24);
                ScreenKit.Btn(deck, 148, -14, 50, 46, "››", ScreenKit.Hex("4A2A54"), () => { PlaySong(at + 1); MusicApp(); }, 22, 18);
                int shown = song;
                tick = () =>
                {
                    if (shown != song) { MusicApp(); return; }
                    float k = music.clip ? Mathf.Clamp01(music.time / music.clip.length) : 0;
                    line.rectTransform.sizeDelta = new Vector2(Mathf.Max(6, w * k), 6);
                    line.rectTransform.anchoredPosition = new Vector2(-w / 2 + Mathf.Max(6, w * k) / 2, -76);
                };
            }
            Deck();
            c.Title("Parçalar");
            for (int i = 0; i < songs.Length; i++)
            {
                int n = i;
                bool on = n == song;
                var row = c.Card(64, on ? ScreenKit.Hex("4A2040") : card, () => { PlaySong(n); MusicApp(); }, 7);
                RoundPic.On(row, "w" + songs[i].cover, -c.Wide / 2 + 36, 0, 46, 46, 10);
                ScreenKit.Txt(row, songs[i].name, 32, 11, c.Wide - 120, 26, 18, on ? ScreenKit.Hex("FF9AC4") : Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, songs[i].by, 32, -13, c.Wide - 120, 22, 14, soft, TextAnchor.MiddleLeft);
            }
        }

        // ---------- Kamera ----------

        internal static string PhotoFolder; // geliştirici testi kendi klasörünü verir
        static string Folder => PhotoFolder ?? Path.Combine(Application.persistentDataPath, "Fotograflar");
        const int MostPhotos = 60;
        RectTransform lens;
        float lensZoom, seatBefore;
        bool shooting;
        Text zoomText;

        void CameraApp()
        {
            seatBefore = HouseZoom.Seat;
            lensZoom = 1;
            TurnWide(true, glass =>
            {
                lens = glass;
                goBack = () => { ToPortrait(); Home(); };
                var hit = glass.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, .001f);
                // Üçte bir çizgileri
                foreach (int k in new[] { -1, 1 })
                {
                    ScreenKit.Plate(glass, k * WideW / 6, 0, 1.5f, WideH, new Color(1, 1, 1, .22f), 0);
                    ScreenKit.Plate(glass, 0, k * WideH / 6, WideW, 1.5f, new Color(1, 1, 1, .22f), 0);
                }
                var strip = ScreenKit.Plate(glass, WideW / 2 - 74, 0, 148, WideH, new Color(0, 0, 0, .55f), 0);
                strip.raycastTarget = true;
                var ring = ScreenKit.Plate(strip.transform, 0, 0, 104, 104, Color.white, 52);
                ScreenKit.Plate(ring.transform, 0, 0, 92, 92, Color.black, 46);
                ring.raycastTarget = true;
                ScreenKit.Plate(ring.transform, 0, 0, 82, 82, Color.white, 41);
                Tap.On(ring, Snap, null).Sound = null;
                ScreenKit.Btn(strip.transform, 0, WideH / 2 - 60, 60, 60, "×", new Color(1, 1, 1, .2f), () => { ToPortrait(); Home(); }, 34, 30).Sound = "kapat";
                Last(strip.transform);
                var zoom = ScreenKit.Plate(glass, 0, -WideH / 2 + 56, 300, 56, new Color(0, 0, 0, .5f), 28);
                for (int i = 0; i < 4; i++)
                {
                    float z = new[] { 1f, 2f, 3f, 5f }[i];
                    ScreenKit.Btn(zoom.transform, (i - 1.5f) * 70, 0, 60, 46, z + "x", new Color(1, 1, 1, .16f), () => lensZoom = z, 19, 23);
                }
                zoomText = ScreenKit.Shade(ScreenKit.Txt(glass, "", 0, WideH / 2 - 44, 900, 34, 20, Color.white, heavy: true));
            });
        }

        void Last(Transform strip)
        {
            var files = Photos();
            if (files.Count == 0) return;
            var pic = RoundPic.On(strip, "w0", 0, -WideH / 2 + 78, 108, 68, 12);
            pic.name = "Son çekim";
            pic.Show(Load(files[0]));
            pic.raycastTarget = true;
            ScreenKit.Rim(pic.transform, Color.white, 12, 2);
            Tap.On(pic, () => { ToPortrait(); GalleryApp(); }, null);
        }

        void CameraStep()
        {
            if (!lens) return;
            var mouse = Mouse.current;
            if (mouse != null && !shooting)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0) lensZoom = Mathf.Clamp(lensZoom * (wheel > 0 ? 1.12f : 1 / 1.12f), 1, 6);
                // Basılı tutup sürüklemek bakış yönünü çevirir.
                if (mouse.leftButton.isPressed)
                {
                    var d = mouse.delta.ReadValue() * Bootstrap.Current.settings.sensitivity / Mathf.Sqrt(lensZoom);
                    HouseMode.Walker.Turn(d.x, d.y);
                }
            }
            var k = Keyboard.current;
            if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) Snap();
            HouseZoom.Seat = 72 / lensZoom;
            if (zoomText) zoomText.text = $"{lensZoom.ToString("0.0", ScreenKit.Turkish)}x   ·   Sürükle: bak   ·   Tekerlek: yakınlaş   ·   Boşluk: çek";
        }

        void StopCamera()
        {
            if (!lens) return;
            lens = null;
            zoomText = null;
            HouseZoom.Seat = seatBefore;
        }

        void Snap()
        {
            if (shooting || !lens) return;
            shooting = true;
            StartCoroutine(Go());
            IEnumerator Go()
            {
                ScreenSound.Play("deklansor");
                var corners = new Vector3[4];
                lens.GetWorldCorners(corners);
                var hud = Runner.Ui.OverlayCanvas.GetComponentInParent<Canvas>().rootCanvas;
                var mine = canvas.GetComponent<Canvas>();
                hud.enabled = mine.enabled = false;
                yield return new WaitForEndOfFrame();
                int x = Mathf.Clamp(Mathf.RoundToInt(corners[0].x), 0, Screen.width - 1), y = Mathf.Clamp(Mathf.RoundToInt(corners[0].y), 0, Screen.height - 1);
                int w = Mathf.Min(Screen.width - x, Mathf.RoundToInt(corners[2].x - corners[0].x)), h = Mathf.Min(Screen.height - y, Mathf.RoundToInt(corners[2].y - corners[0].y));
                var shot = new Texture2D(w, h, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(x, y, w, h), 0, 0);
                shot.Apply();
                hud.enabled = mine.enabled = true;
                bool ok = Keep(shot);
                Destroy(shot);
                shooting = false;
                if (!lens) yield break;
                var flash = ScreenKit.Plate(lens, 0, 0, WideW, WideH, Color.white, 0);
                for (float t = 1; t > 0 && flash; t -= Time.unscaledDeltaTime * 4) { flash.color = new Color(1, 1, 1, t); yield return null; }
                if (flash) Destroy(flash.gameObject);
                if (!lens) yield break;
                if (!ok) { zoomText.text = "Fotoğraf kaydedilemedi."; yield break; }
                S.Phone.photos++;
                var strip = lens.GetComponentInChildren<Tap>().transform.parent;
                var old = strip.Find("Son çekim");
                if (old) Destroy(old.gameObject);
                Last(strip);
            }
        }

        static bool Keep(Texture2D shot)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(Path.Combine(Folder, $"okey_{DateTime.Now:yyyyMMdd_HHmmssff}.jpg"), shot.EncodeToJPG(92));
                var all = Photos();
                for (int i = MostPhotos; i < all.Count; i++) File.Delete(all[i]);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("OKEY fotoğraf kaydedilemedi: " + e.Message);
                return false;
            }
        }

        // ---------- Galeri ----------

        static List<string> Photos()
        {
            if (!Directory.Exists(Folder)) return new List<string>();
            var list = new List<string>(Directory.GetFiles(Folder, "okey_*.jpg"));
            list.Sort((a, b) => string.CompareOrdinal(b, a));
            return list;
        }

        static readonly Dictionary<string, Texture2D> prints = new();
        static Texture2D Load(string file)
        {
            if (prints.TryGetValue(file, out var t) && t) return t;
            t = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            t.LoadImage(File.ReadAllBytes(file));
            // Küçültülmüş baskı bellekte tutulur; tam boy yalnızca açılan fotoğrafta okunur.
            return prints[file] = t;
        }

        static void Forget()
        {
            foreach (var t in prints.Values) if (t) Destroy(t);
            prints.Clear();
        }

        void GalleryApp()
        {
            Forget();
            var files = Photos();
            var c = App("Galeri", "2A8AC8", Home, note: files.Count == 0 ? "Henüz fotoğraf yok" : $"{files.Count} fotoğraf");
            if (files.Count == 0) { c.Line("Kamerayı aç, Boğaz'ı çek. Fotoğrafların burada durur.", 80, 18, soft, TextAnchor.MiddleCenter); return; }
            float cw = c.Wide / 2 - 4, ch = cw * 774 / 1620;
            StartCoroutine(Lay(page));
            IEnumerator Lay(RectTransform mine)
            {
                for (int i = 0; i < files.Count; i += 2)
                {
                    if (!mine || page != mine) yield break;
                    var row = c.Empty(ch, 8);
                    for (int k = 0; k < 2 && i + k < files.Count; k++)
                    {
                        string file = files[i + k];
                        var pic = RoundPic.On(row, "w0", (k - .5f) * (cw + 8), 0, cw, ch, 12);
                        pic.Show(Load(file));
                        pic.raycastTarget = true;
                        Tap.On(pic, () => Photo(file), null);
                    }
                    yield return null;
                }
            }
        }

        void Photo(string file)
        {
            var p = Sheet(GalleryApp);
            page.GetComponent<Image>().color = Color.black;
            var pic = RoundPic.On(p, "w0", 0, 40, W, W * 774 / 1620, 0);
            pic.Show(Load(file));
            ScreenKit.Btn(p, -W / 2 + 40, H / 2 - 82, 46, 46, "‹", new Color(1, 1, 1, .16f), Back, 32, 23).Sound = "kapat";
            var made = File.GetLastWriteTime(file);
            ScreenKit.Txt(p, made.ToString("d MMMM yyyy, HH:mm", ScreenKit.Turkish), 24, H / 2 - 82, W - 130, 34, 20, Color.white, TextAnchor.MiddleLeft, true);
            Tap del = null;
            bool sure = false;
            del = ScreenKit.Btn(p, 0, -H / 2 + 90, 220, 54, "Sil", ScreenKit.Hex("A8303E"), () =>
            {
                if (!sure) { sure = true; del.Label.text = "Silinsin mi?"; return; }
                File.Delete(file);
                GalleryApp();
                Snack("Fotoğraf silindi.");
            }, 20, 20);
        }
    }
}
