using UnityEngine;

namespace Okey.Game
{
    internal static class TwoBoneIK
    {
        // Hint is a bend direction in the same space as root and target.
        // Clamp both ends of the reachable interval so neither bone has to stretch.
        internal static Vector3 Solve(Vector3 root, Vector3 target, Vector3 hint,
            float upper, float lower, out Vector3 end)
        {
            var delta = target - root;
            float distance = delta.magnitude;
            var axis = distance > .00001f ? delta / distance : Vector3.forward;
            var bend = Vector3.ProjectOnPlane(hint, axis);
            if (bend.sqrMagnitude < .000001f)
                bend = Vector3.Cross(axis, Mathf.Abs(axis.y) < .9f ? Vector3.up : Vector3.right);
            float d = Mathf.Clamp(distance, Mathf.Abs(upper - lower), upper + lower);
            end = root + axis * d;
            if (d < .000001f) return root + bend.normalized * upper;
            float along = (upper * upper - lower * lower + d * d) / (2 * d);
            float height = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            return root + axis * along + bend.normalized * height;
        }
    }
}
