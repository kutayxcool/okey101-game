using UnityEngine;

namespace Okey.Game
{
    public enum Spot { Center, Stack, Pile, Slot, Meld, RadioVolume, RadioTune, RadioSkip, Card, CasinoBet, RouletteMat }

    public sealed class Hit : MonoBehaviour
    {
        public Spot spot;
        public int index;
        public int subIndex = -1;
    }
}
