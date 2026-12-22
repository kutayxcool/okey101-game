using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core
{
    public enum MeldKind { Invalid, Run, Group, Pair }

    // Keep assigned faces fixed after opening, even when a joker could fit several slots.
    public sealed class Meld
    {
        public int Owner { get; }
        public MeldKind Kind { get; }
        public IReadOnlyList<Tile> Tiles { get; }
        public IReadOnlyList<Face> Faces { get; }
        public int Points { get; }
        public bool HasPosition { get; }
        public float X { get; }
        public float Z { get; }
        public int Rotation { get; }

        internal Meld(int owner, MeldKind kind, Tile[] tiles, Face[] faces,
            bool hasPosition = false, float x = 0, float z = 0, int rotation = 0)
        {
            Owner = owner;
            Kind = kind;
            Tiles = Array.AsReadOnly(tiles);
            Faces = Array.AsReadOnly(faces);
            Points = faces.Sum(f => f.Number);
            HasPosition = hasPosition;
            X = x;
            Z = z;
            Rotation = ((rotation % 4) + 4) % 4;
        }

        internal Meld WithPosition(float x, float z, int rotation = 0) =>
            new(Owner, Kind, Tiles.ToArray(), Faces.ToArray(), true, x, z, rotation);

        internal Meld AppendRaw(Tile tile, Face okey, bool left = false)
        {
            if (Tiles.Contains(tile)) return null;
            var tiles = Tiles.ToList();
            var faces = Faces.ToList();
            int index = left ? 0 : tiles.Count;
            tiles.Insert(index, tile);
            faces.Insert(index, tile.Resolve(okey));
            var validated = Validate(tiles, okey, Owner);
            if (validated != null)
                return HasPosition ? validated.WithPosition(X, Z, Rotation) : validated;
            return new Meld(Owner, MeldKind.Invalid, tiles.ToArray(), faces.ToArray(), HasPosition, X, Z, Rotation);
        }

        internal Meld RemoveAt(int index, Face okey)
        {
            if ((uint)index >= Tiles.Count || Tiles.Count <= 1) return null;
            var tiles = Tiles.ToList();
            var faces = Faces.ToList();
            tiles.RemoveAt(index);
            faces.RemoveAt(index);
            var validated = Validate(tiles, okey, Owner);
            if (validated != null)
                return HasPosition ? validated.WithPosition(X, Z, Rotation) : validated;
            return new Meld(Owner, MeldKind.Invalid, tiles.ToArray(), faces.ToArray(), HasPosition, X, Z, Rotation);
        }

        public static Meld Validate(IEnumerable<Tile> source, Face okey, int owner = -1)
        {
            var tiles = source.ToArray();
            int n = tiles.Length;
            if (n < 2 || n > 13 || tiles.Select(t => t.Id).Distinct().Count() != n) return null;
            var fixedFaces = tiles.Where(t => !t.IsJoker(okey)).Select(t => t.Resolve(okey)).ToArray();
            var first = fixedFaces.Length == 0 ? okey : fixedFaces[0];
            if (n == 2)
                return fixedFaces.All(f => f.Equals(first))
                    ? new Meld(owner, MeldKind.Pair, tiles, new[] { first, first }) : null;

            // Input is a set. Prefer the highest score, then a group on ties.
            Meld best = null;
            if (n <= 4 && fixedFaces.All(f => f.Number == first.Number) &&
                fixedFaces.Distinct().Count() == fixedFaces.Length)
            {
                var group = fixedFaces.ToList();
                for (int c = 0; group.Count < n; c++)
                {
                    var face = new Face((TileColor)c, first.Number);
                    if (!group.Contains(face)) group.Add(face);
                }
                best = Arrange(group.ToArray(), MeldKind.Group);
            }
            if (fixedFaces.Any(f => f.Color != first.Color) ||
                fixedFaces.Distinct().Count() != fixedFaces.Length) return best;
            for (int start = 1; start + n - 1 <= 13; start++)
            {
                var faces = new Face[n];
                for (int i = 0; i < n; i++)
                    faces[i] = new Face(first.Color, start + i);
                if (!fixedFaces.All(faces.Contains)) continue;
                var run = Arrange(faces, MeldKind.Run);
                if (best == null || run.Points > best.Points) best = run;
            }
            return best;

            Meld Arrange(Face[] faces, MeldKind kind)
            {
                var ordered = new Tile[n];
                var wild = new Queue<Tile>(tiles.Where(t => t.IsJoker(okey)));
                foreach (var tile in tiles)
                    if (!tile.IsJoker(okey)) ordered[Array.IndexOf(faces, tile.Resolve(okey))] = tile;
                for (int i = 0; i < n; i++)
                    if (!fixedFaces.Contains(faces[i])) ordered[i] = wild.Dequeue();
                return new Meld(owner, kind, ordered, faces);
            }
        }

        public int SwapIndex(Tile tile, Face okey)
        {
            if (tile.IsJoker(okey)) return -1;
            var target = tile.Resolve(okey);
            for (int i = 0; i < Tiles.Count; i++)
                if (Tiles[i].IsJoker(okey) && Faces[i].Equals(target)) return i;
            // In a 3-tile Group with a Joker (e.g. Red 7, Yellow 7, Joker), either missing color
            // can validly replace the Joker and keep the Group legal.
            if (Kind == MeldKind.Group && Tiles.Count >= 3 && Faces[0].Number == target.Number)
            {
                bool colorPresent = false;
                int jokerIdx = -1;
                for (int i = 0; i < Tiles.Count; i++)
                {
                    if (Tiles[i].IsJoker(okey)) { if (jokerIdx < 0) jokerIdx = i; }
                    else if (Tiles[i].Resolve(okey).Color == target.Color) colorPresent = true;
                }
                if (!colorPresent && jokerIdx >= 0) return jokerIdx;
            }
            return -1;
        }

        internal Meld Replace(int index, Tile tile, Face okey)
        {
            var copy = Tiles.ToArray();
            var facesCopy = Faces.ToArray();
            copy[index] = tile;
            facesCopy[index] = tile.Resolve(okey);
            return new Meld(Owner, Kind, copy, facesCopy, HasPosition, X, Z, Rotation);
        }

        public Meld Extend(Tile tile, Face okey, bool preferLeft = false)
        {
            if (Tiles.Contains(tile)) return null;
            bool Fits(Face face) => tile.IsJoker(okey) || face.Equals(tile.Resolve(okey));
            if (Kind == MeldKind.Group && Tiles.Count < 4)
            {
                for (int c = 0; c < 4; c++)
                {
                    var face = new Face((TileColor)c, Faces[0].Number);
                    if (!Faces.Contains(face) && Fits(face)) return Insert(face, false);
                }
            }
            if (Kind != MeldKind.Run || Tiles.Count >= 13) return null;
            var first = Faces[0];
            int end = first.Number + Tiles.Count - 1;
            var right = end < 13 ? new Face(first.Color, end + 1) : default;
            bool canRight = end < 13 && Fits(right);
            if (first.Number > 1 && (preferLeft || !canRight))
            {
                var left = new Face(first.Color, first.Number - 1);
                if (Fits(left)) return Insert(left, true);
            }
            return canRight ? Insert(right, false) : null;

            Meld Insert(Face face, bool left)
            {
                var tiles = Tiles.ToList();
                var faces = Faces.ToList();
                int index = left ? 0 : tiles.Count;
                tiles.Insert(index, tile);
                faces.Insert(index, face);
                return new Meld(Owner, Kind, tiles.ToArray(), faces.ToArray(), HasPosition, X, Z, Rotation);
            }
        }
    }
}
