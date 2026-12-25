using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Ismarlanan kahve ya da tatlı sehpanın boş köşesinde durur; sol el alıp ağza götürür.
    internal sealed partial class PlayerFigure
    {
        internal static readonly Vector3 TreatAt = new(-.952f, .7835f, -1.492f);
        internal static readonly Bounds TreatTarget = new(TreatAt + Vector3.up * .04f, new(.17f, .10f, .17f));
        const float Pick = .5f, Sip = 1.05f, Back = 1.75f, Done = 2.3f; // uzanma, ağza varış, geri dönüş, bitiş

        Transform treat, cup, fork;
        int treatNumber, treatLevel, nextLevel;
        float biteAt = -9;
        Vector3 cupRest;
        AudioSource treatSound;

        void SyncTreat(Chair c)
        {
            if (c.treat != treatNumber)
            {
                treatNumber = c.treat;
                nextLevel = c.bite;
                biteAt = -9;
                ShowTreat(c.bite);
                if (treatNumber > 0) Play(CemalDayiNpc.ServeClink, .5f);
            }
            else if (treatNumber > 0 && c.bite != nextLevel)
            {
                if (c.bite < nextLevel) biteAt = Time.time;
                nextLevel = c.bite;
                if (figure == null || biteAt < Time.time - 1) ShowTreat(nextLevel);
            }
        }

        void ShowTreat(int level)
        {
            if (treat) Object.Destroy(treat.gameObject);
            treat = cup = null;
            treatLevel = level;
            var item = Treats.Of(treatNumber);
            if (item == null) return;
            treat = VenueProps.Put(item.Menu, level, root, TreatAt, 24);
            treat.localScale = Vector3.one * (item.Menu == VenueMenu.Coffee ? 1.12f : item.Menu == VenueMenu.Kunefe ? .74f : .84f);
            cup = item.Menu == VenueMenu.Coffee ? treat.Find("El") : null;
            if (cup) cupRest = root.InverseTransformPoint(cup.position);
        }

        void Play(AudioClip clip, float volume)
        {
            if (!clip) return;
            if (!treatSound)
            {
                treatSound = Root(root, "Tabak sesi", TreatAt).gameObject.AddComponent<AudioSource>();
                treatSound.spatialBlend = 1;
                treatSound.minDistance = .7f;
                treatSound.maxDistance = 6;
            }
            treatSound.PlayOneShot(clip, volume * Bootstrap.Current.settings.sfxVolume);
        }

        /// <summary>Sol el ikrama uzanıyorsa hedefi; değilse boş. Lokma ya da fincan elle birlikte gider.</summary>
        Vector3? TreatHand(float dt)
        {
            float t = Time.time - biteAt;
            if (treat && treatLevel != nextLevel && t >= Pick)
            {
                ShowTreat(nextLevel);
                Play(cup ? Tea.SipSound : CemalDayiNpc.ServeClink, cup ? .5f : .3f);
            }
            if (t > Done || !treat)
            {
                if (fork) fork.gameObject.SetActive(false);
                if (!cup) return null;
                cup.position = Vector3.Lerp(cup.position, root.TransformPoint(cupRest), dt * 10);
                cup.localRotation = Quaternion.Slerp(cup.localRotation, Quaternion.identity, dt * 9);
                return null;
            }
            var hand = TreatAt + new Vector3(.035f, .075f, -.01f);
            var mouth = figure.Mouth + figure.Gaze * new Vector3(-.055f, -.075f, .045f);
            if (t >= Pick) hand = Vector3.Lerp(hand, mouth, Mathf.SmoothStep(0, 1, t < Sip + .3f ? (t - Pick) / (Sip - Pick) : 1 - (t - Sip - .3f) / (Back - Sip - .3f)));
            var grip = figure.TeaGrip;
            bool holding = t >= Pick && t < Back;
            if (cup)
            {
                // Fincan parmakların ucunda gider, yudumda biraz yatar, sonra tabağına döner.
                float up = holding ? 1 : 0;
                var rest = root.TransformPoint(cupRest);
                cup.position = Vector3.Lerp(cup.position, holding ? grip.position + root.TransformDirection(new Vector3(.02f, -.012f, .03f)) : rest, holding ? Mathf.Clamp01((t - Pick) * 6) : dt * 10);
                float tilt = holding && t > Sip - .15f && t < Sip + .4f ? 32 : 0;
                cup.rotation = Quaternion.Slerp(cup.rotation, root.rotation * Quaternion.Euler(-tilt * up, 24, 0), dt * 9);
            }
            else
            {
                if (!fork)
                {
                    fork = Root(root, "Çatal");
                    Box(fork, new(0, 0, -.045f), new(.007f, .003f, .10f), 0xc4cad0);
                    Box(fork, new(0, 0, .022f), new(.019f, .003f, .038f), 0xc4cad0);
                    var bit = Ball(fork, new(0, .010f, .030f), new(.026f, .018f, .024f), 0xc8842c);
                    bit.name = "Lokma";
                }
                fork.gameObject.SetActive(true);
                fork.position = grip.position + root.TransformDirection(new Vector3(.03f, .012f, .055f));
                fork.localRotation = Quaternion.Euler(holding ? -14 : 24, 28, 0);
                fork.Find("Lokma").gameObject.SetActive(t >= Pick && t < Sip + .12f);
            }
            return hand;
        }
    }
}
