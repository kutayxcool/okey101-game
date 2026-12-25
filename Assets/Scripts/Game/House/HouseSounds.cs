using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    internal static class HouseSounds
    {
        internal enum Cue { Creak, Scrape, Hum, Seal, Step, Static, Jingle, Murmur, Knock }
        static readonly Dictionary<Cue,AudioClip> clips = new();
        const int Rate = 22050;

        internal static AudioSource Source(Transform parent)
        {
            var source = parent.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.minDistance = 1;
            source.maxDistance = 12;
            return source;
        }

        internal static void Play(AudioSource source, Cue cue, float gain = .4f)
        {
            source.PlayOneShot(Clip(cue),gain * Bootstrap.Current.settings.sfxVolume);
        }

        internal static void Loop(AudioSource source, Cue cue, float gain)
        {
            source.clip = Clip(cue);
            source.volume = gain * Bootstrap.Current.settings.sfxVolume;
            source.loop = true;
            source.Play();
        }

        static AudioClip Clip(Cue cue)
        {
            if (clips.TryGetValue(cue,out var clip) && clip) return clip;
            float length = cue switch
            {
                Cue.Murmur => 4, Cue.Hum => 1, Cue.Jingle => .8f, Cue.Knock => .82f,
                Cue.Creak => .46f, Cue.Scrape => .38f, Cue.Static => .14f, _ => .23f
            };
            var data = new float[Mathf.RoundToInt(Rate*length)];
            var rng = new System.Random(107);
            float noise=0, phase=0;
            float[] notes={392,523.25f,659.25f,784};
            float Tone(float cycles) => Mathf.Sin(2*Mathf.PI*cycles);
            for (int i=0;i<data.Length;i++)
            {
                float t=(float)i/Rate, u=t/length;
                float white=(float)rng.NextDouble()*2-1;
                noise=Mathf.Lerp(noise,white,.17f);
                float sample;
                switch (cue)
                {
                    case Cue.Hum:
                        data[i]=.53f*Tone(50*t)+.28f*Tone(100*t)+.1f*Tone(151*t);
                        continue;
                    case Cue.Creak:
                        phase+=(380+126*Tone(.7f*u)+19*Tone(37*t))/Rate;
                        sample=(.34f*Tone(phase)+.16f*Tone(2*phase)+noise*.68f)*Mathf.Sin(Mathf.PI*u);
                        break;
                    case Cue.Scrape:
                        sample=(noise+.1f*Tone(112*t))*(.71f+.27f*Tone(18*t));
                        break;
                    case Cue.Jingle:
                        float note=notes[Mathf.Min(3,(int)(t*5))];
                        sample=(.58f*Tone(t*note)+.14f*Tone(t*note*2))*Mathf.Sin(Mathf.PI*(t*5%1));
                        break;
                    case Cue.Murmur:
                        phase+=(121+18*Tone(t*1.75f)+9*Tone(t*4.5f))/Rate;
                        float voice=.35f*Tone(phase)+.19f*Tone(phase*2)+.12f*Tone(phase*5)+noise*.2f;
                        sample=voice*Mathf.Abs(Tone(2.75f*t)) * Mathf.Clamp01(1+Tone(.75f*t)*1.4f);
                        break;
                    case Cue.Knock:
                        // Tahtaya üç vuruş: tok gövde sesi ve kısa bir çıt.
                        sample=0;
                        for (int k=0;k<3;k++)
                        {
                            float w=t-k*.23f;
                            if (w<0) continue;
                            float hit=Mathf.Exp(-34*w);
                            sample+=(.62f*Tone(148*w)+.34f*Tone(262*w)+.16f*Tone(431*w)+noise*1.1f*Mathf.Exp(-120*w))*hit*(k==1 ? .82f : 1);
                        }
                        break;
                    case Cue.Static:
                        sample=white*.76f;
                        break;
                    default:
                        float hz=cue==Cue.Step ? 79 : 52;
                        sample=(.66f*Tone(hz*t+3*t*(1-u))+.65f*noise)*Mathf.Exp(-5*u);
                        break;
                }
                data[i]=sample*Mathf.Clamp01(Mathf.Min(t,length-t)*120);
            }
            clip=AudioClip.Create(cue.ToString(),data.Length,1,Rate,false);
            clip.SetData(data,0);
            clips[cue]=clip;
            return clip;
        }
    }
}
