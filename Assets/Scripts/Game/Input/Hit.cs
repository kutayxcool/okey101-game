using UnityEngine;

namespace Okey.Game
{
    public enum Spot { Center, Stack, Pile, Slot, Meld, RadioVolume, RadioTune, RadioSkip, Card, CasinoBet, RouletteMat, Point, Dice, DamaSquare }

    public sealed class Hit : MonoBehaviour
    {
        public Spot spot;
        public int index;
        public int subIndex = -1;
    }
}
