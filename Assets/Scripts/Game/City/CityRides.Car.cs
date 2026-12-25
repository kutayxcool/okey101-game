using UnityEngine;

namespace Okey.Game
{
    // Arabanın yolu: arka aksın çevresinde döner, dört tekerinin bastığı zemine oturur, gövdesi kutu olarak çarpar ve sıyırır.
    internal sealed partial class CityRides
    {
        static readonly Collider[] near4 = new Collider[24];
        static readonly RaycastHit[] cast = new RaycastHit[24];
        static readonly Vector3 centre = new(0, .90f, 0);
        float settle;           // zemine oturma: ilk karede 0, sonra yumuşar
        float pitch4, roll4;
        bool sliding;           // tekerler yandan kayıyor

        // Kendi gövdemiz ve taşınan oyuncu engel sayılmaz.
        bool Own(Component c) => c.transform.IsChildOf(bike.Root) || c.transform.IsChildOf(HouseMode.Walker.transform);

        void Drive(float dt, float was, float gas, bool hand, float grip)
        {
            float a = Mathf.Abs(v), axle = bike.Nose * 1.16f;
            float steer = handle * Mathf.Lerp(34, 5, Mathf.InverseLerp(2, 30, a));
            float rate = v / axle * Mathf.Tan(steer * Mathf.Deg2Rad), most = 10.2f * (.35f + .65f * grip) / Mathf.Max(a, 1);
            sliding = Mathf.Abs(rate) > most * 1.02f && a > 7;
            rate = Mathf.Clamp(rate, -most, most);
            if (hand && a > 5) { rate *= 1.45f; sliding = true; }
            float turned = rate * Mathf.Rad2Deg * dt, step = v * dt;
            var before = bike.Root.position;
            Quaternion now = Quaternion.Euler(0, yaw, 0), next = Quaternion.Euler(0, yaw + turned, 0);
            var go = now * Vector3.back * (axle / 2) + Quaternion.Euler(0, yaw + turned / 2, 0) * Vector3.forward * step + next * Vector3.forward * (axle / 2);
            go.y = 0;
            var half = new Vector3(bike.Wide - .04f, .50f, bike.Nose - .04f);
            float long1 = go.magnitude;
            if (long1 > .0005f)
            {
                var way = go / long1;
                int n = Physics.BoxCastNonAlloc(before + centre, half, way, cast, now, long1 + .04f, ~0, QueryTriggerInteraction.Ignore);
                RaycastHit wall = default;
                float room = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    // Başta değen (uzaklığı sıfır) engelden aşağıdaki itme kurtarır.
                    if (cast[i].distance <= 0 || Own(cast[i].collider) || cast[i].distance > room || Mathf.Abs(cast[i].normal.y) > .7f) continue;
                    (wall, room) = (cast[i], cast[i].distance);
                }
                if (wall.collider)
                {
                    var side = wall.normal;
                    side.y = 0;
                    side.Normalize();
                    float head = -Vector3.Dot(side, way);
                    room = Mathf.Max(0, room - .03f);
                    if (head > .42f)
                    {
                        Bump(a * head, wall.point);
                        go = way * Mathf.Min(room, long1);
                        turned = 0;
                        v = a > 3 ? -v * .12f : 0;
                    }
                    else if (head > 0)
                    {
                        // Sıyırma: hız düşer, burun duvar boyunca döner.
                        var along = way + side * head;
                        go = way * Mathf.Min(room, long1) + along * Mathf.Max(0, long1 - room);
                        float to = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg + (v < 0 ? 180 : 0);
                        turned = Mathf.MoveTowards(0, Mathf.DeltaAngle(yaw, to), 70 * dt);
                        v *= Mathf.Exp(-dt * (.5f + head * 3));
                    }
                }
            }
            yaw += turned;
            var at = before + go;
            var rot = Quaternion.Euler(0, yaw, 0);
            // Köşe bir yere girdiyse dışarı itilir.
            for (int k = 0; k < 3; k++)
            {
                bool pushed = false;
                int n = Physics.OverlapBoxNonAlloc(at + centre, half, near4, rot, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var c = near4[i];
                    if (Own(c) || !Physics.ComputePenetration(bike.Shell, at, rot, c, c.transform.position, c.transform.rotation, out var way, out float deep)) continue;
                    way.y = 0;
                    if (way.magnitude < .4f) continue;
                    at += way.normalized * Mathf.Min(deep, .3f);
                    pushed = true;
                }
                if (!pushed) break;
            }
            // Dört tekerin bastığı yer.
            float Under(float x, float z)
            {
                var p = at + rot * new Vector3(x, 0, z);
                float best = float.MinValue;
                int n = Physics.RaycastNonAlloc(new Vector3(p.x, before.y + .52f, p.z), Vector3.down, cast, 2.4f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) if (!Own(cast[i].collider) && cast[i].normal.y > .7f) best = Mathf.Max(best, cast[i].point.y);
                return best > float.MinValue ? best : before.y;
            }
            float t = axle / 2, w = bike.Wide - .10f, fl = Under(-w, t), fr = Under(w, t), rl = Under(-w, -t), rr = Under(w, -t);
            float soft = settle > 0 ? 1 - Mathf.Exp(-dt * 13) : 1;
            settle = 1;
            at.y = Mathf.Lerp(before.y, (fl + fr + rl + rr) / 4, soft);
            pitch4 = Mathf.Lerp(pitch4, -Mathf.Atan2((fl + fr - rl - rr) / 2, axle) * Mathf.Rad2Deg, soft);
            roll4 = Mathf.Lerp(roll4, Mathf.Atan2((fr + rr - fl - rl) / 2, 2 * w) * Mathf.Rad2Deg, soft);
            var moved = at - before;
            moved.y = 0;
            if (a > 1.5f && moved.magnitude < Mathf.Abs(step) * .35f) v *= Mathf.Exp(-dt * 7);
            bike.Root.SetPositionAndRotation(at, Quaternion.Euler(pitch4, yaw, roll4));
            var local = bike.Root.localPosition + StreetBuilder.Offset;
            if (Shut(local) || local.y < Apartman.StreetY - 1) { bike.Root.localPosition = safe; v = 0; }
            else if (Vector3.Distance(safe, bike.Root.localPosition) > .5f) safe = Vector3.Lerp(safe, bike.Root.localPosition, .7f);

            // Gövde virajda dışa yatar, gazda arkaya, frende öne basar.
            lean = Mathf.Lerp(lean, Mathf.Clamp(v * rate * .22f, -2.4f, 2.4f), 1 - Mathf.Exp(-dt * 6));
            squat = Mathf.Lerp(squat, Mathf.Clamp((v - was) / Mathf.Max(dt, .001f) * -.14f, -1.6f, 1.8f), 1 - Mathf.Exp(-dt * 6));
            bike.Pose(steer, lean, a / 55);
            bike.Lean.localRotation = Quaternion.Euler(squat, 0, lean);
            Rolled(dt, moved.magnitude, gas, hand);
        }
    }
}
