using System;
using System.Linq;

namespace Okey.Core
{
    public enum TileColor { Kirmizi, Sari, Mavi, Siyah }

    public readonly struct Face : IEquatable<Face>
    {
        public TileColor Color { get; }
        public int Number { get; }
        public int Index => (int)Color * 13 + Number - 1;

        public Face(TileColor color, int number)
        {
            if ((uint)color >= 4 || number < 1 || number > 13)
                throw new ArgumentOutOfRangeException();
            Color = color;
            Number = number;
        }

        public bool Equals(Face other) => Color == other.Color && Number == other.Number;
        public override bool Equals(object obj) => obj is Face face && Equals(face);
        public override int GetHashCode() => Index;
        public override string ToString() => $"{Color} {Number}";
    }

    public readonly struct Tile
    {
        public const int Count = 106;
        public int Id { get; }
        public bool FakeOkey => Id >= 104;
        public Face? Printed => FakeOkey ? null : new Face((TileColor)(Id / 26), Id / 2 % 13 + 1);

        public Tile(int id)
        {
            if ((uint)id >= Count) throw new ArgumentOutOfRangeException(nameof(id));
            Id = id;
        }

        public static Tile[] Deck() => Enumerable.Range(0, Count).Select(id => new Tile(id)).ToArray();

        public Face IndicatorOkey()
        {
            var face = Printed ?? throw new InvalidOperationException("Sahte okey gösterge olamaz.");
            return new Face(face.Color, face.Number % 13 + 1);
        }

        public Face Resolve(Face okey) => Printed ?? okey;
        public bool IsJoker(Face okey) => Printed?.Equals(okey) == true;
        public int Penalty(Face okey) => IsJoker(okey) ? 101 : Resolve(okey).Number;
    }
}
