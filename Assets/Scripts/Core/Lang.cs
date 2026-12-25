using System;
using System.Collections.Generic;
using System.Text;

namespace Okey.Core
{
    /// <summary>
    /// Ekrandaki Türkçe yazının İngilizcesini bulur. Oyun kodu Türkçe yazar; çeviri yalnız gösterilirken yapılır.
    /// Sözlük satırı: Türkçesi, sekme, İngilizcesi. {0} yerine geçen parça da ayrıca çevrilir.
    /// </summary>
    public static class Lang
    {
        sealed class Shape
        {
            public string[] Literals;
            public int[] Slots;
            public string Value;
            public int Weight;
        }

        const int Room = 4096;
        static readonly char[] Edges = { ' ', '\n', '\t', '•', '·', '|', '—' };
        static readonly Dictionary<string, string> exact = new Dictionary<string, string>(StringComparer.Ordinal);
        static readonly Dictionary<string, string> folded = new Dictionary<string, string>(StringComparer.Ordinal);
        static readonly Dictionary<int, List<string>> pieces = new Dictionary<int, List<string>>();
        static readonly List<Shape> shapes = new List<Shape>();
        static readonly Dictionary<string, string> cache = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>İngilizce açık mı?</summary>
        public static bool On { get; private set; }
        /// <summary>Tam karşılığı bulunamayan yazılar; yalnız deneme turlarında tutulur.</summary>
        public static HashSet<string> Missed;

        public static void Off() { On = false; cache.Clear(); }

        public static void Load(string table)
        {
            exact.Clear(); folded.Clear(); pieces.Clear(); shapes.Clear(); cache.Clear();
            var rows = new List<(string, string)>();
            foreach (string raw in table.Split('\n'))
            {
                string row = raw.TrimEnd('\r');
                int tab = row.IndexOf('\t');
                if (tab <= 0) continue;
                rows.Add((row.Substring(0, tab).Replace("\\n", "\n"), row.Substring(tab + 1).Replace("\\n", "\n")));
            }
            foreach (var (k, v) in rows) Learn(k, v, true);
            foreach (var (k, v) in rows) Learn(k.Trim(Edges), v.Trim(Edges), false);
            // Uzun satırlar ekranda parça parça da kurulur: ayraçları aynı olan satır parçalarını da öğretir.
            foreach (var (k, v) in rows)
            {
                var a = Cut(k); var b = Cut(v);
                if (a == null || b == null || a.Count != b.Count) continue;
                for (int i = 0; i < a.Count; i++) if (!a[i].fixedPart && !b[i].fixedPart) Learn(a[i].text.Trim(Edges), b[i].text.Trim(Edges), false);
            }
            shapes.Sort((a, b) => b.Weight.CompareTo(a.Weight));
            foreach (var list in pieces.Values) list.Sort((a, b) => b.Length.CompareTo(a.Length));
            On = true;
        }

        static void Learn(string k, string v, bool strong)
        {
            if (k.Length == 0 || exact.ContainsKey(k)) return;
            if (k.IndexOf('{') >= 0 && Parse(k, out var literals, out var slots))
            {
                int weight = 0, other = 0;
                foreach (string l in literals) foreach (char c in l) if (char.IsLetter(c)) weight++; else other++;
                exact[k] = v;
                if (weight >= 2 && slots.Length > 0) shapes.Add(new Shape { Literals = literals, Slots = slots, Value = v, Weight = weight * 16 + (strong ? 8 : 0) + Math.Min(7, other) });
                return;
            }
            exact[k] = v;
            string f = Fold(k);
            if (!folded.ContainsKey(f)) folded[f] = v;
            if (k.Length < 2 || !HasLetter(k)) return;
            int key = Key(k, 0);
            if (!pieces.TryGetValue(key, out var bucket)) pieces[key] = bucket = new List<string>();
            bucket.Add(k);
        }

        static int Key(string s, int at) => s[at] << 16 | s[at + 1];

        static bool Parse(string s, out string[] literals, out int[] slots)
        {
            var l = new List<string>(); var n = new List<int>();
            int from = 0;
            for (int i = 0; i + 2 < s.Length; i++)
                if (s[i] == '{' && s[i + 1] >= '0' && s[i + 1] <= '9' && s[i + 2] == '}')
                {
                    l.Add(s.Substring(from, i - from)); n.Add(s[i + 1] - '0');
                    from = i + 3; i += 2;
                }
            l.Add(s.Substring(from));
            literals = l.ToArray(); slots = n.ToArray();
            return n.Count > 0;
        }

        /// <summary>Gösterilecek yazı. İngilizce kapalıysa verileni olduğu gibi döndürür.</summary>
        public static string T(string s)
        {
            if (!On || string.IsNullOrEmpty(s)) return s;
            if (cache.TryGetValue(s, out string known)) return known;
            string t = Say(s, 0, out bool sure);
            if (!sure) Missed?.Add(s + "\t" + t);
            if (cache.Count >= Room) cache.Clear();
            return cache[s] = t;
        }

        /// <summary>Yalnız hazır sözler çevrilir; oyuncunun kendi yazdığı olduğu gibi kalır.</summary>
        public static string Phrase(string s) => On && s != null && exact.TryGetValue(s, out string t) ? t : s;

        static string Say(string s, int depth, out bool sure)
        {
            sure = true;
            if (!HasLetter(s)) return Numbers(s);
            if (exact.TryGetValue(s, out string t)) return t;
            string core = s.Trim(Edges);
            if (core.Length == 0) return s;
            if (core.Length != s.Length)
            {
                int at = s.IndexOf(core, StringComparison.Ordinal);
                return s.Substring(0, at) + Say(core, depth, out sure) + s.Substring(at + core.Length);
            }
            if (Cased(s, out t)) return t;
            // “[E] …” satırında tuş olduğu gibi kalır.
            int key = s[0] == '[' ? s.IndexOf("] ", StringComparison.Ordinal) : -1;
            if (key > 0 && exact.TryGetValue(s.Substring(key + 2), out t)) return s.Substring(0, key + 2) + t;
            if (depth > 7) { sure = false; return Numbers(s); }
            if (Shaped(s, depth, out t, out sure)) return t;

            var parts = Cut(s);
            if (parts != null) return Join(parts, depth, out sure);
            if (s.Length > 2 && s[0] == '“' && s[s.Length - 1] == '”') return "“" + Say(s.Substring(1, s.Length - 2), depth + 1, out sure) + "”";
            // “Garson: …” gibi satırlarda konuşan ve söz ayrı ayrı bulunur.
            int colon = s.IndexOf(": ", StringComparison.Ordinal);
            string who = colon > 0 ? s.Substring(0, colon + 1) : "", rest = colon > 0 ? s.Substring(colon + 2) : "", head = null;
            bool known = colon > 0 && (exact.TryGetValue(who, out head) || exact.TryGetValue(who + " ", out head));
            parts = known ? null : Sentences(s);
            if (parts != null) return Join(parts, depth, out sure);
            if (colon > 0)
            {
                if (!known) head = Say(s.Substring(0, colon), depth + 1, out known) + ":";
                string tail = Say(rest, depth + 1, out sure);
                sure &= known;
                return head.TrimEnd() + " " + tail;
            }
            int number = 0;
            while (number < s.Length && !char.IsLetter(s[number]) && s[number] != ' ' && s[number] != '(' && s[number] != '“') number++;
            if (number > 0 && number + 1 < s.Length && s[number] == ' ') return Numbers(s.Substring(0, number)) + " " + Say(s.Substring(number + 1), depth + 1, out sure);

            var list = s.Split(new[] { ", " }, StringSplitOptions.None);
            if (list.Length > 1)
            {
                bool all = true;
                for (int i = 0; i < list.Length && all; i++) { list[i] = Say(list[i], depth + 1, out bool ok); all &= ok; }
                if (all) return string.Join(", ", list);
            }
            sure = false;
            return Patch(s);
        }

        static string Join(List<(string text, bool fixedPart)> parts, int depth, out bool sure)
        {
            var b = new StringBuilder();
            sure = true;
            foreach (var (text, fixedPart) in parts)
                if (fixedPart) b.Append(text);
                else { b.Append(Say(text, depth + 1, out bool ok)); sure &= ok; }
            return b.ToString();
        }

        // Büyük ya da küçük harfe çevrilmiş söz: karşılığı da aynı biçimde yazılır.
        static bool Cased(string s, out string t)
        {
            if (!folded.TryGetValue(Fold(s), out t)) return false;
            bool upper = true;
            foreach (char c in s) if (char.IsLetter(c) && char.IsLower(c)) { upper = false; break; }
            if (upper && s.Length > 1) t = t.ToUpperInvariant();
            else if (char.IsLower(s[0]) && t.Length > 1 && !char.IsUpper(t[1])) t = char.ToLowerInvariant(t[0]) + t.Substring(1);
            return true;
        }

        static string Fold(string s)
        {
            var b = new StringBuilder(s.Length);
            foreach (char c in s) b.Append(c == 'I' || c == 'İ' || c == 'ı' ? 'i' : char.ToLowerInvariant(c));
            return b.ToString();
        }

        static bool Shaped(string s, int depth, out string t, out bool sure)
        {
            foreach (var shape in shapes)
            {
                var l = shape.Literals;
                string last = l[l.Length - 1];
                if (l[0].Length > 0 && (l[0][0] != s[0] || !s.StartsWith(l[0], StringComparison.Ordinal))) continue;
                if (last.Length > 0 && (last[last.Length - 1] != s[s.Length - 1] || !s.EndsWith(last, StringComparison.Ordinal))) continue;
                int at = l[0].Length, end = s.Length - last.Length;
                if (at > end) continue;
                var got = new string[10];
                bool fits = true;
                for (int i = 1; i < l.Length && fits; i++)
                {
                    int next = i == l.Length - 1 ? end : s.IndexOf(l[i], at, end - at, StringComparison.Ordinal);
                    if (next < 0) { fits = false; break; }
                    string part = s.Substring(at, next - at);
                    if (Broken(part) || Glued(l[i - 1], part)) { fits = false; break; }
                    if (got[shape.Slots[i - 1]] == null) got[shape.Slots[i - 1]] = part;
                    at = next + (i == l.Length - 1 ? 0 : l[i].Length);
                }
                if (!fits) continue;
                sure = true;
                for (int i = 0; i < got.Length; i++)
                    if (!string.IsNullOrEmpty(got[i]))
                    {
                        // Boşluklu bir ada denk gelen parça (kişi, mekân adı) çevrilmese de tamam sayılır.
                        got[i] = Say(got[i], depth + 1, out _);
                    }
                var b = new StringBuilder(shape.Value);
                for (int i = 0; i < got.Length; i++) if (got[i] != null) b.Replace("{" + i + "}", got[i]);
                t = b.ToString();
                return true;
            }
            t = null; sure = false;
            return false;
        }

        // Kısa bir söz (“tur”) uzun bir kelimenin (“turnuva”) başına denk gelmesin.
        static bool Glued(string literal, string part)
        {
            if (part.Length == 0 || !char.IsLetter(part[0]) || literal.Length == 0 || !char.IsLetter(literal[literal.Length - 1])) return false;
            int run = 0;
            while (run < literal.Length && char.IsLetter(literal[literal.Length - 1 - run])) run++;
            return run < 5;
        }

        static bool Broken(string s)
        {
            foreach (char c in s) if (c == '\n' || c == '•' || c == '|' || c == '·') return true;
            return s.Contains("   ");
        }

        // Ayraçlardan ve renk etiketlerinden böler; ayraçsız yazıda null.
        static List<(string text, bool fixedPart)> Cut(string s)
        {
            List<(string, bool)> parts = null;
            int from = 0, i = 0;
            while (i < s.Length)
            {
                int n = Mark(s, i);
                if (n == 0) { i++; continue; }
                parts ??= new List<(string, bool)>();
                if (i > from) parts.Add((s.Substring(from, i - from), false));
                parts.Add((s.Substring(i, n), true));
                i += n; from = i;
            }
            if (parts == null) return null;
            if (from < s.Length) parts.Add((s.Substring(from), false));
            return parts;
        }

        static int Mark(string s, int i)
        {
            char c = s[i];
            if (c == '<')
            {
                int close = s.IndexOf('>', i);
                return close > i && close - i < 24 && (s[i + 1] == '/' || char.IsLetter(s[i + 1])) ? close - i + 1 : 0;
            }
            if (c != ' ' && c != '\n' && c != '•' && c != '|') return 0;
            int n = 0; bool mark = false; int gap = 0;
            while (i + n < s.Length)
            {
                char x = s[i + n];
                if (x == ' ') gap++;
                else if (x == '\n' || x == '•' || x == '|' || x == '·' || x == '—') mark = true;
                else break;
                n++;
            }
            return mark || gap >= 3 ? n : 0;
        }

        static List<(string text, bool fixedPart)> Sentences(string s)
        {
            List<(string, bool)> parts = null;
            int from = 0;
            for (int i = 1; i + 2 < s.Length; i++)
            {
                if (s[i + 1] != ' ' || s[i] != '.' && s[i] != '!' && s[i] != '?' && s[i] != '…' && s[i] != '”') continue;
                if (s[i] == '.' && !char.IsLetter(s[i - 1]) && s[i - 1] != '”' && s[i - 1] != '\'' && s[i - 1] != ')' && !(char.IsDigit(s[i - 1]) && i - from > 6)) continue;
                char next = s[i + 2];
                if (!char.IsUpper(next) && !char.IsDigit(next) && next != '“' && next != '$') continue;
                parts ??= new List<(string, bool)>();
                parts.Add((s.Substring(from, i + 1 - from), false));
                parts.Add((" ", true));
                from = i + 2; i = from;
            }
            if (parts == null) return null;
            parts.Add((s.Substring(from), false));
            return parts;
        }

        // Son çare: bilinen en uzun parçaları yerinde değiştirir.
        static string Patch(string s)
        {
            var b = new StringBuilder();
            int i = 0, plain = 0;
            while (i < s.Length)
            {
                string hit = null;
                if (i + 1 < s.Length && pieces.TryGetValue(Key(s, i), out var bucket))
                    foreach (string k in bucket)
                    {
                        if (k.Length > s.Length - i || string.CompareOrdinal(s, i, k, 0, k.Length) != 0) continue;
                        if (char.IsLetterOrDigit(k[0]) && i > 0 && (char.IsLetterOrDigit(s[i - 1]) || s[i - 1] == '\'')) continue;
                        int end = i + k.Length;
                        if (char.IsLetterOrDigit(k[k.Length - 1]) && end < s.Length && (char.IsLetterOrDigit(s[end]) || s[end] == '\'')) continue;
                        hit = k;
                        break;
                    }
                if (hit == null) { i++; continue; }
                b.Append(Numbers(s.Substring(plain, i - plain))).Append(exact[hit]);
                i += hit.Length; plain = i;
            }
            return b.Append(Numbers(s.Substring(plain))).ToString();
        }

        static bool HasLetter(string s)
        {
            foreach (char c in s) if (char.IsLetter(c)) return true;
            return false;
        }

        /// <summary>1.250,50 biçimini 1,250.50 yapar; %40 da 40% olur.</summary>
        static string Numbers(string s)
        {
            StringBuilder b = null;
            for (int i = 0; i < s.Length; i++)
            {
                if (!char.IsDigit(s[i]) || i > 0 && (char.IsLetterOrDigit(s[i - 1]) || s[i - 1] == '.' || s[i - 1] == ',')) continue;
                int e = i;
                while (e < s.Length && char.IsDigit(s[e])) e++;
                int first = e - i, whole = e;
                while (first <= 3 && Three(s, whole)) whole += 4;
                int frac = whole;
                if (frac + 1 < s.Length && s[frac] == ',' && char.IsDigit(s[frac + 1])) { frac++; while (frac < s.Length && char.IsDigit(s[frac])) frac++; }
                bool tail = frac < s.Length && (char.IsDigit(s[frac]) || s[frac] == '.' && frac + 1 < s.Length && char.IsDigit(s[frac + 1]) || s[frac] == ',' && frac + 1 < s.Length && char.IsDigit(s[frac + 1]));
                bool percent = i > 0 && s[i - 1] == '%';
                if (!tail && (whole > e || frac > whole || percent))
                {
                    b ??= new StringBuilder(s);
                    for (int k = e; k < whole; k += 4) b[k] = ',';
                    if (frac > whole) b[whole] = '.';
                    if (percent) for (int k = i; k <= frac; k++) b[k - 1] = k < frac ? b[k] : '%';
                }
                i = frac - 1;
                if (i < e - 1) i = e - 1;
            }
            return b?.ToString() ?? s;
        }

        static bool Three(string s, int at) => at + 3 < s.Length + 0 && s[at] == '.' && char.IsDigit(s[at + 1]) && char.IsDigit(s[at + 2]) && char.IsDigit(s[at + 3])
            && !(at + 4 < s.Length && char.IsDigit(s[at + 4]));
    }
}
