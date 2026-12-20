using Okey.Core;
using UnityEngine;

namespace Okey.Game
{
    internal sealed class TileAudio
    {
        readonly AudioClip fallbackRack, fallbackFelt, fallbackFlip;

        public TileAudio(MonoBehaviour coroutineHost)
        {
            fallbackRack = Ambience.MakeTileClip("TaşIstaka", false, false, 12);
            fallbackFelt = Ambience.MakeTileClip("TaşÇuha", true, true, 24);
            fallbackFlip = Ambience.MakeTileClip("TaşÇevir", false, true, 36);
        }

        public AudioClip PickClip(EventKind kind)
        {
            bool felt = kind is EventKind.Discard or EventKind.Open or EventKind.AddToMeld
                or EventKind.Swap or EventKind.MoveMeld;
            var clip = SoundBank.Pick("Sounds/Tiles", felt ? "cuha_" : "tas_");
            if (clip) return clip;
            if (felt) return fallbackFelt;
            return kind == EventKind.MoveRack ? fallbackFlip : fallbackRack;
        }

        public void Dispose()
        {
            if (fallbackRack) UnityEngine.Object.Destroy(fallbackRack);
            if (fallbackFelt) UnityEngine.Object.Destroy(fallbackFelt);
            if (fallbackFlip) UnityEngine.Object.Destroy(fallbackFlip);
        }
    }
}
