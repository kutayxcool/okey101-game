#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Okey.Game
{
    // Oyunun adı v1.30.0'da değişti; Windows'ta ayarlar ve kayıtlar oyunun adına göre saklanır. Eski addaki kayıtlar yeni ada bir kez
    // taşınır: yalnız yenisinde olmayanlar alınır, eskisi silinmez.
    static class OldSaves
    {
        const string OldName = "Okey 101 Kahvehane", Done = "okey_eski_ad_tasindi";
        static readonly UIntPtr user = (UIntPtr)0x80000001u;
        const int Read = 0x20019, Binary = 3, Dword = 4, More = 234;

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegOpenKeyExW(UIntPtr root, string path, int options, int access, out UIntPtr key);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegEnumValueW(UIntPtr key, int index, StringBuilder name, ref int nameSize, IntPtr reserved, out int type, byte[] data, ref int dataSize);
        [DllImport("advapi32.dll")] static extern int RegCloseKey(UIntPtr key);

        static bool dry;
        static string names = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        static void Move()
        {
            // Deneme turları (-okey…) oyuncunun kaydına dokunmaz; -okeyEskiKayit yalnız ne taşınacağını yazar.
            string all = Environment.CommandLine;
            dry = all.Contains("-okeyEskiKayit");
            if (!dry && all.Contains(" -okey") || Application.productName == OldName || !dry && PlayerPrefs.HasKey(Done)) return;
            int moved = 0;
            try { moved = Values() + Photos(); }
            catch (Exception e) { Debug.LogWarning("OKEY eski kayıtlar okunamadı: " + e.GetType().Name); return; }
            if (dry) { Debug.Log($"OKEY eski kayıt denemesi: {moved} taşınırdı{names}"); return; }
            PlayerPrefs.SetInt(Done, 1);
            PlayerPrefs.Save();
            if (moved > 0) Debug.Log($"OKEY eski addan {moved} kayıt alındı");
        }

        static int Values()
        {
            if (RegOpenKeyExW(user, $"Software\\{OldName}\\{OldName}", 0, Read, out var key) != 0) return 0;
            int moved = 0;
            try
            {
                var data = new byte[1 << 16];
                for (int i = 0; ;)
                {
                    var name = new StringBuilder(1024);
                    int nameSize = name.Capacity, size = data.Length;
                    int code = RegEnumValueW(key, i, name, ref nameSize, IntPtr.Zero, out int type, data, ref size);
                    if (code == More && size > data.Length) { data = new byte[size + 1024]; continue; }
                    if (code != 0) break;
                    i++;
                    // Unity adın sonuna "_h" ve özetini ekler.
                    string full = name.ToString();
                    int cut = full.LastIndexOf("_h", StringComparison.Ordinal);
                    if (cut <= 0) continue;
                    string to = full.Substring(0, cut);
                    if (to.StartsWith("unity", StringComparison.OrdinalIgnoreCase) || to.StartsWith("Screenmanager") || PlayerPrefs.HasKey(to)) continue;
                    if (type == Binary) while (size > 0 && data[size - 1] == 0) size--;
                    if (dry) { names += $", {to} ({type}/{size})"; moved++; continue; }
                    if (type == Binary)
                    {
                        PlayerPrefs.SetString(to, Encoding.UTF8.GetString(data, 0, size));
                    }
                    else if (type == Dword && size == 8) PlayerPrefs.SetFloat(to, (float)BitConverter.ToDouble(data, 0));
                    else if (type == Dword && size == 4) PlayerPrefs.SetInt(to, BitConverter.ToInt32(data, 0));
                    else continue;
                    moved++;
                }
            }
            finally { RegCloseKey(key); }
            return moved;
        }

        // Telefonla çekilen fotoğraflar.
        static int Photos()
        {
            string now = Application.persistentDataPath, home = Path.GetDirectoryName(Path.GetDirectoryName(now));
            string from = Path.Combine(home ?? "", OldName, OldName, "Fotograflar"), to = Path.Combine(now, "Fotograflar");
            if (!Directory.Exists(from)) return 0;
            if (dry) { int n = Directory.GetFiles(from).Length; names += $", {n} fotoğraf"; return n; }
            Directory.CreateDirectory(to);
            int moved = 0;
            foreach (string f in Directory.GetFiles(from))
            {
                string t = Path.Combine(to, Path.GetFileName(f));
                if (File.Exists(t)) continue;
                File.Copy(f, t);
                moved++;
            }
            return moved;
        }
    }
}
#endif
