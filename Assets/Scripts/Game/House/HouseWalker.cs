using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    [RequireComponent(typeof(CharacterController))]
    internal sealed class HouseWalker : MonoBehaviour
    {
        public bool InputEnabled = true;
        CharacterController body;
        Transform view;
        float pitch, vertical, phase;
        float stride;
        AudioSource feet;
        internal Vector2? Drive;  // geliştirici sınaması: klavye yerine bu noktaya (x, z) gerçek hareketle yürür
        internal bool DriveFast;
        /// <summary>Kariyer: açlık, yorgunluk ve içki yürüyüşü değiştirir. Pace hız çarpanı, Stagger 0–1 yalpalama.</summary>
        internal static float Pace = 1, Stagger;
        /// <summary>Denenen malın hâli: Rise gözü alçaltır ya da yükseltir, Drag bakışı, Quick adımı yavaşlatıp hızlandırır.</summary>
        internal static float Rise, Drag = 1, Quick = 1;
        /// <summary>Kavga: Fight adımı ağırlaştırır, Shove yediği vuruşun itişidir (dünyada, m/sn) ve hemen söner.</summary>
        internal static float Fight = 1;
        internal static Vector3 Shove;
        Vector3 ground;
        float falling;

        internal void Setup(Camera camera, HouseLayout layout)
        {
            body = GetComponent<CharacterController>();
            feet = HouseSounds.Source(transform);
            body.height = 1.75f;
            body.radius = .28f;
            body.center = Vector3.up * .875f;
            body.skinWidth = .025f;
            body.stepOffset = .13f;
            view = camera.transform;
            view.SetParent(transform, false);
            transform.rotation = Quaternion.Euler(0, layout.SpawnYaw, 0);
            pitch = 10;
            Look(0);
        }

        public void TeleportView(Vector3 eye, Vector3 euler)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(eye - Vector3.up * 1.62f, Quaternion.Euler(0,euler.y,0));
            body.enabled = true;
            pitch = Mathf.DeltaAngle(0,euler.x);
            vertical = phase = 0;
            ground = transform.position;
            falling = 0;
            view.SetPositionAndRotation(eye, Quaternion.Euler(euler));
        }

        // Kariyer: masada otururken gövde çarpışmaz, kamera serbest kalır; kalkınca aynı yerde devam eder.
        internal void Suspend(bool seated)
        {
            enabled = !seated;
            body.enabled = !seated;
            view.SetParent(seated ? null : transform, seated);
            if (seated) return;
            vertical = 0;
            Look(0);
        }

        /// <summary>Telefonun kamerasında sürükleyerek bakış.</summary>
        internal void Turn(float yaw, float up)
        {
            transform.Rotate(0, yaw, 0);
            pitch = Mathf.Clamp(pitch - up, -85, 85);
            Look(0);
        }

        void Look(float bob)
        {
            view.localPosition = Vector3.up * (1.62f + bob + Rise);
            view.localRotation = Quaternion.Euler(pitch,0,0);
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) HouseHud.Toggle();
            if (HouseHud.Paused || !InputEnabled) return;
            Cursor.lockState = CursorLockMode.Locked;
            var delta = (Mouse.current?.delta.ReadValue() ?? Vector2.zero) * Bootstrap.Current.settings.sensitivity * CityScope.Slow * Drag;
            transform.Rotate(0,delta.x,0);
            pitch = Mathf.Clamp(pitch - delta.y,-85,85);
            Vector3 move = default;
            if (keys != null)
            {
                if (keys.wKey.isPressed) move += transform.forward;
                if (keys.sKey.isPressed) move -= transform.forward;
                if (keys.dKey.isPressed) move += transform.right;
                if (keys.aKey.isPressed) move -= transform.right;
                move = move.normalized * (keys.shiftKey.isPressed ? 4.2f : 2.6f) * Pace * Quick * Fight;
                if (Stagger > .02f && move != default)
                {
                    // Yalpalar: ayak yana kayar, baş ağır ağır döner.
                    float wander = Mathf.Sin(Time.time * 1.15f) * .7f + Mathf.Sin(Time.time * .47f + 2) * .5f;
                    move += transform.right * (wander * Stagger * 1.5f);
                    transform.Rotate(0, wander * Stagger * 16 * Time.deltaTime, 0);
                }
            }
            if (Drive is Vector2 goal)
            {
                var way = new Vector3(goal.x - transform.position.x, 0, goal.y - transform.position.z);
                if (way.magnitude < .08f) Drive = null;
                else
                {
                    move = Vector3.ClampMagnitude(way.normalized * (DriveFast ? 4.2f : 2.6f), way.magnitude / Mathf.Max(Time.deltaTime, .001f));
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), 540 * Time.deltaTime);
                }
            }
            if (Shove != default)
            {
                move += Shove;
                Shove = Shove.sqrMagnitude < .01f ? default : Shove * Mathf.Exp(-7 * Time.deltaTime);
            }
            // Merdivenden koşarak inerken yerden kopmasın: aşağı bastırma yürüyüş hızıyla artar.
            vertical = body.isGrounded ? -Mathf.Max(2, move.magnitude * .75f) : vertical - 18 * Time.deltaTime;
            var before = transform.position;
            body.Move((move + Vector3.up * vertical) * Time.deltaTime);
            // Zemin bir an yoksa (sahne yeni açılırken) oyuncu boşluğa düşmesin: son bastığı yere döner.
            if (body.isGrounded) { ground = transform.position; falling = 0; }
            else if ((falling += Time.deltaTime) > .8f && transform.position.y < ground.y - 3.6f)
            {
                Debug.Log($"OKEY düşme kurtarıldı {transform.position:F1} -> {ground:F1}");
                body.enabled = false;
                transform.position = ground + Vector3.up * .05f;
                body.enabled = true;
                vertical = falling = 0;
                before = transform.position;
            }
            var travel = transform.position - before;
            travel.y = 0;
            float distance = travel.magnitude;
            if (body.isGrounded) stride += distance;
            if (stride >= 1.15f)
            {
                stride %= 1.15f;
                // Hafif ve hep aynı çıkmayan adım: evdeki en sessiz ses.
                feet.pitch = Random.Range(.92f, 1.08f);
                HouseSounds.Play(feet, HouseSounds.Cue.Step, Random.Range(.075f, .105f));
            }
            phase += distance * 4;
            Look(distance > .0001f ? Mathf.Sin(phase) * (.008f + .03f * Stagger) : 0);
        }
    }
}
