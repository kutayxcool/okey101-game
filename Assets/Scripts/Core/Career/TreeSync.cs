using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Okey.Core.Career
{
    /// <summary>
    /// Aynı veri ağacını birkaç bilgisayarda eşit tutar. Herkes kendi kopyasını serbestçe değiştirir; Take() yalnız değişeni kısa
    /// satırlar hâlinde verir, kurucu bunları sıraya dizip herkese dağıtır, Apply() yerine işler. Sayaçlar fark olarak toplanır:
    /// iki kişi aynı anda mal koyarsa ikisi de sayılır. Öteki alanlarda kurucunun sırasında sonra gelen geçerlidir.
    /// </summary>
    public sealed class TreeSync
    {
        enum Kind { Leaf, Object, Array, Tally, Keyed, Valued }
        enum Rule { Set, Sum, Bits }

        sealed class Shape
        {
            public Type T;
            public Kind K;
            public FieldInfo[] F;
            public Shape[] S;
            public Rule[] R;
            public Shape Item;
            public FieldInfo[] Key;     // Keyed: kimliği; boşsa sırası
        }

        sealed class Node
        {
            public object V;
            public Node[] C;
            public List<string> Keys;
            public List<Node> Items;
            public Dictionary<string, int> Count;
        }

        // ---------- Alanların türü ----------

        /// <summary>Kişisel kalan alanlar: “Sınıf.alan”.</summary>
        static readonly HashSet<string> own = new HashSet<string>
        {
            "CraftData.trips", "CraftData.tripDay", "CraftData.tripEnd", "CraftData.tasted", "CraftData.satchel", "CraftData.bag",
            "ContrabandData.treat", "EstateData.snack", "EstateData.wash", "VenueData.clock"
        };

        /// <summary>Fark olarak toplanan sayaçlar.</summary>
        static readonly HashSet<string> sums = new HashSet<string>
        {
            "CareerData.fame", "CareerData.owed", "CareerData.kasa",
            "GardenData.seeds", "GardenData.gear", "GardenData.good", "GardenData.wraps", "GardenData.grown", "GardenData.died", "GardenData.packed", "CraftData.shelf", "CraftData.leaf", "CraftData.skill", "CraftData.sold", "Recipe.made",
            "ContrabandData.leaf", "ContrabandData.dirty", "ContrabandData.washed", "ContrabandData.washedAll", "ContrabandData.searches",
            "ContrabandData.caught", "ContrabandData.slipped", "ContrabandData.escapes",
            "PearlData.grip", "PearlData.fights", "PearlData.wins", "PearlData.paid",
            "BikerData.bought", "BikerData.visits", "BikerData.total", "BikerData.paid",
            "BuyerData.favour", "BuyerData.bought", "BuyerData.sold", "QuarterData.sway", "SellerData.owed", "SellerData.under", "SellerData.sold",
            "FirmData.till", "FirmData.earned", "RideData.wear", "RideData.metres", "RideData.burnt", "RivalData.share", "NeighbourData.favour",
            "LiveData.ready", "LiveTable.cash", "VenueData.stock", "VenueData.till", "VenueData.earned", "VenueData.dirt", "VenueData.rating", "VenueData.heat", "VenueData.pot", "VenueData.common",
            "DayBook.served", "DayBook.lost", "DayBook.turned", "DayBook.guests", "DayBook.sales", "DayBook.spent", "DayBook.wages", "DayBook.fines",
            "DayBook.sold", "DayBook.missed", "DayBook.den", "DayBook.house", "DayBook.slots", "DayBook.posts", "DayBook.crafts", "DayBook.crafted",
            "WorkerData.work", "WorkerData.bond", "HouseData.trust", "HouseData.tables", "HouseData.slots", "HouseData.total",
            "PostData.done", "PostData.late", "PostData.lost", "PostData.sales", "PostData.tips", "PostData.total"
        };

        /// <summary>Yalnız eklenen bayraklar: iki kişi ayrı bitleri açarsa ikisi de kalır.</summary>
        static readonly HashSet<string> bits = new HashSet<string>
        {
            "CareerData.stones", "CraftData.places", "BuyerData.met", "QuarterData.crowned", "VenueData.gear", "VenueData.grown", "VenueData.stars", "DecorData.owned"
        };

        // Listedeki parçayı tanıtan alan; boş: sırasıyla tanınır. Yazılmayan sınıflar bütün değerleriyle tanınır.
        static readonly Dictionary<string, string> keys = new Dictionary<string, string>
        {
            ["PotData"] = "Spot", ["RideData"] = "model", ["BuyerOrder"] = "buyer", ["VenueData"] = "kind", ["FirmData"] = "kind", ["WorkerData"] = "name", ["TabData"] = "who",
            ["DropData"] = "id", ["Recipe"] = "", ["SellerData"] = "", ["LiveData"] = "kind", ["LiveTable"] = "spot", ["LiveParty"] = "id", ["LiveGuest"] = "", ["LiveWorker"] = "name"
        };

        static readonly Dictionary<Type, Shape> shapes = new Dictionary<Type, Shape>();

        /// <summary>Verilen alanlarda, bütün değerleriyle tanınan sınıf listeleri. Parçası yerinde değişen sınıf burada kalmamalı: keys'e yazılır.</summary>
        public static string[] Loose(IEnumerable<string> fields)
        {
            var found = new SortedSet<string>();
            var seen = new HashSet<Shape>();
            void Walk(Shape s)
            {
                if (s == null || !seen.Add(s)) return;
                if (s.K == Kind.Valued && !Plain(s.Item.T)) found.Add(s.Item.T.Name);
                Walk(s.Item);
                if (s.S != null) foreach (var o in s.S) Walk(o);
            }
            foreach (string f in fields) Walk(Of(typeof(CareerData).GetField(f).FieldType));
            return found.ToArray();
        }

        static bool Plain(Type t) => t.IsPrimitive || t == typeof(string) || t.IsEnum;

        static Shape Of(Type t)
        {
            if (shapes.TryGetValue(t, out var s)) return s;
            shapes[t] = s = new Shape { T = t };
            if (Plain(t)) return s;
            if (t.IsArray)
            {
                s.K = Kind.Array;
                s.Item = Of(t.GetElementType());
                return s;
            }
            if (t.IsGenericType)
            {
                var of = t.GetGenericArguments()[0];
                s.Item = Of(of);
                s.K = of == typeof(Packs) ? Kind.Tally : keys.ContainsKey(of.Name) ? Kind.Keyed : Kind.Valued;
                if (s.K == Kind.Keyed) s.Key = keys[of.Name].Length == 0 ? new FieldInfo[0] : new[] { of.GetField(keys[of.Name]) };
                return s;
            }
            s.K = Kind.Object;
            s.F = t.GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => !f.IsInitOnly && !f.IsNotSerialized && !own.Contains(t.Name + "." + f.Name)).ToArray();
            Fill(s);
            return s;
        }

        static void Fill(Shape s)
        {
            s.S = s.F.Select(f => Of(f.FieldType)).ToArray();
            s.R = s.F.Select(f => s.T.Name + "." + f.Name).Select(n => sums.Contains(n) ? Rule.Sum : bits.Contains(n) ? Rule.Bits : Rule.Set).ToArray();
        }

        // ---------- Yazı ----------

        static readonly CultureInfo plain = CultureInfo.InvariantCulture;

        static string Text(object v) => v switch
        {
            null => "\\0",
            string s => Safe(s),
            float f => f.ToString("R", plain),
            double d => d.ToString("R", plain),
            bool b => b ? "1" : "0",
            Enum e => Convert.ToInt64(e, plain).ToString(plain),
            _ => Convert.ToString(v, plain)
        };

        // Yolun ve satırın ayraçları kaçırılır.
        static string Safe(string s)
        {
            if (s.IndexOfAny(new[] { '\\', '/', '\n', '\r', '\t', ';' }) < 0) return s;
            var b = new StringBuilder(s.Length + 8);
            foreach (char c in s)
                b.Append(c switch { '\\' => "\\\\", '/' => "\\s", '\n' => "\\n", '\r' => "\\r", '\t' => "\\t", ';' => "\\c", _ => c.ToString() });
            return b.ToString();
        }

        static string Raw(string s)
        {
            if (s == "\\0") return null;
            if (s.IndexOf('\\') < 0) return s;
            var b = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
                b.Append(s[i] != '\\' || i + 1 >= s.Length ? s[i] : s[++i] switch { 's' => '/', 'n' => '\n', 'r' => '\r', 't' => '\t', 'c' => ';', _ => '\\' });
            return b.ToString();
        }

        static object Value(string s, Type t) => t == typeof(string) ? Raw(s) : t == typeof(bool) ? s == "1"
            : t.IsEnum ? Enum.ToObject(t, long.Parse(s, plain)) : t == typeof(float) ? float.Parse(s, plain) : Convert.ChangeType(s, t, plain);

        static object Plus(object a, string by) => a switch
        {
            int i => unchecked(i + (int)long.Parse(by, plain)),
            long l => l + long.Parse(by, plain),
            float f => (float)(f + double.Parse(by, plain)),
            double d => d + double.Parse(by, plain),
            _ => a
        };

        static string Minus(object a, object b) => a switch
        {
            int i => ((long)i - (int)b).ToString(plain),
            long l => (l - (long)b).ToString(plain),
            float f => ((double)f - (float)b).ToString("R", plain),
            _ => ((double)a - (double)b).ToString("R", plain)
        };

        static string KeyOf(Shape list, object item, int index)
        {
            if (list.K == Kind.Keyed) return list.Key.Length == 0 ? index.ToString(plain) : Text(list.Key[0].GetValue(item));
            if (list.Item.K == Kind.Leaf) return Text(item);
            return string.Join(";", list.Item.F.Select(f => Text(f.GetValue(item))));
        }

        static object Born(Shape list, string key)
        {
            if (list.Item.K == Kind.Leaf) return Value(key, list.Item.T);
            object o = Activator.CreateInstance(list.Item.T);
            if (list.K == Kind.Keyed) { if (list.Key.Length > 0) list.Key[0].SetValue(o, Value(key, list.Key[0].FieldType)); return o; }
            var part = key.Split(';');
            for (int i = 0; i < part.Length && i < list.Item.F.Length; i++) list.Item.F[i].SetValue(o, Value(part[i], list.Item.F[i].FieldType));
            return o;
        }

        // ---------- Ağacın kopyası ----------

        static object Zero(Type t) => t == typeof(string) ? null : Activator.CreateInstance(t);

        static Node Read(Shape s, object live)
        {
            var n = new Node();
            switch (s.K)
            {
                case Kind.Leaf: n.V = live; break;
                case Kind.Object: if (live != null) n.C = s.F.Select((f, i) => Read(s.S[i], f.GetValue(live))).ToArray(); break;
                case Kind.Array: n.C = live is Array a ? a.Cast<object>().Select(x => Read(s.Item, x)).ToArray() : new Node[0]; break;
                case Kind.Tally: n.Count = Tally((List<Packs>)live); break;
                default:
                    var list = (IList)live;
                    n.Keys = new List<string>();
                    n.Items = s.K == Kind.Keyed ? new List<Node>() : null;
                    for (int i = 0; list != null && i < list.Count; i++)
                    {
                        n.Keys.Add(KeyOf(s, list[i], i));
                        n.Items?.Add(Read(s.Item, list[i]));
                    }
                    break;
            }
            return n;
        }

        static string PackKey(Packs p) => p.recipe.ToString(plain) + ";" + p.grade.ToString(plain);

        static Dictionary<string, int> Tally(List<Packs> list)
        {
            var d = new Dictionary<string, int>();
            if (list != null) foreach (var p in list) if (p.count != 0) d[PackKey(p)] = (d.TryGetValue(PackKey(p), out int n) ? n : 0) + p.count;
            return d;
        }

        // ---------- Değişeni bulma ----------

        readonly object root;
        readonly Shape shape;
        readonly Node sent;
        readonly bool follows;
        readonly Dictionary<string, int> flying = new Dictionary<string, int>();     // yolda olan, sırası gelmemiş kendi yazdıklarımız
        readonly Queue<List<string>> batches = new Queue<List<string>>();
        List<string> ops;

        /// <param name="only">Kökün eşitlenecek alanları; verilmezse hepsi.</param>
        /// <param name="guest">Kurucu değil: gönderdikleri Acked() gelene kadar yolda sayılır.</param>
        /// <param name="basis">Karşı tarafta bilinen hâl; verilmezse şimdiki hâl.</param>
        public TreeSync(object live, string[] only, bool guest, object basis = null)
        {
            (root, follows) = (live, guest);
            var t = live.GetType();
            if (only == null) shape = Of(t);
            else
            {
                shape = new Shape { T = t, K = Kind.Object, F = only.Select(n => t.GetField(n) ?? throw new ArgumentException(n)).ToArray() };
                Fill(shape);
            }
            sent = Read(shape, basis ?? live);
        }

        public int Count => shape.F.Length;

        /// <summary>Son çağrıdan beri burada değişenler. part verilirse kökün yalnız o alanına bakılır.</summary>
        public List<string> Take(int part = -1)
        {
            ops = new List<string>();
            for (int i = 0; i < shape.F.Length; i++) if (part < 0 || part == i) Diff(shape.S[i], shape.R[i], sent.C[i], shape.F[i].GetValue(root), shape.F[i].Name);
            if (!follows || ops.Count == 0) return ops;
            var mine = new List<string>();
            foreach (string o in ops)
            {
                if (o[0] is '~' or '|') continue;
                string at = Mark(o);
                mine.Add(at);
                flying[at] = (flying.TryGetValue(at, out int n) ? n : 0) + 1;
            }
            batches.Enqueue(mine);
            return ops;
        }

        // Yoldaki işin izi: değer yazımı yoluyla, ekleme ve çıkarma aynı parçanın kimliğiyle tutulur.
        static string Mark(string op)
        {
            int tab = op.IndexOf('\t');
            string path = tab < 0 ? op.Substring(1) : op.Substring(1, tab - 1);
            return op[0] is '+' or '-' ? "±" + path : path;
        }

        /// <summary>Kurucu en eski gönderimizi sıraya koydu.</summary>
        public void Acked()
        {
            if (batches.Count == 0) return;
            foreach (string at in batches.Dequeue())
                if (--flying[at] <= 0) flying.Remove(at);
        }

        void Diff(Shape s, Rule r, Node n, object live, string path)
        {
            switch (s.K)
            {
                case Kind.Leaf:
                    if (Equals(n.V, live)) return;
                    if (r == Rule.Sum && live != null && !(live is string)) ops.Add("~" + path + "\t" + Minus(live, n.V));
                    else if (r == Rule.Bits && live is int now && (now & (int)n.V) == (int)n.V) ops.Add("|" + path + "\t" + Text(now & ~(int)n.V));
                    else ops.Add("=" + path + "\t" + Text(live));
                    n.V = live;
                    return;

                case Kind.Object:
                    if (live == null)
                    {
                        if (n.C == null) return;
                        n.C = null;
                        ops.Add("0" + path);
                        return;
                    }
                    if (n.C == null)
                    {
                        ops.Add("1" + path);
                        n.C = Read(s, Activator.CreateInstance(s.T)).C;
                    }
                    for (int i = 0; i < s.F.Length; i++) Diff(s.S[i], s.R[i], n.C[i], s.F[i].GetValue(live), path + "/" + s.F[i].Name);
                    return;

                case Kind.Array:
                    var a = live as Array;
                    int len = a?.Length ?? 0;
                    if (len != n.C.Length)
                    {
                        ops.Add("#" + path + "\t" + len.ToString(plain));
                        Resize(s, n, len);
                    }
                    for (int i = 0; i < len; i++)
                    {
                        object v = a.GetValue(i);
                        if (s.Item.K == Kind.Leaf && Equals(n.C[i].V, v)) continue;
                        Diff(s.Item, r, n.C[i], v, path + "/" + i.ToString(plain));
                    }
                    return;

                case Kind.Tally:
                    var have = Tally((List<Packs>)live);
                    foreach (string k in have.Keys.Union(n.Count.Keys).ToArray())
                    {
                        int d = (have.TryGetValue(k, out int x) ? x : 0) - (n.Count.TryGetValue(k, out int y) ? y : 0);
                        if (d != 0) ops.Add("~" + path + "/" + k + "\t" + d.ToString(plain));
                    }
                    n.Count = have;
                    return;

                case Kind.Keyed:
                    var list = (IList)live;
                    int count = list?.Count ?? 0;
                    var seen = new HashSet<string>();
                    for (int i = 0; i < count; i++) seen.Add(KeyOf(s, list[i], i));
                    for (int i = n.Keys.Count - 1; i >= 0; i--)
                    {
                        if (seen.Contains(n.Keys[i])) continue;
                        ops.Add("-" + path + "/" + n.Keys[i]);
                        n.Keys.RemoveAt(i);
                        n.Items.RemoveAt(i);
                    }
                    seen.Clear();
                    for (int i = 0; i < count; i++)
                    {
                        string k = KeyOf(s, list[i], i);
                        if (!seen.Add(k)) continue;
                        int at = n.Keys.IndexOf(k);
                        if (at < 0)
                        {
                            ops.Add("+" + path + "/" + k);
                            at = n.Keys.Count;
                            n.Keys.Add(k);
                            n.Items.Add(Read(s.Item, Born(s, k)));
                        }
                        Diff(s.Item, Rule.Set, n.Items[at], list[i], path + "/" + k);
                    }
                    return;

                default:
                    var all = (IList)live;
                    int m = all?.Count ?? 0;
                    bool same = m == n.Keys.Count;
                    var fresh = new List<string>(m);
                    for (int i = 0; i < m; i++)
                    {
                        fresh.Add(KeyOf(s, all[i], i));
                        same &= i < n.Keys.Count && fresh[i] == n.Keys[i];
                    }
                    if (same) return;
                    var left = new List<string>(n.Keys);
                    var added = new List<string>();
                    foreach (string k in fresh) if (!left.Remove(k)) added.Add(k);
                    foreach (string k in left) ops.Add("-" + path + "/" + k);
                    foreach (string k in added) ops.Add("+" + path + "/" + k);
                    n.Keys = fresh;
                    return;
            }
        }

        static void Resize(Shape s, Node n, int len)
        {
            var c = new Node[len];
            for (int i = 0; i < len; i++) c[i] = i < n.C.Length ? n.C[i] : Read(s.Item, s.Item.K == Kind.Leaf ? Zero(s.Item.T) : null);
            n.C = c;
        }

        // ---------- Geleni işleme ----------

        string[] way;
        char op;
        string arg, full;

        /// <summary>Son Apply çağrılarında başkasının değiştirdiği kök alanlar; okuyan boşaltır.</summary>
        public readonly HashSet<string> Touched = new HashSet<string>();
        /// <summary>Listelere giren ve çıkan parçalar, yollarıyla: görüntüsü yeniden kurulacak şeyler buradan anlaşılır.</summary>
        public readonly HashSet<string> Rebuilt = new HashSet<string>();

        /// <summary>Başkasının değişiklikleri, kurucunun sırasıyla.</summary>
        public void Apply(IEnumerable<string> lines)
        {
            foreach (string line in lines)
            {
                if (line.Length < 2) continue;
                int tab = line.IndexOf('\t');
                op = line[0];
                full = tab < 0 ? line.Substring(1) : line.Substring(1, tab - 1);
                arg = tab < 0 ? "" : line.Substring(tab + 1);
                // Aynı yere bizim de yolda bir yazımız var: kurucunun sırasında bizimki sonra gelecek, sonunda o kalır.
                if (!(op is '+' or '-' or '~' or '|') && flying.ContainsKey(full)) continue;
                way = full.Split('/');
                int f = Array.FindIndex(shape.F, x => x.Name == way[0]);
                if (f < 0) continue;
                object was = shape.F[f].GetValue(root), now;
                try { now = Go(shape.S[f], sent.C[f], was, 1, true); }
                catch (Exception e) when (e is FormatException || e is OverflowException || e is InvalidCastException) { continue; } // bozuk satır
                if (!ReferenceEquals(was, now)) shape.F[f].SetValue(root, now);
                Touched.Add(way[0]);
                if (op is '+' or '-') Rebuilt.Add(full);
            }
        }

        // Alanın yeni değerini döndürür. real: canlı veri var; yoksa (yerelde silinmişse) yalnız kopya güncellenir.
        object Go(Shape s, Node n, object live, int i, bool real)
        {
            bool last = i == way.Length;
            switch (s.K)
            {
                case Kind.Leaf:
                    bool same = real && Equals(live, n.V);
                    if (op == '=')
                    {
                        n.V = Value(arg, s.T);
                        return same ? n.V : live;
                    }
                    if (op == '|')
                    {
                        n.V = (int)n.V | int.Parse(arg, plain);
                        return same ? n.V : real ? (int)live | int.Parse(arg, plain) : live;
                    }
                    if (op != '~') return live;
                    n.V = Plus(n.V, arg);
                    return same ? n.V : real ? Plus(live, arg) : live;

                case Kind.Object:
                    if (last && op == '0') { n.C = null; return null; }
                    if (n.C == null) n.C = Read(s, Activator.CreateInstance(s.T)).C;
                    if (real) live ??= Activator.CreateInstance(s.T);
                    if (last) return live;
                    int f = Array.FindIndex(s.F, x => x.Name == way[i]);
                    if (f < 0) return live;
                    object was = real ? s.F[f].GetValue(live) : null, now = Go(s.S[f], n.C[f], was, i + 1, real);
                    if (real && !ReferenceEquals(was, now)) s.F[f].SetValue(live, now);
                    return live;

                case Kind.Array:
                    if (last && op != '#') return live;
                    int k = int.Parse(last ? arg : way[i], plain), need = last ? k : Math.Max(n.C.Length, k + 1);
                    if (need > 100000 || k < 0) return live;
                    if (need != n.C.Length) Resize(s, n, need);
                    var a = live as Array;
                    if (real && (a?.Length ?? -1) != need && (last || (a?.Length ?? 0) < need))
                    {
                        var b = Array.CreateInstance(s.Item.T, need);
                        if (a != null) Array.Copy(a, b, Math.Min(a.Length, need));
                        a = b;
                    }
                    if (last) return a;
                    object old = real ? a.GetValue(k) : null, next = Go(s.Item, n.C[k], old, i + 1, real);
                    if (real && !ReferenceEquals(old, next)) a.SetValue(next, k);
                    return a;

                case Kind.Tally:
                    if (last) return live;
                    int by = int.Parse(arg, plain);
                    int left = Math.Max(0, (n.Count.TryGetValue(way[i], out int had) ? had : 0) + by);
                    if (left == 0) n.Count.Remove(way[i]); else n.Count[way[i]] = left;
                    if (!real) return live;
                    var packs = (List<Packs>)live ?? new List<Packs>();
                    var p = packs.Find(x => PackKey(x) == way[i]);
                    if (p == null)
                    {
                        if (by <= 0) return packs;
                        var id = way[i].Split(';');
                        packs.Add(p = new Packs { recipe = int.Parse(id[0], plain), grade = int.Parse(id[1], plain) });
                    }
                    p.count = Math.Max(0, p.count + by);
                    if (p.count == 0) packs.Remove(p);
                    return packs;

                default:
                    if (last) return live;
                    var list = (IList)live;
                    if (real) list ??= (IList)Activator.CreateInstance(s.T);
                    string key = way[i];
                    int at = n.Keys.IndexOf(key), here = -1;
                    for (int q = 0; real && q < list.Count && here < 0; q++) if (KeyOf(s, list[q], q) == key) here = q;
                    if (i + 1 == way.Length)
                    {
                        // Eşi olabilen parçalar sayılır: iki kişinin eklediği aynı şey iki tanedir.
                        if (s.K == Kind.Keyed && flying.ContainsKey("±" + full)) return list;
                        if (op == '+')
                        {
                            if (s.K == Kind.Keyed && at >= 0) return list;
                            n.Keys.Add(key);
                            n.Items?.Add(Read(s.Item, Born(s, key)));
                            if (real && (s.K == Kind.Valued || here < 0)) list.Add(Born(s, key));
                        }
                        else if (op == '-')
                        {
                            if (at < 0) return list; // zaten çıkmış
                            n.Keys.RemoveAt(at);
                            n.Items?.RemoveAt(at);
                            if (here >= 0) list.RemoveAt(here);
                        }
                        return list;
                    }
                    if (s.K != Kind.Keyed || at < 0) return list;
                    Go(s.Item, n.Items[at], here < 0 ? null : list[here], i + 1, here >= 0);
                    return list;
            }
        }

        // ---------- Karşılaştırma ve onarma ----------

        /// <summary>Yolda ya da gönderilmemiş bir şeyimiz yok: kurucuyla karşılaştırılabilir.</summary>
        public bool Quiet => batches.Count == 0;

        /// <summary>Kökün bir alanının özeti; kopyalar eşitse aynı sayıdır.</summary>
        public uint Hash(int part)
        {
            var b = new StringBuilder();
            Write(shape.S[part], shape.F[part].GetValue(root), "", b);
            uint h = 2166136261;
            for (int i = 0; i < b.Length; i++) h = unchecked((h ^ b[i]) * 16777619);
            return h;
        }

        /// <summary>Alanın sıfırdan kurulan tam hâli; Repair() ile okunur.</summary>
        public List<string> Whole(int part) => new TreeSync(root, shape.F.Select(f => f.Name).ToArray(), false, Activator.CreateInstance(shape.T)).Take(part);

        /// <summary>Kopya nadiren kurucudan ayrılırsa alan onun tam hâline getirilir; yalnız farklı olan yerler değişir.</summary>
        public void Repair(int part, IEnumerable<string> whole)
        {
            var names = shape.F.Select(f => f.Name).ToArray();
            object right = Activator.CreateInstance(shape.T);
            new TreeSync(right, names, false).Apply(whole);
            Apply(new TreeSync(right, names, false, root).Take(part));
        }

        /// <summary>Ağacın sıradan bağımsız dökümü: iki kopya eşitse aynı yazıdır.</summary>
        public string Dump()
        {
            var b = new StringBuilder();
            for (int i = 0; i < shape.F.Length; i++) Write(shape.S[i], shape.F[i].GetValue(root), shape.F[i].Name, b);
            return b.ToString();
        }

        static void Write(Shape s, object live, string path, StringBuilder b)
        {
            switch (s.K)
            {
                case Kind.Leaf: b.Append(path).Append('=').Append(live is float f ? f.ToString("F3", plain) : Text(live)).Append('\n'); break;
                case Kind.Object: if (live != null) for (int i = 0; i < s.F.Length; i++) Write(s.S[i], s.F[i].GetValue(live), path + "/" + s.F[i].Name, b); break;
                case Kind.Array: if (live is Array a) for (int i = 0; i < a.Length; i++) Write(s.Item, a.GetValue(i), path + "/" + i, b); break;
                case Kind.Tally: foreach (var p in Tally((List<Packs>)live).OrderBy(x => x.Key, StringComparer.Ordinal)) b.Append(path).Append('/').Append(p.Key).Append('=').Append(p.Value).Append('\n'); break;
                default:
                    if (!(live is IList list)) break;
                    var parts = new List<string>();
                    for (int i = 0; i < list.Count; i++)
                    {
                        var part = new StringBuilder();
                        if (s.K == Kind.Keyed) Write(s.Item, list[i], path + "/" + KeyOf(s, list[i], i), part); else part.Append(path).Append('/').Append(KeyOf(s, list[i], i)).Append('\n');
                        parts.Add(part.ToString());
                    }
                    parts.Sort(StringComparer.Ordinal);
                    foreach (string p in parts) b.Append(p);
                    break;
            }
        }
    }
}
