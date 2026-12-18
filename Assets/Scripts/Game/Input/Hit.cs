using UnityEngine;

namespace Okey.Game
{
    public enum Spot { Center, Stack, Pile, Slot, Meld }

    public sealed class Hit : MonoBehaviour
    {
        public Spot spot;
        public int index;
    }
}
