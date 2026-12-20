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
        int trackIndex;
        bool loadingTrack;

        public bool IsEnabled => isEnabled;
        public bool IsMenuActive => isMenuActive;
        public float VolumeScale => volumeScale;
        public int TrackIndex => trackIndex;
        public string CurrentTrackName =>
            generator is KahvehaneMenuMusicGenerator k ? k.TrackName : "Kahvehane Müziği";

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

        public void SelectTrack(int index)
        {
            int count = KahvehaneMenuMusicGenerator.TrackNames.Length;
            trackIndex = ((index % count) + count) % count;
            if (generator is KahvehaneMenuMusicGenerator k)
            {
                k.SetTrack(trackIndex);
                if (Application.isBatchMode || !source) return;
                if (k.HasCachedTrack(trackIndex))
                {
                    source.clip = k.GetOrCreateClip();
                    currentVolume = 0f;
                    if (isMenuActive && isEnabled) source.Play();
                }
                else
                {
                    StartCoroutine(LoadTrackAsync(k, trackIndex));
                }
            }
        }

        public void NextTrack() => SelectTrack(trackIndex + 1);
        public void PrevTrack() => SelectTrack(trackIndex - 1);

        System.Collections.IEnumerator LoadTrackAsync(KahvehaneMenuMusicGenerator k, int idx)
        {
            loadingTrack = true;
            var task = System.Threading.Tasks.Task.Run(() => k.GenerateStereoSamplesForTrack(idx));
            while (!task.IsCompleted) yield return null;
            loadingTrack = false;
            if (!task.IsFaulted && task.Result != null)
            {
                var clip = k.CacheFromSamples(task.Result, idx);
                if (idx == trackIndex && source)
                {
                    source.clip = clip;
                    currentVolume = 0f;
                    if (isMenuActive && isEnabled) source.Play();
                }
            }
        }

        void EnsurePlaybackState()
        {
            if (Application.isBatchMode || !source || generator == null || loadingTrack) return;
            if (isMenuActive && isEnabled)
            {
                if (!source.clip) source.clip = generator.GetOrCreateClip();
                if (!source.isPlaying) source.Play();
            }
        }

        void Update()
        {
            if (Application.isBatchMode || !source) return;

            bool shouldPlay = isMenuActive && isEnabled && !loadingTrack;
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
