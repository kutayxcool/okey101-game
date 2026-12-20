using System;
using UnityEngine;

namespace Okey.Game.Audio
{
    /// <summary>
    /// Manages smooth fade-in / fade-out playback of the main menu music loop
    /// and automatically pauses during active table gameplay.
    /// </summary>
    public sealed class MenuMusicPlayer : MonoBehaviour, IMenuMusicController
    {
        const float MaxMusicVolume = 0.28f;
        const float FadeInSpeed = 0.26f;
        const float FadeOutSpeed = 0.45f;

        IMenuMusicGenerator generator;
        AudioSource source;
        bool isEnabled = true;
        bool isMenuActive;
        float currentVolume;
        float volumeScale = 1f;

        public bool IsEnabled => isEnabled;
        public bool IsMenuActive => isMenuActive;
        public float VolumeScale => volumeScale;

        public void Initialize(IMenuMusicGenerator musicGenerator, bool enabled)
        {
            generator = musicGenerator ?? throw new ArgumentNullException(nameof(musicGenerator));
            isEnabled = enabled;

            if (!source)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.loop = true;
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.volume = 0f;
            }
        }

        public void SetMenuActive(bool active)
        {
            isMenuActive = active;
            EnsurePlaybackState();
        }

        public void SetEnabled(bool enabled)
        {
            isEnabled = enabled;
            EnsurePlaybackState();
        }

        public void SetVolumeScale(float scale)
        {
            volumeScale = Mathf.Clamp01(scale);
        }

        void EnsurePlaybackState()
        {
            if (Application.isBatchMode || !source || generator == null) return;
            if (isMenuActive && isEnabled)
            {
                if (!source.clip) source.clip = generator.GetOrCreateClip();
                if (!source.isPlaying) source.Play();
            }
        }

        void Update()
        {
            if (Application.isBatchMode || !source) return;

            bool shouldPlay = isMenuActive && isEnabled;
            float target = shouldPlay ? MaxMusicVolume * volumeScale : 0f;
            float speed = shouldPlay ? FadeInSpeed : FadeOutSpeed;
            currentVolume = Mathf.MoveTowards(currentVolume, target, Time.unscaledDeltaTime * speed);
            source.volume = currentVolume;

            if (shouldPlay && !source.isPlaying && generator != null)
            {
                if (!source.clip) source.clip = generator.GetOrCreateClip();
                source.Play();
            }
            else if (!shouldPlay && currentVolume <= 0.0005f && source.isPlaying)
            {
                source.Pause();
            }
        }
    }
}
