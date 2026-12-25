using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Okey.Core;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Zar masaları: gerçek fizikle atılan zarlar ve ceviz tavla tahtası.
    // Sonucu sunucu belirler. İstemci atışı ayrı bir fizik sahnesinde önceden hesaplar, zarın yüzlerini
    // düşeceği yöne göre çevirir ve kaydı oynatır. Böylece zar gerçekten yuvarlanır ve sunucunun sayısıyla durur.
    internal sealed partial class ParlorTable
    {
        // ---------- Zar ----------

        sealed class Die
        {
            public Transform body, face;
            public List<(Vector3 pos, Quaternion rot)> path;
            public List<(int frame, float power, bool felt)> knocks;
        }

        const float SimStep = 1f / 120f;
        const int MaxFrames = 120 * 4;
        readonly Dictionary<int, Die[]> dicePairs = new();   // koltuk (Büyük Zar) ya da 0 (tek çift)
        readonly List<Die> flying = new();
        float flyTime;
        int lastRollSeq = -1;
        public bool DiceRolling => flying.Count > 0;

        // Son atılan zarların her birinin dünyadaki yeri (gösterge için).
        public Vector3[] DiceWorlds(int roller)
        {
            if (!dicePairs.TryGetValue(game == RoomRules.BuyukZar ? Mathf.Max(0, roller) : 0, out var pair)) return new Vector3[0];
            var list = new Vector3[pair.Length];
            for (int i = 0; i < pair.Length; i++) list[i] = pair[i].body.position;
            return list;
        }

        // Son atılan zar çiftinin dünyadaki ortası (gösterge için); zar yoksa boş.
        public Vector3? DiceWorld(int roller)
        {
            if (!dicePairs.TryGetValue(game == RoomRules.BuyukZar ? Mathf.Max(0, roller) : 0, out var pair) || pair.Length == 0) return null;
            var sum = Vector3.zero;
            foreach (var d in pair) sum += d.body.position;
            return sum / pair.Length;
        }
        static AudioClip[] wood, cloth;

        // Gerçek zardan iri: karşı koltuğun attığı da okunsun.
        float DieSize => game == RoomRules.Tavla ? .038f : game == RoomRules.KizmaBirader ? .058f : .070f;

        // Fildişi zar: yuvarlatılmış gövde ve kakma noktalar. Yüz düzeni: +Y 1, -Y 6, +Z 2, -Z 5, +X 3, -X 4.
        Die NewDie(Vector3 pos)
        {
            float s = DieSize;
            var body = Root(root, "Zar", pos);
            var face = Root(body, "Yüzler");
            var cube = Root(face, "Gövde");
            cube.localScale = Vector3.one * s;
            cube.gameObject.AddComponent<MeshFilter>().sharedMesh = dieMesh ? dieMesh : dieMesh = RoundedCube(.14f, 5);
            if (!ivory)
            {
                ivory = new Material(Paint(0xf3ecdc)) { name = "Fildişi" };
                ivory.SetFloat("_Smoothness", .62f);
            }
            cube.gameObject.AddComponent<MeshRenderer>().sharedMaterial = ivory;
            var pips = new (Vector3 n, Vector3 u, Vector3 v, int count)[]
            {
                (Vector3.up, Vector3.right, Vector3.forward, 1), (Vector3.down, Vector3.right, Vector3.forward, 6),
                (Vector3.forward, Vector3.right, Vector3.up, 2), (Vector3.back, Vector3.right, Vector3.up, 5),
                (Vector3.right, Vector3.forward, Vector3.up, 3), (Vector3.left, Vector3.forward, Vector3.up, 4),
            };
            foreach (var (n, u, v, count) in pips)
                foreach (var (a, b) in PipLayout(count))
                {
                    var p = Part(face, PrimitiveType.Cylinder, n * s * .5f + (u * a + v * b) * s * .255f, new Vector3(s * (count == 1 ? .26f : .185f), .00025f, s * (count == 1 ? .26f : .185f)), count == 1 ? 0x9c1c1c : 0x1a1410);
                    p.localRotation = Quaternion.FromToRotation(Vector3.up, n);
                }
            return new Die { body = body, face = face };
        }

        static Mesh dieMesh;
        static Material ivory;

        // Kenarları yuvarlatılmış birim küp: yüzeydeki her nokta içteki küçük küpten yarıçap kadar dışarı itilir.
        static Mesh RoundedCube(float radius, int round)
        {
            float flat = .5f - radius;
            var line = new List<float>();
            for (int i = 0; i <= round; i++) line.Add(-flat - radius * Mathf.Tan((1 - i / (float)round) * Mathf.PI * .25f));
            for (int i = 0; i <= round; i++) line.Add(-line[round - i]);
            int n = line.Count;
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var faces = new List<int>();
            foreach (var up in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                var side = new Vector3(up.y, up.z, up.x);
                var along = Vector3.Cross(up, side);
                int start = points.Count;
                foreach (float a in line)
                    foreach (float b in line)
                    {
                        var p = up * .5f + side * a + along * b;
                        var core = new Vector3(Mathf.Clamp(p.x, -flat, flat), Mathf.Clamp(p.y, -flat, flat), Mathf.Clamp(p.z, -flat, flat));
                        var normal = (p - core).normalized;
                        points.Add(core + normal * radius);
                        normals.Add(normal);
                    }
                for (int i = 0; i + 1 < n; i++)
                    for (int j = 0; j + 1 < n; j++)
                    {
                        int k = start + i * n + j;
                        faces.AddRange(new[] { k, k + n, k + 1, k + 1, k + n, k + n + 1 });
                    }
            }
            var mesh = new Mesh { name = "Zar" };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTriangles(faces, 0);
            // Üçgenlerin yönü dışarı baksın.
            var sample = Vector3.Cross(points[faces[1]] - points[faces[0]], points[faces[2]] - points[faces[0]]);
            if (Vector3.Dot(sample, normals[0]) < 0) { faces.Reverse(); mesh.SetTriangles(faces, 0); }
            mesh.RecalculateBounds();
            return mesh;
        }

        static IEnumerable<(float, float)> PipLayout(int n) => n switch
        {
            1 => new[] { (0f, 0f) },
            2 => new[] { (-1f, -1f), (1f, 1f) },
            3 => new[] { (-1f, -1f), (0f, 0f), (1f, 1f) },
            4 => new[] { (-1f, -1f), (1f, 1f), (-1f, 1f), (1f, -1f) },
            5 => new[] { (-1f, -1f), (1f, 1f), (-1f, 1f), (1f, -1f), (0f, 0f) },
            _ => new[] { (-1f, -1f), (-1f, 0f), (-1f, 1f), (1f, -1f), (1f, 0f), (1f, 1f) },
        };

        static readonly Vector3[] FaceNormals = { Vector3.zero, Vector3.up, Vector3.forward, Vector3.right, Vector3.left, Vector3.back, Vector3.down };

        // Atış alanı (kök yerel koordinatı): zeminin yüksekliği ve kenarları.
        (Vector3 center, Vector2 half, float floor) ThrowArea(int seat)
        {
            if (game == RoomRules.Tavla)
            {
                // Tavlada zar tahtanın atan oyuncuya göre sağındaki çuhaya atılır.
                var c = SeatRot(seat) * new Vector3(BoardW * BoardScale * .5f + .34f, 0, -.05f);
                return (new Vector3(c.x, Felt, c.z), new Vector2(.2f, .3f), Felt);
            }
            if (game == RoomRules.KizmaBirader)
            {
                // Tahtanın atan oyuncuya yakın kenarındaki çuha şeridi.
                var c = SeatRot(seat) * new Vector3(0, 0, -1.02f);
                bool turned = Mathf.Abs(c.x) > .5f;
                return (new Vector3(c.x, Felt, c.z), turned ? new Vector2(.14f, .62f) : new Vector2(.62f, .14f), Felt);
            }
            return (Vector3.zero, new Vector2(1.13f, 1.13f), Felt);
        }

        void BuildDice()
        {
            LoadKnocks();
            if (game == RoomRules.Tavla) BuildBoard();
        }

        Die[] Pair(int key)
        {
            if (dicePairs.TryGetValue(key, out var pair)) return pair;
            int count = game == RoomRules.KizmaBirader ? 1 : 2;
            pair = new Die[count];
            for (int i = 0; i < count; i++) pair[i] = NewDie(new Vector3(0, -5, 0));
            return dicePairs[key] = pair;
        }

        // Atışı ayrı bir fizik sahnesinde hesaplar; zarlar istenen sayılarla dursun diye yüzleri çevirir.
        void Throw(int seat, int[] values)
        {
            var pair = Pair(game == RoomRules.BuyukZar ? seat : 0);
            var area = ThrowArea(seat);
            var scene = SceneManager.CreateScene("ZarFizik" + Time.frameCount + "_" + seat, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var physics = scene.GetPhysicsScene();
            var mat = new PhysicsMaterial("Zar") { dynamicFriction = .32f, staticFriction = .5f, bounciness = .34f, bounceCombine = PhysicsMaterialCombine.Average };
            void Wall(Vector3 pos, Vector3 size)
            {
                var g = new GameObject("Duvar");
                SceneManager.MoveGameObjectToScene(g, scene);
                g.transform.position = pos;
                g.AddComponent<BoxCollider>().size = size;
                g.GetComponent<BoxCollider>().sharedMaterial = mat;
            }
            var c = area.center;
            Wall(new Vector3(c.x, area.floor - .05f, c.z), new Vector3(area.half.x * 2 + .4f, .1f, area.half.y * 2 + .4f));
            Wall(new Vector3(c.x + area.half.x + .05f, area.floor + .2f, c.z), new Vector3(.1f, .4f, area.half.y * 2 + .4f));
            Wall(new Vector3(c.x - area.half.x - .05f, area.floor + .2f, c.z), new Vector3(.1f, .4f, area.half.y * 2 + .4f));
            Wall(new Vector3(c.x, area.floor + .2f, c.z + area.half.y + .05f), new Vector3(area.half.x * 2 + .4f, .4f, .1f));
            Wall(new Vector3(c.x, area.floor + .2f, c.z - area.half.y - .05f), new Vector3(area.half.x * 2 + .4f, .4f, .1f));

            var rng = new System.Random(lastRollSeq * 7919 + seat * 31 + values.Sum());
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var rot = SeatRot(seat);
            Vector3 hand, aim;
            if (game == RoomRules.Tavla) { hand = c + rot * new Vector3(-.12f, .16f, -.24f); aim = rot * new Vector3(.25f, -.1f, 1.1f); }
            else if (game == RoomRules.KizmaBirader) { hand = SeatPoint(seat, new Vector3(-.5f, Felt + .15f, -1.04f)); aim = rot * new Vector3(1.25f, -.05f, .1f); }
            else { hand = SeatPoint(seat, new Vector3(0, Felt + .17f, -.82f)); aim = rot * new Vector3(0, -.05f, game == RoomRules.BuyukZar ? .95f : 1.25f); }

            var bodies = new Rigidbody[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                var g = new GameObject("SimZar" + i);
                SceneManager.MoveGameObjectToScene(g, scene);
                g.transform.position = hand + rot * new Vector3((i - (values.Length - 1) * .5f) * DieSize * 1.8f, R(0, .01f), R(-.01f, .01f));
                g.transform.rotation = Quaternion.Euler(R(0, 360), R(0, 360), R(0, 360));
                g.AddComponent<BoxCollider>().size = Vector3.one * DieSize;
                g.GetComponent<BoxCollider>().sharedMaterial = mat;
                var rb = g.AddComponent<Rigidbody>();
                rb.mass = .006f;
                rb.linearDamping = .05f;
                rb.angularDamping = .3f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.linearVelocity = aim * R(.85f, 1.15f) + rot * new Vector3(R(-.12f, .12f), R(.2f, .5f), 0);
                rb.angularVelocity = new Vector3(R(-28, 28), R(-28, 28), R(-28, 28));
                bodies[i] = rb;
            }
            var paths = bodies.Select(_ => new List<(Vector3, Quaternion)>()).ToArray();
            var knocks = bodies.Select(_ => new List<(int, float, bool)>()).ToArray();
            var lastVel = bodies.Select(b => b.linearVelocity).ToArray();
            for (int f = 0; f < MaxFrames; f++)
            {
                physics.Simulate(SimStep);
                bool still = true;
                for (int i = 0; i < bodies.Length; i++)
                {
                    var b = bodies[i];
                    paths[i].Add((b.position, b.rotation));
                    var v = b.linearVelocity;
                    float change = (v - lastVel[i]).magnitude;
                    if (change > .25f && f > 1) knocks[i].Add((f, Mathf.Clamp01(change / 2.2f), true));
                    lastVel[i] = v;
                    if (!b.IsSleeping() && (v.sqrMagnitude > .0004f || b.angularVelocity.sqrMagnitude > .02f)) still = false;
                }
                if (still && f > 30) break;
            }
            // Son duruşta yukarı bakan gövde eksenine istenen yüzü çevir.
            for (int i = 0; i < values.Length; i++)
            {
                var final = paths[i][paths[i].Count - 1].Item2;
                Vector3 up = Quaternion.Inverse(final) * Vector3.up;
                Vector3 axis = Snap(up);
                Vector3 want = FaceNormals[Mathf.Clamp(values[i], 1, 6)];
                Quaternion turn = Vector3.Dot(want, axis) < -.5f ? Quaternion.AngleAxis(180, Mathf.Abs(want.y) < .5f ? Vector3.up : Vector3.right) : Quaternion.FromToRotation(want, axis);
                var die = pair[i];
                die.face.localRotation = turn;
                die.path = paths[i];
                die.knocks = knocks[i];
                if (!flying.Contains(die)) flying.Add(die);
            }
            SceneManager.UnloadSceneAsync(scene);
            flyTime = 0;
        }

        static Vector3 Snap(Vector3 v)
        {
            float ax = Mathf.Abs(v.x), ay = Mathf.Abs(v.y), az = Mathf.Abs(v.z);
            if (ay >= ax && ay >= az) return new Vector3(0, Mathf.Sign(v.y), 0);
            if (ax >= az) return new Vector3(Mathf.Sign(v.x), 0, 0);
            return new Vector3(0, 0, Mathf.Sign(v.z));
        }

        void TickDiceFlight(float dt)
        {
            if (flying.Count == 0) return;
            float before = flyTime;
            flyTime += dt;
            int f0 = Mathf.FloorToInt(before / SimStep), f1 = Mathf.FloorToInt(flyTime / SimStep);
            bool done = true;
            foreach (var d in flying)
            {
                int last = d.path.Count - 1;
                float x = Mathf.Min(flyTime / SimStep, last);
                int a = Mathf.FloorToInt(x), b = Mathf.Min(a + 1, last);
                var pa = d.path[a];
                var pb = d.path[b];
                d.body.localPosition = Vector3.Lerp(pa.pos, pb.pos, x - a);
                d.body.localRotation = Quaternion.Slerp(pa.rot, pb.rot, x - a);
                foreach (var k in d.knocks)
                    if (k.frame > f0 && k.frame <= f1)
                    {
                        if (cloth != null && cloth.Length > 0) Play(cloth[Random.Range(0, cloth.Length)], .25f + k.power * .7f, Random.Range(1.25f, 1.5f));
                    }
                if (flyTime / SimStep < last) done = false;
            }
            if (done) flying.Clear();
        }

        void RefreshDice(Snapshot v)
        {
            var p = info;
            if (p.rollSeq != lastRollSeq)
            {
                bool first = lastRollSeq < 0;
                lastRollSeq = p.rollSeq;
                if (!first && p.roller >= 0 && p.dice.Length > 0) Throw(p.roller, p.dice);
                else if (first && p.dice.Length > 0) PlaceResting(p);
            }
            if (game == RoomRules.Tavla) RefreshBoard();
            Sweep(null);
        }

        // Masaya sonradan katılan oyuncu için zarları atılmış hâliyle koyar.
        void PlaceResting(ParlorInfo p)
        {
            var pair = Pair(game == RoomRules.BuyukZar ? Mathf.Max(0, p.roller) : 0);
            var area = ThrowArea(Mathf.Max(0, p.roller));
            for (int i = 0; i < p.dice.Length && i < pair.Length; i++)
            {
                pair[i].body.localPosition = area.center + new Vector3(i * DieSize * 2f, DieSize * .5f, 0);
                pair[i].body.localRotation = Quaternion.identity;
                pair[i].face.localRotation = Quaternion.FromToRotation(FaceNormals[Mathf.Clamp(p.dice[i], 1, 6)], Vector3.up);
            }
        }

        void TickDice(float dt)
        {
            TickDiceFlight(dt);
            if (game == RoomRules.Tavla) TickBoard(dt);
        }

        void CueDice(int seat, int code, string message)
        {
            if (code < ParlorHost.DiceCueBase || code >= ParlorHost.BoardCueBase) return;
            var kind = (Okey.Core.Dice.DiceEventKind)(code - ParlorHost.DiceCueBase - 1);
            if (kind is Okey.Core.Dice.DiceEventKind.Moved or Okey.Core.Dice.DiceEventKind.Hit or Okey.Core.Dice.DiceEventKind.BoreOff && wood != null && wood.Length > 0)
                Play(wood[Random.Range(0, wood.Length)], kind == Okey.Core.Dice.DiceEventKind.Hit ? .9f : .6f, Random.Range(1.05f, 1.2f));
        }

        // ---------- Tavla tahtası ----------

        const float BoardScale = 1.3f;
        const float BoardW = .84f, BoardD = .62f, BarW = .05f, Frame = .035f, PointLen = .27f;
        float PointW => (BoardW - BarW) / 12f;
        float CheckerD => PointW * .9f;
        const float CheckerH = .0085f;
        float Surface => Felt + .014f;
        Transform board;
        readonly List<Transform>[] checkers = { new(), new() };
        readonly Dictionary<Transform, (Vector3 pos, float speed)> checkerGoal = new();
        readonly List<Transform> markers = new();
        public int TavlaFrom = -1;

        Quaternion BoardRot => SeatRot(0);
        Vector3 B(float x, float y, float z) => BoardRot * new Vector3(x, 0, z) + new Vector3(0, y, 0);

        void BuildBoard()
        {
            board = Root(root, "Tavla");
            board.localRotation = BoardRot;
            board.localScale = new Vector3(BoardScale, 1, BoardScale);
            var art = RoomArt.Current;
            Material walnut = art ? art.walnut : null;
            float baseY = Felt;
            // Dış çerçeve ve dip
            Block(board, new Vector3(0, baseY + .006f, 0), new Vector3(BoardW + Frame * 2, .012f, BoardD + Frame * 2), walnut, 0x5a3420);
            foreach (float sx in new[] { -1f, 1f })
            {
                Block(board, new Vector3(sx * (BoardW * .5f + Frame * .5f), baseY + .02f, 0), new Vector3(Frame, .04f, BoardD + Frame * 2), walnut, 0x5a3420);
                Block(board, new Vector3(0, baseY + .02f, sx * (BoardD * .5f + Frame * .5f)), new Vector3(BoardW + Frame * 2, .04f, Frame), walnut, 0x5a3420);
            }
            // Orta menteşe çubuğu (bar)
            Block(board, new Vector3(0, baseY + .02f, 0), new Vector3(BarW, .04f, BoardD), walnut, 0x5a3420);
            Box(board, new Vector3(0, baseY + .0405f, BoardD * .25f), new Vector3(.012f, .002f, .05f), 0xc9a34a);
            Box(board, new Vector3(0, baseY + .0405f, -BoardD * .25f), new Vector3(.012f, .002f, .05f), 0xc9a34a);
            // Açık akçaağaç iç yüzey, ince sarı kakma
            foreach (float sx in new[] { -1f, 1f })
            {
                float cx = sx * (BarW * .5f + (BoardW - BarW) * .25f);
                Box(board, new Vector3(cx, Surface - .0015f, 0), new Vector3((BoardW - BarW) * .5f, .003f, BoardD), 0x8c5a32);
                Box(board, new Vector3(cx, Surface - .0004f, BoardD * .5f - .006f), new Vector3((BoardW - BarW) * .5f - .01f, .0006f, .003f), 0xb8862f);
                Box(board, new Vector3(cx, Surface - .0004f, -BoardD * .5f + .006f), new Vector3((BoardW - BarW) * .5f - .01f, .0006f, .003f), 0xb8862f);
            }
            // 24 hane: koyu maun ve fildişi üçgenler
            for (int i = 0; i < 24; i++)
            {
                var (x, zBase, dir) = PointGeometry(i);
                var tri = new GameObject("Hane" + i).transform;
                tri.SetParent(board, false);
                tri.localPosition = new Vector3(x, Surface + .0003f, zBase); // zeminin üstünde (altında kalınca görünmüyordu)
                var mf = tri.gameObject.AddComponent<MeshFilter>();
                mf.sharedMesh = Triangle(PointW * .46f, PointLen * dir);
                tri.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Paint(i % 2 == 0 ? 0x2e140c : 0xe9d9b2);
                // Tıklama alanı (hane): pulların yığıldığı şerit
                var hit = Target(board, new Vector3(x, Surface + .01f, zBase + dir * PointLen * .5f), new Vector3(PointW, .03f, PointLen + .02f), Spot.Point, i);
                hit.transform.localRotation = Quaternion.identity;
            }
            Target(board, new Vector3(0, Surface + .03f, 0), new Vector3(BarW, .03f, BoardD), Spot.Point, 24);
            // Toplanan pulların çekmecesi (çerçevenin sağ dışı, iki oyuncu için)
            foreach (int s in new[] { 0, 1 })
            {
                float sz = s == 0 ? -1 : 1;
                Block(board, new Vector3(BoardW * .5f + Frame + .045f, baseY + .008f, sz * BoardD * .25f), new Vector3(.07f, .016f, BoardD * .48f), walnut, 0x5a3420);
                Box(board, new Vector3(BoardW * .5f + Frame + .045f, baseY + .0165f, sz * BoardD * .25f), new Vector3(.058f, .002f, BoardD * .46f), 0x2b4a2c);
                Target(board, new Vector3(BoardW * .5f + Frame + .045f, baseY + .03f, sz * BoardD * .25f), new Vector3(.08f, .04f, BoardD * .5f), Spot.Point, 25);
            }
            for (int s = 0; s < 2; s++)
                for (int k = 0; k < 15; k++)
                {
                    var t = Root(board, s == 0 ? "PulBeyaz" : "PulKırmızı");
                    var body = Part(t, PrimitiveType.Cylinder, new Vector3(0, CheckerH * .5f, 0), new Vector3(CheckerD, CheckerH * .5f, CheckerD), s == 0 ? 0xefe6d2 : 0x7a1712);
                    Part(t, PrimitiveType.Cylinder, new Vector3(0, CheckerH + .0003f, 0), new Vector3(CheckerD * .62f, .0004f, CheckerD * .62f), s == 0 ? 0xd9ccb0 : 0x5e0f0c);
                    t.localPosition = new Vector3(0, Surface, 0);
                    checkers[s].Add(t);
                }
        }

        // Hanenin x'i, tabanının z'si ve uca doğru yönü (+1 içeri). Koltuk 0'ın evi sağ alt (0..5).
        (float x, float zBase, float dir) PointGeometry(int i)
        {
            bool near = i < 12;
            int c = near ? i : 23 - i;
            float x = c < 6 ? BarW * .5f + (6 - c - .5f) * PointW : -(BarW * .5f + (c - 6 + .5f) * PointW);
            return near ? (x, -BoardD * .5f + .008f, 1f) : (x, BoardD * .5f - .008f, -1f);
        }

        static Mesh Triangle(float half, float length)
        {
            var m = new Mesh();
            m.vertices = new[] { new Vector3(-half, 0, 0), new Vector3(half, 0, 0), new Vector3(0, 0, length) };
            m.triangles = length > 0 ? new[] { 0, 2, 1 } : new[] { 0, 1, 2 };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up };
            m.RecalculateBounds();
            return m;
        }

        Vector3 StackPos(int point, int k, int count)
        {
            var (x, zBase, dir) = PointGeometry(point);
            float step = CheckerD * 1.02f;
            if (count > 5) step = (PointLen - CheckerD) / (count - 1);
            return new Vector3(x, Surface, zBase + dir * (CheckerD * .5f + k * step));
        }

        Vector3 BarPos(int seat, int k) => new Vector3(0, Felt + .04f + k * CheckerH, (seat == 0 ? -1 : 1) * (CheckerD * .7f + k * CheckerD * 1.02f) * .5f - (seat == 0 ? .03f : -.03f));
        Vector3 OffPos(int seat, int k) => new Vector3(BoardW * .5f + Frame + .045f, Felt + .0175f + (k / 5) * CheckerH, (seat == 0 ? -1 : 1) * (.04f + (k % 5) * CheckerD * 1.02f));

        void RefreshBoard()
        {
            if (board == null || info.points.Length < 24) return;
            int[] used = { 0, 0 };
            void Put(int s, Vector3 pos)
            {
                if (used[s] >= 15) return;
                var t = checkers[s][used[s]++];
                if (!checkerGoal.TryGetValue(t, out var g) || (g.pos - pos).sqrMagnitude > 1e-7f)
                    checkerGoal[t] = (pos, 0);
            }
            for (int i = 0; i < 24; i++)
            {
                int v = info.points[i];
                int s = v > 0 ? 0 : 1, count = Mathf.Abs(v);
                for (int k = 0; k < count; k++) Put(s, StackPos(i, k, count));
            }
            for (int s = 0; s < 2; s++)
            {
                for (int k = 0; k < Get(info.bar, s); k++) Put(s, BarPos(s, k));
                for (int k = 0; k < Get(info.off, s); k++) Put(s, OffPos(s, k));
            }
            if (prev == null || info.turnSeat != me || info.legal.Length == 0) TavlaFrom = -1;
            ShowMarkers();
        }

        static int Get(int[] a, int i) => a != null && (uint)i < a.Length ? a[i] : 0;

        // Seçili hanenin varabileceği yerleri parlayan halkalarla gösterir.
        public void ShowMarkers()
        {
            foreach (var m in markers) if (m) Object.Destroy(m.gameObject);
            markers.Clear();
            if (board == null || info == null) return;
            var moves = info.legal.Select(ParlorHost.DecodeMove).ToList();
            var sources = moves.Select(m => m.from).Distinct().ToList();
            if (TavlaFrom < 0)
            {
                foreach (int from in sources) Marker(TopOf(from), 0xd9b44a, .55f);
                return;
            }
            foreach (var m in moves.Where(m => m.from == TavlaFrom)) Marker(TargetOf(m.to), 0x4ad97a, 1f);
            Marker(TopOf(TavlaFrom), 0xffffff, .8f);
        }

        Vector3 TopOf(int point)
        {
            if (point == 24) return BarPos(me, Mathf.Max(0, Get(info.bar, me) - 1)) + Vector3.up * CheckerH;
            int count = Mathf.Abs(info.points[point]);
            return StackPos(point, Mathf.Max(0, count - 1), Mathf.Max(1, count)) + Vector3.up * CheckerH;
        }

        Vector3 TargetOf(int to)
        {
            if (to < 0 || to > 23) return OffPos(me, Get(info.off, me));
            int v = info.points[to];
            int own = me == 0 ? Mathf.Max(0, v) : Mathf.Max(0, -v);
            return StackPos(to, own, Mathf.Max(1, own + 1));
        }

        void Marker(Vector3 pos, int color, float scale)
        {
            var t = Part(board, PrimitiveType.Cylinder, pos + Vector3.up * .001f, new Vector3(CheckerD * 1.15f * scale, .0006f, CheckerD * 1.15f * scale), color, true);
            markers.Add(t);
        }

        void TickBoard(float dt)
        {
            foreach (var s in checkers)
                foreach (var t in s)
                {
                    if (!checkerGoal.TryGetValue(t, out var g)) continue;
                    var cur = t.localPosition;
                    if ((cur - g.pos).sqrMagnitude < 1e-8f) continue;
                    var flat = new Vector3(g.pos.x - cur.x, 0, g.pos.z - cur.z);
                    float lift = Mathf.Clamp01(flat.magnitude * 6f) * .025f;
                    var next = Vector3.MoveTowards(new Vector3(cur.x, 0, cur.z), new Vector3(g.pos.x, 0, g.pos.z), dt * 1.6f);
                    float y = Mathf.Lerp(cur.y, g.pos.y + lift, dt * 14f);
                    if ((next - new Vector3(g.pos.x, 0, g.pos.z)).sqrMagnitude < 1e-8f) y = Mathf.MoveTowards(cur.y, g.pos.y, dt * .4f);
                    t.localPosition = new Vector3(next.x, y, next.z);
                }
        }
    }
}
