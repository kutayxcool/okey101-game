using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Cemal Dayı'nın gövdesi: verilen yolda yürür, askılı tepsiyi taşır, çayı uzatır, bekler.
    // Okey masasında CemalDayiNpc, Çiçek Kıraathanesi'nde TeaMan kullanır. Yol ve hedefler üst nesnenin yerelindedir.
    internal sealed class CemalBody
    {
        const float WalkSpeed = 1.10f;
        const float TurnSpeed = 7.5f;
        static readonly Vector3 CarryAt = new(.27f, 1.02f, .27f), ServeAt = new(.30f, 1.06f, .36f); // tepsiyi tutan el

        public readonly Transform Frame;
        readonly Folk folk;
        readonly Transform tray, glasses, cup; // sağ elinden sarkan askılı çay tepsisi, sol eliyle uzattığı bardak
        readonly float scale;
        float swing;
        bool full;
        Transform onTray, inHand; // ısmarlanan kahve ya da tatlı; yoksa çay bardakları
        int load = -1;

        public Vector3 HeadWorld => folk != null ? folk.HeadTop : Frame.TransformPoint(new Vector3(0, 1.84f * scale, 0));
        public Vector3 TeaWorld => Frame.TransformPoint(new Vector3(.16f, 1.10f, .34f) * scale);

        public CemalBody(Transform parent, Vector3 at, float yaw, float scale)
        {
            this.scale = scale;
            Frame = Root(parent, "CemalDayi", at);
            Frame.localRotation = Quaternion.Euler(0, yaw, 0);
            folk = Folk.Create(Frame, RoomArt.Current ? RoomArt.Current.cemalDayi : null, 0, 7, scale);
            if (!Bootstrap.Current) return;
            if (folk == null)
            {
                Box(Frame, new(0, 1.0f, 0), new(.36f, 1.1f, .22f), 0x3b3129);
                Ball(Frame, new(0, 1.66f, 0), new(.20f, .23f, .20f), 0xc79272);
            }
            else folk.Mood = .45f;
            tray = Tray(Frame, out glasses);
            tray.gameObject.SetActive(false);
            cup = Root(Frame, "Uzatılan çay");
            Disc(cup, new Vector3(0, .003f, 0), .085f, .006f, 0xeeeeee);
            Disc(cup, new Vector3(0, .034f, 0), .042f, .056f, 0x8a2a10);
            Disc(cup, new Vector3(0, .07f, 0), .044f, .018f, 0xd6dcd8);
            cup.gameObject.SetActive(false);
        }

        static Transform Tray(Transform parent, out Transform glasses)
        {
            const int Steel = 0xaeb4b8;
            var t = Root(parent, "Askılı tepsi");
            Disc(t, new(0, -.33f, 0), .32f, .008f, Steel);
            for (int i = 0; i < 3; i++)
            {
                var edge = Quaternion.Euler(0, i * 120 + 30, 0) * new Vector3(0, -.33f, .15f);
                HouseRoom.Line(t, edge, new Vector3(0, -.03f, 0), .007f, Steel);
            }
            Ball(t, new(0, -.015f, 0), new(.035f, .035f, .035f), Steel);
            glasses = Root(t, "Bardaklar", new(0, -.326f, 0));
            for (int i = 0; i < 4; i++)
            {
                var at = Quaternion.Euler(0, i * 90 + 15, 0) * new Vector3(0, 0, .085f);
                Disc(glasses, at + new Vector3(0, .003f, 0), .085f, .006f, 0xeeeeee);
                Disc(glasses, at + new Vector3(0, .034f, 0), .042f, .056f, 0x8a2a10);
                Disc(glasses, at + new Vector3(0, .07f, 0), .044f, .018f, 0xd6dcd8);
            }
            return t;
        }

        bool Carrying => tray && tray.gameObject.activeSelf;

        // Duruşu yerleştirir; tepsi avuçtan sarkar, kol sallansa da düz durur.
        void Pose(float dt, float speed)
        {
            folk?.Tick(dt, speed);
            swing += dt * (speed > .08f ? 7.6f : 1.4f);
            if (!Carrying) return;
            tray.position = folk != null ? folk.Grip(1) : Frame.TransformPoint(CarryAt * scale);
            float sway = speed > .08f ? 1 : .35f;
            tray.localRotation = Quaternion.Euler(1.8f * sway * Mathf.Sin(swing), 0, 1.4f * sway * Mathf.Cos(swing * .5f));
        }

        public void DropTray()
        {
            if (tray) tray.gameObject.SetActive(false);
        }

        public bool Walk(List<Vector3> path, ref int index, float dt)
        {
            if (index >= path.Count) return true;
            Vector3 target = path[index];
            Vector3 current = Frame.localPosition;
            Vector3 delta = target - current;
            delta.y = 0f;
            float dist = delta.magnitude;

            if (dist < 0.06f)
            {
                Frame.localPosition = target;
                index++;
                return index >= path.Count;
            }

            Vector3 moveDir = delta / dist;
            TurnTowardDir(moveDir, dt);
            Vector3 flatFwd = Frame.localRotation * Vector3.forward; // yol gibi üst nesnenin yerelinde
            flatFwd.y = 0f;
            float align = flatFwd.sqrMagnitude > 0.001f ? Vector3.Dot(flatFwd.normalized, moveDir) : 1f;
            if (align < 0.45f)
            {
                // Pivot smoothly on his feet when turning around after serving tea instead of sliding backwards!
                AnimateWalk(dt, 0.35f);
                return false;
            }

            float speedScale = Mathf.Clamp01((align - 0.30f) / 0.55f);
            float step = Mathf.Min(dist, WalkSpeed * speedScale * dt);
            Frame.localPosition = current + moveDir * step;
            AnimateWalk(dt, Mathf.Max(0.45f, speedScale), step);
            return false;
        }

        public void TurnTo(Vector3 roomTarget, float dt)
        {
            Vector3 dir = roomTarget - Frame.localPosition;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            TurnTowardDir(dir.normalized, dt);
        }

        void TurnTowardDir(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion goal = Quaternion.LookRotation(dir.normalized, Vector3.up);
            Frame.localRotation = Quaternion.Slerp(Frame.localRotation, goal, 1f - Mathf.Exp(-TurnSpeed * dt));
        }

        void AnimateWalk(float dt, float speedRatio = 1f, float stepMeters = 0f)
        {
            if (folk != null)
            {
                folk.Hands = FolkHands.Swing;
                folk.Bend = 0;
                folk.LeftGoal = null;
                folk.RightGoal = Carrying ? CarryAt * scale : null;
            }
            if (cup) cup.gameObject.SetActive(false);
            Pose(dt, dt > 0 && stepMeters > 0 ? stepMeters / dt : .35f * speedRatio);
        }

        /// <summary>Tepsiyle: sol eliyle bardağı masaya uzatır. Tepsisizken ocakta demliği tutar, bardak çalkalar.</summary>
        public void Serve(float dt, float blend)
        {
            if (folk != null)
            {
                bool offer = Carrying;
                folk.Hands = offer ? FolkHands.Swing : FolkHands.Work;
                folk.Bend = offer ? blend * 13 : 5;
                folk.RightGoal = offer ? Vector3.Lerp(CarryAt, ServeAt, blend) * scale : null;
                folk.LeftGoal = offer ? Vector3.Lerp(new Vector3(.10f, .86f, .30f), new Vector3(-.06f, .93f, .50f), blend) * scale : null;
                var give = inHand ? inHand : cup;
                if (cup) cup.gameObject.SetActive(give == cup && offer && full && blend > .2f);
                if (inHand) inHand.gameObject.SetActive(offer && full && blend > .2f);
            }
            Pose(dt, 0);
            if (cup && cup.gameObject.activeSelf) cup.position = folk.Grip(-1) + Vector3.up * .01f;
            if (inHand && inHand.gameObject.activeSelf) inHand.position = folk.Grip(-1) + Vector3.up * .01f;
        }

        public void Idle(float dt)
        {
            if (folk != null)
            {
                folk.Hands = FolkHands.Swing;
                folk.Bend = 0;
                folk.LeftGoal = null;
                folk.RightGoal = Carrying ? CarryAt * scale : null;
            }
            if (cup) cup.gameObject.SetActive(false);
            if (inHand) inHand.gameObject.SetActive(false);
            Pose(dt, 0);
        }

        /// <summary>Tepside ne taşınacak: menü kalemi, −1 çay bardakları.</summary>
        public void Load(int item)
        {
            if (!tray || item == load) return;
            load = item;
            if (onTray) Object.Destroy(onTray.gameObject);
            if (inHand) Object.Destroy(inHand.gameObject);
            onTray = inHand = null;
            if (item < 0) return;
            onTray = VenueProps.Put(item, 2, tray, new Vector3(0, -.326f, 0));
            inHand = VenueProps.Put(item, 2, Frame, Vector3.zero);
            inHand.gameObject.SetActive(false);
        }

        public void ShowTea(bool visible)
        {
            full = visible;
            if (!tray) return;
            glasses.gameObject.SetActive(visible && !onTray);
            if (onTray) onTray.gameObject.SetActive(visible);
            if (visible) tray.gameObject.SetActive(true); // boşalan tepsi ocağa dönene kadar elinde kalır
        }
    }
}
