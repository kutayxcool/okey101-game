using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    /// <summary>
    /// Balık tutma, kendi gözünden: Boşluk basılı tutulup bırakılınca olta savrulur, mantar dalınca basılır, sonra misina
    /// koparılmadan balık çekilir. Kural Okey.Core'daki FishFight'tadır; burada görünüşü ve tuşları vardır.
    /// </summary>
    internal sealed partial class CityFishing : MonoBehaviour
    {
        internal static CityFishing Current { get; private set; }
        internal enum Step { Ready, Charge, Fly, Wait, Fight, Show }

        const float EyeY = 1.76f, EyeZ = -.72f, Water = -1.03f;
        const int Minutes = 9;                     // bir atışın oyun saati

        CareerRunner runner;
        CareerState S => CareerMode.State;
        Transform frame;                           // yerel: +Z deniz, köken iskelenin kenarı
        readonly System.Random dice = new();
        Step step;
        float since, power, cast, yaw, pitch, look, lookUp;
        float biteAt, nibbleAt, dip, slide;
        int nibbles, fish, grams, caught;
        bool record, plunged, was;
        FishFight fight;
        Vector3 target, bob;

        internal Step Now => step;
        internal bool Plunged => plunged;
        internal FishFight Fighting => fight;
        internal int Caught => caught;
        internal (int fish, int grams) Hooked => (fish, grams);
        /// <summary>Sınama: Boşluk tuşunun yerine geçer.</summary>
        internal bool? Force;

        internal static void Open(int post, CareerRunner runner)
        {
            if (Current || runner.Busy || runner.Table >= 0 || CityRides.Riding != null) return;
            var g = new GameObject("Balık tutma");
            g.transform.SetParent(HouseMode.Root, false);
            g.transform.localPosition = CityHarbour.There(CityHarbour.Posts[post], 0, CityHarbour.PostZ);
            var f = g.AddComponent<CityFishing>();
            (f.runner, f.frame) = (runner, g.transform);
            Current = f;
            HouseMode.Walker.TeleportView(g.transform.TransformPoint(new Vector3(0, EyeY, EyeZ)), new Vector3(8, 0, 0));
            Physics.SyncTransforms();
            runner.Hold(true);
            HouseMode.Mounted(true);
            HouseInteraction.Idle = true;
            HouseHud.OpenModal(f.Leave);
            f.pitch = 9;
            f.Model();
            f.Ui();
            f.Go(Step.Ready);
            f.LateUpdate();
        }

        internal void Leave()
        {
            if (this != Current) return;
            Current = null;
            HouseHud.CloseModal();
            HouseInteraction.Idle = false;
            runner.Hold(false);
            HouseMode.Mounted(false);
            var eye = HouseMode.Eye.transform.eulerAngles;
            HouseMode.Walker.TeleportView(frame.TransformPoint(new Vector3(0, EyeY, EyeZ - .35f)), new Vector3(6, eye.y, 0));
            Physics.SyncTransforms();
            if (canvas) Destroy(canvas.gameObject);
            runner.MoneyChanged();
            runner.Ui.CareerHud();
            CareerMode.Save();
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Current == this) { Current = null; HouseInteraction.Idle = false; }
            if (canvas) Destroy(canvas.gameObject);
        }

        void Go(Step to) { step = to; since = 0; Draw(); }

        void Update()
        {
            if (this != Current) return;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) { Leave(); return; }
            Cursor.lockState = CursorLockMode.Locked;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            since += dt;
            bool held = Force ?? (keys != null && keys.spaceKey.isPressed || mouse != null && mouse.leftButton.isPressed), down = held && !was, up = !held && was;
            was = held;
            if (mouse != null && Force == null)
            {
                var d = mouse.delta.ReadValue() * Bootstrap.Current.settings.sensitivity;
                yaw = Mathf.Clamp(yaw + d.x, -48, 48);
                pitch = Mathf.Clamp(pitch - d.y, -22, 38);
            }
            switch (step)
            {
                case Step.Ready:
                    if (down) { power = 0; Go(Step.Charge); }
                    break;
                case Step.Charge:
                    power = Mathf.PingPong(since * .95f, 1);
                    if (up) Throw();
                    break;
                case Step.Fly:
                    Flying(dt);
                    break;
                case Step.Wait:
                    Waiting(dt, down);
                    break;
                case Step.Fight:
                    Fighting1(dt, held);
                    break;
                case Step.Show:
                    if (down && since > .6f)
                    {
                        if (S.Jobs.creel.Count >= CareerState.CreelLimit) { runner.Ui.Toast("Kovan doldu. Balıkçı Hacer hepsini alır."); Leave(); return; }
                        Go(Step.Ready);
                    }
                    break;
            }
            Meters();
        }

        // ---------- Atış ----------

        void Throw()
        {
            cast = Mathf.Clamp(power, .08f, 1);
            var way = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            target = way * (5 + 13 * cast);
            target.y = Water;
            slide = 0;
            Sound(CitySounds.Swish, .5f);
            Go(Step.Fly);
        }

        void Flying(float dt)
        {
            float t = Mathf.Clamp01((since - .16f) / (.75f + .5f * cast));
            var from = frame.InverseTransformPoint(tip.position);
            bob = Vector3.Lerp(from, target, t) + Vector3.up * (4 * t * (1 - t) * (1.4f + 1.8f * cast));
            if (t < 1) return;
            Splash(.7f, .5f);
            // Uzağa atılana ve yağmurda çabuk gelir.
            biteAt = (3.2f + 5.5f * (float)dice.NextDouble()) * (1.15f - .35f * cast) * (1 - .3f * CityWeather.Wet);
            nibbles = dice.Next(1, 4);
            nibbleAt = biteAt * (.35f + .2f * (float)dice.NextDouble());
            plunged = false;
            dip = 0;
            (fish, grams) = FishBook.Bite(dice, S.Data.minute / 60 % 24, CityWeather.Wet, cast);
            Go(Step.Wait);
        }

        // ---------- Bekleyiş ----------

        /// <summary>Mantar daldıktan sonra basmak için tanınan süre, saniye.</summary>
        float Window => 1.05f - .35f * FishBook.All[fish].Fight;

        void Waiting(float dt, bool down)
        {
            if (!plunged)
            {
                dip = Mathf.MoveTowards(dip, 0, dt * .35f);
                if (nibbles > 0 && since > nibbleAt)
                {
                    // Balık yemi yokluyor: mantar hafifçe oynar.
                    nibbles--;
                    dip = .06f + .05f * (float)dice.NextDouble();
                    Sound(CitySounds.Plop, .35f, 1.2f);
                    Ring(.5f);
                    nibbleAt = Mathf.Lerp(since, biteAt, .3f + .4f * (float)dice.NextDouble());
                }
                if (since > biteAt)
                {
                    plunged = true;
                    since = 0;
                    Splash(1, .8f);
                    Sound(CitySounds.Plop, .9f, .8f);
                    Draw();
                }
                else if (down) Miss("Erken çektin, daha yokluyordu.");
                return;
            }
            dip = Mathf.MoveTowards(dip, .42f, dt * 3);
            if (down)
            {
                fight = new FishFight(fish, grams, dice);
                Sound(CitySounds.Swish, .35f, .8f);
                Go(Step.Fight);
            }
            else if (since > Window) Miss("Geç kaldın, yemi alıp gitti.");
        }

        void Miss(string why)
        {
            Spend();
            Say(why, false);
            fight = null;
            Go(Step.Ready);
        }

        void Spend()
        {
            S.FishingTime(Minutes);
            runner.Ui.CareerHud();
        }

        // ---------- Çekiş ----------

        float clickAt, splashAt;
        void Fighting1(float dt, bool held)
        {
            fight.Tick(dt, held);
            slide = Mathf.Lerp(slide, Mathf.Sin(since * 1.15f) * (.5f + 1.6f * fight.Strength) * (.5f + fight.Pull), dt * 2.4f);
            var near = Quaternion.Euler(0, yaw * .35f, 0) * new Vector3(.1f, Water, 1.1f);
            bob = Vector3.Lerp(target, near, fight.Near);
            bob.x += slide * (1 - .6f * fight.Near);
            dip = .18f + .25f * fight.Pull;
            if (held && Time.time > clickAt) { clickAt = Time.time + Mathf.Lerp(.055f, .13f, fight.Tension); Sound(CitySounds.Ratchet, .30f, 1.1f - .3f * fight.Tension); }
            if (fight.Pull > .35f && Time.time > splashAt) { splashAt = Time.time + .45f + .5f * (float)dice.NextDouble(); Splash(.45f + .5f * fight.Pull, .35f); }
            if (!fight.Over) return;
            string name = FishBook.All[fish].Name;
            if (fight.Landed)
            {
                Spend();
                record = S.Land(fish, grams);
                caught++;
                Splash(1, .9f);
                Sound(CitySounds.Swish, .4f, .9f);
                ScreenSound.Play(FishBook.All[fish].Junk ? "kaybet" : record ? "kazan1" : "kazan0", .55f);
                Catch();
                Go(Step.Show);
                CareerMode.Save();
                return;
            }
            Sound(fight.Snapped ? CitySounds.Snap : CitySounds.Plop, .8f);
            Miss(fight.Snapped ? $"Misina koptu, {Lang.T(name)} gitti. Asılınca bırak." : $"İğneden kurtuldu: {Lang.T(name)}. Misinayı gevşek bırakma.");
        }
    }
}
