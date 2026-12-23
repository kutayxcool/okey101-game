using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    // Bir yol boyunca yürüyen kişi. Oyuncunun içinden geçmez, önünde biri varsa yavaşlar.
    internal sealed class FolkWalker
    {
        public Folk Folk;
        public List<Vector3> Path = new();
        public int Step;
        public float Pace = 1.25f, Speed;
        float patience, owed;

        public bool There => Step >= Path.Count;
        public Vector3 At { get => Folk.Frame.localPosition; set => Folk.Frame.localPosition = value; }
        public Quaternion Facing { get => Folk.Frame.localRotation; set => Folk.Frame.localRotation = value; }
        public void Go(List<Vector3> path) { Path = path; Step = 0; }
        public void Stop() { Path.Clear(); Step = 0; Speed = 0; }

        /// <summary>player: gözün aynı kökteki yeri.</summary>
        public void Move(float dt, Vector3 player, IReadOnlyList<FolkWalker> others)
        {
            if (There) { Speed = 0; return; }
            var at = At;
            var to = Path[Step] - at;
            float left = to.magnitude;
            if (left < .05f) { Step++; if (There) Speed = 0; return; }
            var dir = to / left;
            var flat = new Vector3(dir.x, 0, dir.z);
            float pace = Pace;
            player.y -= 1.62f;
            if (Ahead(at, flat, player, .75f)) { patience += dt; if (patience < 2.5f) pace = 0; } else patience = Mathf.Max(0, patience - dt);
            if (pace > 0) foreach (var o in others) if (o != this && o.Folk != null && Ahead(at, flat, o.At, .5f)) { pace *= .45f; break; }
            if (flat.sqrMagnitude > .001f)
            {
                var want = Quaternion.LookRotation(flat);
                float off = Quaternion.Angle(Facing, want);
                Facing = Quaternion.RotateTowards(Facing, want, dt * Mathf.Max(200, off * 6));
                if (off > 70) pace *= .25f;
            }
            Speed = Mathf.MoveTowards(Speed, pace, dt * 5);
            float go = Mathf.Min(left, Speed * dt);
            At = at + dir * go;
            if (go >= left - .001f) Step++;
        }

        public void Turn(float yaw, float dt, float rate = 220) => Facing = Quaternion.RotateTowards(Facing, Quaternion.Euler(0, yaw, 0), dt * rate);

        /// <summary>Uzaktakinin ve arkadakinin duruşu seyrek hesaplanır; geçen süre biriktirilir.</summary>
        public void Pose(float dt, int every)
        {
            owed += dt;
            if (every > 1 && (Time.frameCount + (Folk.Frame.GetHashCode() & 0xff)) % every != 0) return;
            Folk.Tick(owed, Speed);
            owed = 0;
        }

        static bool Ahead(Vector3 at, Vector3 dir, Vector3 other, float reach)
        {
            var d = other - at;
            if (Mathf.Abs(d.y) > 1.2f) return false;
            d.y = 0;
            return d.sqrMagnitude < reach * reach && Vector3.Dot(d, dir) > .1f;
        }

        public void Free() { Folk?.Free(); Folk = null; }
    }
}
