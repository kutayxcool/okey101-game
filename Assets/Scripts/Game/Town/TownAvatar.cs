using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>Sokakta, evde ya da mekânda görünen arkadaş: konumu ağdan gelir, adımları burada atılır.</summary>
    internal sealed class TownAvatar
    {
        readonly Transform home;
        readonly int member;
        Folk body;
        int style = -1, look = -1;
        TownPose now;
        bool placed;
        float speed, yaw, talk;
        Vector3 at;

        internal TownPose Pose => now;
        internal bool Shown => body != null && body.Frame.gameObject.activeSelf;
        internal Vector3 HeadTop => body.HeadTop;
        internal Vector3 Mouth => body.Mouth;
        internal float Speed => speed;

        internal TownAvatar(Transform parent, int who) => (home, member) = (parent, who);

        internal void Dress(int newStyle, int newLook)
        {
            if (body != null && newStyle == style && newLook == look) return;
            if (body != null && newStyle == style) { body.Dress(newLook); look = newLook; Lit(); return; }
            if (body != null) Ride(-1);
            body?.Free();
            (style, look) = (newStyle, newLook);
            body = Folk.Create(home, style, look, 17 + member * 31);
            if (body == null) return;
            body.Frame.name = "Arkadaş " + member;
            // Bakınca adı ve yapılabilecekler çıksın.
            var hit = body.Frame.gameObject.AddComponent<CapsuleCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .95f, 0);
            hit.height = 1.9f;
            hit.radius = .34f;
            var act = body.Frame.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => TownLife.On ? TownLife.Current.NameOf(member) : "";
            act.Use = () => { if (TownLife.On) TownLife.Current.Meet(member); };
            Lit();
            placed = false;
        }

        // Arkadaş hem sokakta hem içeride gezer: iki yerin lambası da onu aydınlatır.
        void Lit()
        {
            uint both = LightMask.Both(0, StreetBuilder.Outside);
            foreach (var r in body.Frame.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = both;
        }

        internal void Aim(TownPose p) => now = p;

        // ---------- Motorda ----------

        Motor bike;
        AudioSource engine;
        readonly RiderHelmet helmet = new();
        float lean;
        internal bool Rides => bike != null;

        void Ride(int model)
        {
            var coat = model < 0 || !TownLife.On ? default : TownLife.Current.RideOf(member, model);
            if (bike != null && bike.Model == model && bike.Look.Equals(coat) || bike == null && model < 0) return;
            if (bike != null)
            {
                helmet.Wear(body, false, 0, 0);
                body.Frame.SetParent(home, false);
                Object.Destroy(bike.Root.gameObject);
                bike = null;
                body.Pegs = body.LeftGoal = body.RightGoal = null;
                body.Bend = 0;
                Lit();
            }
            if (model < 0) return;
            bike = new Motor(home, model, look: coat);
            bike.Solid = false;
            bike.Down(false);
            body.Frame.SetParent(bike.Lean, false);
            body.Frame.localPosition = Motor.Seat;
            body.Frame.localRotation = Quaternion.identity;
            body.Pegs = Motor.Peg - Motor.Seat;
            helmet.Wear(body, true, Motor.StripeOf(model, coat), Motor.PaintOf(model, coat));
            engine = CitySounds.Loop(bike.Root.gameObject, CitySounds.Engine(model), 45);
            engine.Play();
        }

        void Rolling(float dt, float turned)
        {
            bike.Root.localPosition = at;
            bike.Root.localRotation = Quaternion.Euler(0, yaw, 0);
            lean = Mathf.Lerp(lean, -Mathf.Clamp(Mathf.Atan(speed * turned * Mathf.Deg2Rad / 9.81f) * Mathf.Rad2Deg, -36, 36), 1 - Mathf.Exp(-dt * 6));
            bike.Pose(Mathf.Clamp(turned * .3f, -24, 24), lean, speed / 33);
            bike.Roll(speed * dt);
            bike.Lamp(Motor.Dark);
            bike.Neon(Motor.Dark);
            (body.LeftGoal, body.RightGoal) = (bike.Hand(-1), bike.Hand(1));
            body.Bend = 9;
            body.Look = null;
            float revs = CitySounds.Revs(speed / CareerState.RideModels[bike.Model].Top, speed > 1);
            engine.pitch = Mathf.Lerp(engine.pitch, .72f + revs * 1.75f, 1 - Mathf.Exp(-dt * 8));
            engine.volume = KiraathanePeople.Quiet ? 0 : (.22f + .22f * revs) * KiraathanePeople.Volume;
        }

        internal void Tick(float dt, bool visible, float voice)
        {
            if (body == null) return;
            // Tam üstümüzde duran arkadaşın içi görünmesin.
            if (visible && HouseMode.Eye && (HouseMode.Eye.transform.position - home.TransformPoint(now.At + Vector3.up * 1.6f)).sqrMagnitude < .16f) visible = false;
            Ride(visible ? now.Ride : -1);
            if (body.Frame.gameObject.activeSelf != visible) { body.Frame.gameObject.SetActive(visible); placed = false; }
            if (!visible || dt <= 0) return;
            bool lying = now.Has(TownPose.Lying), sitting = now.Has(TownPose.Sitting) && !lying;
            if (!placed || (now.At - at).sqrMagnitude > (bike != null ? 144 : 9))
            {
                at = now.At;
                yaw = now.Yaw;
                speed = 0;
                placed = true;
            }
            // On kare/saniye gelen konumlar arasında yumuşak geçiş.
            var before = at;
            at = Vector3.Lerp(at, now.At, 1 - Mathf.Exp(-dt * 9));
            var moved = at - before;
            moved.y = 0;
            speed = Mathf.Lerp(speed, moved.magnitude / dt, 1 - Mathf.Exp(-dt * 10));
            float faced = yaw;
            yaw = Mathf.LerpAngle(yaw, now.Yaw, 1 - Mathf.Exp(-dt * 10));
            if (bike != null) sitting = true;
            body.Sitting = sitting;
            body.Hands = sitting ? FolkHands.Table : now.Has(TownPose.Phone) ? FolkHands.Chin : FolkHands.Swing;
            talk = Mathf.MoveTowards(talk, voice, dt * 6);
            body.Talking = talk > .05f;
            if (bike != null) Rolling(dt, Mathf.DeltaAngle(faced, yaw) / dt);
            else if (lying)
            {
                // Sırtüstü: başı gözün geldiği yerde, yüzü tavana dönük.
                var flat = Quaternion.Euler(0, yaw, 0);
                body.Frame.localRotation = Quaternion.LookRotation(Vector3.up, flat * Vector3.back);
                body.Frame.localPosition = at + flat * Vector3.forward * 1.52f - Vector3.up * .10f;
                body.Look = null;
            }
            else
            {
                body.Frame.localRotation = Quaternion.Euler(0, yaw, 0);
                body.Frame.localPosition = at;
                body.Look = speed > .3f ? (Vector3?)null : home.TransformPoint(at + Vector3.up * 1.55f + Quaternion.Euler(now.Pitch, yaw, 0) * Vector3.forward * 3);
            }
            body.Tick(dt, lying || sitting ? 0 : speed);
        }

        internal void Free() { if (body != null) Ride(-1); body?.Free(); body = null; }
    }
}
