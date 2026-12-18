using System;
using System.Linq;
using Okey.Core;
using UnityEngine;
using static Okey.Game.Shapes;
using Object = UnityEngine.Object;

namespace Okey.Game
{
    public sealed class Board
    {
        readonly Transform room;
        readonly Transform[] seats = new Transform[4], racks = new Transform[4], tiles = new Transform[4], grips = new Transform[4];
        readonly PlayerFigure[] people = new PlayerFigure[4];
        readonly bool[] picking = new bool[4];
        readonly Camera camera;
        readonly AudioSource sound;
        readonly int me;
        readonly float fov;
        readonly LineRenderer hover;
        readonly BoxCollider stack;
        readonly Transform[] slots = new Transform[30];
        Transform center;
        Vector3[] meldTargets = Array.Empty<Vector3>();
        Snapshot old;
        static readonly Vector3 Pile = new(.88f, .775f, -.88f);
        internal static readonly Vector3 Eye = new(0, 1.62f, -1.70f);
        // Birinci şahıs kamerayı gözden biraz yukarı ve geriye al: ıstaka ve masa daha rahat görünür.
        static readonly Vector3 CameraLift = new(0, .12f, -.04f);

        public Board(Bootstrap app, Camera camera, Snapshot v)
        {
            this.camera = camera;
            me = v.me;
            room = Root(null, "Masa");
            Room.Build(room);
            hover = Root(room, "Hedef").gameObject.AddComponent<LineRenderer>();
            hover.enabled = false;
            hover.useWorldSpace = false;
            hover.loop = true;
            hover.positionCount = 4;
            hover.numCornerVertices = 4;
            hover.sharedMaterial = Paint(0xffd36b, true);
            hover.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 4; i++)
            {
                var seat = seats[i] = Root(room, v.chairs[i].name);
                seat.localRotation = Quaternion.Euler(0, -90 * i, 0);
                people[i] = new PlayerFigure(seat, v.chairs[i].avatar, i == me);
                var rack = racks[i] = Root(seat, "Istaka", new(0, .787f, -1.055f));
                rack.localRotation = Quaternion.Euler(19, 0, 0);
                var wood = RoomArt.Current?.rack;
                Block(rack, new(0, .115f, .031f), new(1.253f, .25f, .05f), wood, 0x8a4927);
                for (int j = 0; j <= 2; j++)
                    Block(rack, new(0, j * .115f, 0), new(1.27f, .014f, .097f), wood, 0xcf8444);
                for (int j = 0; j < 30; j++)
                {
                    var slot = Slot(j);
                    if (!wood) Box(rack, slot + Vector3.forward * .022f, new(.074f, .10f, .008f), 0x63341f);
                    if (i == me) slots[j] = Target(rack, slot, new(.08f, .115f, .042f), Spot.Slot, j).transform;
                }
                Box(seat, Pile, new(.204f, .008f, .204f), i == me ? 0xffc55d : 0xcca364);
                Box(seat, Pile + .006f * Vector3.up, new(.184f, .008f, .184f), 0x174438);
                Target(seat, Pile, new(.24f, .14f, .24f), Spot.Pile, i);
            }
            Target(room, new(0, .756f, 0), new(1.62f, .01f, 1.62f), Spot.Center);
            stack = Target(room, default, new(.102f, .044f, .133f), Spot.Stack).GetComponent<BoxCollider>();
            sound = room.gameObject.AddComponent<AudioSource>();
            float[] samples = new float[3200];
            var random = new System.Random(12);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / 44100f;
                samples[i] = (.4f * Mathf.Sin(5900 * t) + .28f * Mathf.Sin(11700 * t)
                    + .27f * (float)(random.NextDouble() - .5)) * Mathf.Exp(-91 * t);
            }
            sound.clip = AudioClip.Create("Taş", samples.Length, 1, 44100, false);
            sound.clip.SetData(samples, 0);
            fov = Mathf.Clamp(108 / camera.aspect, 67, 89);
            camera.fieldOfView = fov;
            SetCamera(new Vector2(0, -32));
            Debug.Log($"OKEY table ready seat={me} slots=120 eye={people[me].Eye + CameraLift}");
        }

        static Vector3 Slot(int i) => new((i % 15 - 7) * .08f, .058f + (1 - i / 15) * .115f, -.016f);

        public void Refresh(Snapshot v)
        {
            for (int i = 0; i < 4; i++)
            {
                var c = v.chairs[i];
                var prev = old?.chairs[i];
                if (people[i].Avatar != c.avatar)
                {
                    Object.Destroy(people[i].RootObject.gameObject);
                    people[i] = new PlayerFigure(seats[i], c.avatar, i == me);
                }
                people[i].SyncProp(c, prev);
                if (prev != null && prev.occupied == c.occupied && prev.selected == c.selected &&
                    prev.heldSlot == c.heldSlot && c.discards.SequenceEqual(prev.discards) &&
                    (me != i || v.rack.SequenceEqual(old.rack)) && prev.avatar == c.avatar) continue;
                if (tiles[i]) Object.Destroy(tiles[i].gameObject);
                if (grips[i]) Object.Destroy(grips[i].gameObject);
                var row = tiles[i] = Root(seats[i], "Taşlar");
                var rack = Root(row, "Sıralar", racks[i].localPosition);
                rack.localRotation = racks[i].localRotation;
                for (int j = 0; j < 30; j++)
                {
                    bool present = (c.occupied & (1 << j)) != 0 && c.heldSlot != j;
                    bool selected = present && (c.selected & (1 << j)) != 0;
                    var pos = Slot(j) + (selected ? new Vector3(0, .026f, -.027f) : default);
                    if (i == me) slots[j].localPosition = pos;
                    if (!present) continue;
                    Tiles.Make(rack, pos, i == me ? v.rack[j] : -1, .074f, selected: selected);
                }
                if (picking[i] && c.heldSlot >= 0)
                {
                    var rackPoint = racks[i].TransformPoint(Slot(c.heldSlot));
                    people[i].Reach = seats[i].InverseTransformPoint(rackPoint) + new Vector3(.05f, .06f, -.052f);
                    people[i].Until = Time.time + .25f;
                }
                picking[i] = false;
                if (c.heldSlot >= 0)
                    grips[i] = Tiles.Make(people[i].Grip, people[i].TileOffset, i == me ? v.held : -1, .078f, true);
                if (c.discards.Length > 0)
                    Tiles.Make(row, Pile + Vector3.up * .043f, c.discards.Last(), .099f, true);
            }
            if (old == null || old.count != v.count || old.indicator != v.indicator ||
                old.table.Length != v.table.Length || old.table.Where((g, i) => !g.ids.SequenceEqual(v.table[i].ids)).Any())
                Layout(v);
            old = v;
        }

        void Layout(Snapshot v)
        {
            if (center) Object.Destroy(center.gameObject);
            center = Root(room, "Ortası");
            float height = Mathf.Clamp(v.count, 1, 6) * .044f;
            stack.transform.localPosition = Vector3.up * (.762f + height / 2);
            stack.size = new Vector3(.102f, height, .133f);
            for (int i = 0; i < Mathf.Min(6, v.count); i++)
                Tiles.Make(center, new(0, .784f + i * .044f, 0), -1, .091f, true);
            Tiles.Make(center, new(.163f, .786f, 0), v.indicator, .093f, true);
            meldTargets = new Vector3[v.table.Length];
            for (int i = 0; i < 4; i++)
            {
                var lane = Root(center, "Perler");
                lane.rotation = seats[i].rotation;
                var indices = Enumerable.Range(0, v.table.Length).Where(j => v.table[j].owner == i).ToArray();
                int count = indices.Sum(j => v.table[j].ids.Length + 1);
                int rows = Mathf.Max(1, Mathf.CeilToInt(count / 15f));
                float z = -.675f;
                float w = Mathf.Min(.063f, .28f / rows);
                float x = z + .08f;
                foreach (int j in indices)
                {
                    var g = v.table[j];
                    foreach (int id in g.ids)
                    {
                        if (x > -z - .08f) { z += w * 1.62f; x = z + .08f; }
                        var p = new Vector3(x, .762f + w * .25f, z);
                        Tiles.Make(lane, p, id, w * .95f, true);
                        Target(lane, p, new(w, w * .62f, w * 1.35f), Spot.Meld, j);
                        meldTargets[j] = lane.TransformPoint(p);
                        x += w;
                    }
                    x += w * .65f;
                }
            }
        }

        public void Animate(EventKind kind, int s, int meld)
        {
            if (s < 0 || kind is EventKind.Warning or EventKind.Penalty or EventKind.Confirm) return;
            sound.pitch = UnityEngine.Random.Range(.89f, 1.15f);
            sound.PlayOneShot(sound.clip);
            var p = people[s];
            // A draw also emits Pick. Preserve the initial reach to the stack or pile.
            if (kind == EventKind.Pick)
            {
                picking[s] = p.Until <= Time.time;
                return;
            }
            var target = kind switch
            {
                EventKind.Draw => new Vector3(0, 1, 0),
                EventKind.TakeDiscard => new Vector3(-Pile.x, .91f, Pile.z),
                EventKind.Discard => Pile + Vector3.up * .102f,
                EventKind.Open or EventKind.Swap or EventKind.AddToMeld =>
                    (uint)meld < meldTargets.Length ? seats[s].InverseTransformPoint(meldTargets[meld]) + Vector3.up * .09f
                        : new Vector3(0, .84f, -.65f),
                _ => new Vector3(.25f, 1.04f, -1.13f)
            };
            p.Reach = target;
            p.Until = Time.time + .43f;
        }

        void SetCamera(Vector2 look)
        {
            var seat = seats[me];
            camera.transform.SetPositionAndRotation(seat.TransformPoint(people[me].Eye + CameraLift),
                seat.rotation * Quaternion.Euler(-look.y, look.x, 0));
        }

        public void ClearHover() => hover.enabled = false;

        void Outline(Transform basis, Vector3 pos, Vector2 size, bool flat)
        {
            if (!hover.enabled) hover.enabled = true;
            hover.transform.SetPositionAndRotation(basis.TransformPoint(pos),
                basis.rotation * (flat ? Quaternion.Euler(90, 0, 0) : Quaternion.identity));
            hover.widthMultiplier = Mathf.Clamp(size.x * .04f, .003f, .009f);
            var half = size * .5f;
            hover.SetPosition(0, new(-half.x, -half.y, 0));
            hover.SetPosition(1, new(-half.x, half.y, 0));
            hover.SetPosition(2, new(half.x, half.y, 0));
            hover.SetPosition(3, new(half.x, -half.y, 0));
        }

        PropState? LookedAtProp(Ray world)
        {
            var seat = seats[me];
            var ray = new Ray(seat.InverseTransformPoint(world.origin), seat.InverseTransformDirection(world.direction));
            if (Tea.Target.IntersectRay(ray)) return PropState.TeaHand;
            if (Cigarette.Target.IntersectRay(ray)) return PropState.CigaretteHand;
            return null;
        }

        public Hit Point(Vector2 look, out Vector3 aim, out PropState? prop)
        {
            SetCamera(look);
            var ray = camera.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            prop = old.chairs[me].prop == PropState.Rest ? LookedAtProp(ray) : null;
            bool found = Physics.Raycast(ray, out var hit, 5);
            aim = found ? seats[me].InverseTransformPoint(hit.point) : new Vector3(.35f, 1, -1.18f);
            if (aim.z > -.22f) aim.z = -.22f;
            Pose(me, look, aim);
            if (prop.HasValue)
            {
                var bounds = prop == PropState.TeaHand ? Tea.Target : Cigarette.Target;
                Outline(seats[me], bounds.center, new(bounds.size.x, bounds.size.z), true);
                return null;
            }
            if (!found || !hit.collider.TryGetComponent<Hit>(out var target))
            {
                ClearHover();
                return null;
            }
            var size = ((BoxCollider)hit.collider).size;
            if (target.spot == Spot.Center && old.chairs[me].selected == 0)
                ClearHover(); // The felt is a drop target only while opening a group.
            else if (target.spot == Spot.Slot)
                Outline(target.transform, Vector3.back * .023f, new(.077f, .103f), false);
            else
                Outline(target.transform, Vector3.up * (size.y * .5f + .003f), new(size.x, size.z), true);
            return target;
        }

        public void Pose(int s, Vector2 look, Vector3 aim)
        {
            people[s].Look = look;
            people[s].Aim = aim;
        }

        public void Tick(Snapshot v)
        {
            for (int i = 0; i < 4; i++) people[i].Tick(v.chairs[i]);
            camera.transform.position = seats[me].TransformPoint(people[me].Eye + CameraLift);
        }

        public void Dispose()
        {
            Object.Destroy(sound.clip);
            Object.Destroy(room.gameObject);
        }
    }
}
