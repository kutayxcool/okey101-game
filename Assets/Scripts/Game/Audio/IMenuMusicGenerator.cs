using UnityEngine;

namespace Okey.Game.Audio
{
    /// <summary>
    /// Abstraction for generating or providing the main menu background music loop.
    /// </summary>
    public interface IMenuMusicGenerator
    {
        int SampleRate { get; }
        int Channels { get; }
        float DurationSeconds { get; }
        float[] GenerateStereoSamples();
        AudioClip GetOrCreateClip();
    }

    /// <summary>
    /// Controls main menu music lifecycle (fade in on menu screens, fade out during gameplay, mute toggle).
    /// </summary>
    public interface IMenuMusicController
    {
        bool IsEnabled { get; }
        bool IsMenuActive { get; }
        void SetMenuActive(bool active);
        void SetEnabled(bool enabled);
        void SetVolumeScale(float scale);
    }
}
