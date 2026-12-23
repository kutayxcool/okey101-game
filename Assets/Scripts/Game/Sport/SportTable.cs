using System;
using Okey.Core;
using Okey.Core.Sport;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Dart ve bilardonun üç boyutlu görünümü: eşya, ayakta oynayan rakipler, kamera ve sesler. Oturan karakter
    // yoktur; oyuncu kendi gözünden bakar, rakipler salonda yürür. Kök, oyun yerinin ortasıdır (zemin y=0).
    internal sealed partial class SportTable
    {
        readonly Bootstrap app;
        readonly Transform root, table, lamp;
        readonly Renderer[] lampMeshes;
        readonly int n, me, game;
        readonly AudioSource audio;
        readonly Folk[] folk = new Folk[RoomRules.MaxSeats];
        readonly int[] style = new int[RoomRules.MaxSeats], dress = new int[RoomRules.MaxSeats];
        ParlorInfo info;
        Snapshot view;

        // Kamera: her karede hedefe yumuşakça yaklaşır.
        Vector3 eyeAt;
        Quaternion eyeRot = Quaternion.identity;
        float eyeFov = 50;
        bool eyeSet;

        internal bool IsDart => game == RoomRules.Dart;
        internal ParlorInfo Info => info;
        /// <summary>Seyrederken masanın çevresindeki yer (derece) ve yükseklik; Alt basılıyken fareyle değişir.</summary>
        internal float Orbit = 34, OrbitHeight = 1.62f;
        internal bool MyTurn => info != null && info.turnSeat == me && info.winners.Length == 0;

        public SportTable(Bootstrap app, Transform room, int count, int me, Snapshot v)
        {
            this.app = app;
            this.me = me;
            n = count;
            game = v.game;
            root = Root(room, "Salon oyunu");
            audio = root.gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = .35f;
            (table, lamp, _) = SportHall.Furnish(root, game, v.poolVariant, true);
            lampMeshes = lamp.GetComponentsInChildren<Renderer>();
            for (int s = 0; s < n; s++) style[s] = -1;
            if (IsDart) BuildDart();
            else BuildPool(v.poolVariant == 1 ? PoolSpec.Carom : PoolSpec.Eight);
            Refresh(v);
        }

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        void Play(SportKit.Tone tone, float volume, float pitch = 1)
        {
            if (!audio || volume < .01f) return;
            audio.PlayOneShot(SportKit.Clip(tone), Mathf.Clamp01(volume) * app.SfxVolume);
        }

        public void Refresh(Snapshot v)
        {
            view = v;
            if (v.parlor == null) return;
            var before = info;
            info = v.parlor;
            for (int s = 0; s < n; s++)
            {
                var c = v.chairs[s];
                bool wanted = s != me && c.name != null;
                if (folk[s] != null && (!wanted || style[s] != c.avatar || dress[s] != c.look))
                {
                    LoseCue(s);
                    folk[s].Free();
                    folk[s] = null;
                }
                if (!wanted || folk[s] != null) continue;
                style[s] = c.avatar;
                dress[s] = c.look;
                folk[s] = Folk.Create(root, c.avatar, c.look, s * 5 + 11);
                if (folk[s] != null) Settle(s);
            }
            if (IsDart) RefreshDart(before);
            else RefreshPool(before);
        }

        void Settle(int s)
        {
            if (IsDart) PlaceDarter(s);
            else PlacePlayer(s);
        }

        /// <summary>Kameranın aradığı yer her karede bir kez hesaplanır; Board bunu istediği kadar uygular.</summary>
        public void Tick(float dt, float topDown)
        {
            if (info == null) return;
            if (IsDart) TickDart(dt);
            else TickPool(dt);
            var (at, look, up, fov, ease) = IsDart ? DartEye() : PoolEye(topDown);
            var rot = Quaternion.LookRotation(look - at, up);
            float k = eyeSet ? 1 - Mathf.Exp(-ease * dt) : 1;
            eyeSet = true;
            eyeAt = Vector3.Lerp(eyeAt, at, k);
            eyeRot = Quaternion.Slerp(eyeRot, rot, k);
            eyeFov = Mathf.Lerp(eyeFov, fov, k);
            // Kimsenin başının içine girilmez.
            for (int s = 0; s < n && !IsDart; s++)
            {
                if (folk[s] == null) continue;
                var away = eyeAt - root.InverseTransformPoint(folk[s].HeadTop);
                if (away.y > .7f) continue;
                away.y = 0;
                if (away.magnitude < .85f) eyeAt += away.normalized * (.85f - away.magnitude);
            }
            // Lamba başımızın önüne gelince çizilmez; ışığı yanmaya devam eder.
            var flat = eyeAt - lamp.localPosition;
            bool shown = IsDart || eyeAt.y < 1.5f || new Vector2(flat.x, flat.z).magnitude > 1.75f;
            foreach (var r in lampMeshes) if (r && r.enabled != shown) r.enabled = shown;
        }

        public void Apply(Camera camera, float shake)
        {
            var rot = root.rotation * eyeRot;
            if (shake > .01f) rot *= Quaternion.Euler(Mathf.Sin(Time.time * 41) * .3f * shake, Mathf.Sin(Time.time * 52) * .2f * shake, 0);
            camera.transform.SetPositionAndRotation(root.TransformPoint(eyeAt), rot);
            camera.fieldOfView = eyeFov;
        }

        public Vector3 HeadWorld(int s) => (uint)s < folk.Length && folk[s] != null ? folk[s].HeadTop
            : root.TransformPoint(eyeAt + eyeRot * new Vector3(0, -.1f, .6f));

        /// <summary>Sunucudan gelen olay: sevinç ve hayıflanma. Çarpışma sesleri oynatmadan gelir.</summary>
        public void Cue(int seat, int code, string message)
        {
            if (code >= ParlorHost.PoolCueBase)
            {
                switch ((PoolEventKind)(code - ParlorHost.PoolCueBase - 1))
                {
                    case PoolEventKind.Won: Play(SportKit.Tone.Cheer, .8f); Feel(seat, 1); break;
                    case PoolEventKind.Point: Play(SportKit.Tone.Cheer, .5f); Feel(seat, 1); break;
                    case PoolEventKind.Foul: Play(SportKit.Tone.Miss, .35f); Feel(seat, -1); break;
                }
                return;
            }
            switch ((DartEventKind)(code - ParlorHost.DartCueBase - 1))
            {
                case DartEventKind.Max: Play(SportKit.Tone.Cheer, .9f); Feel(seat, 1); break;
                case DartEventKind.LegWon: Play(SportKit.Tone.Cheer, .8f); Feel(seat, 1); break;
                case DartEventKind.Bust: Play(SportKit.Tone.Miss, .4f); Feel(seat, -1); break;
            }
        }

        readonly float[] moodUntil = new float[RoomRules.MaxSeats];
        void Feel(int seat, float mood)
        {
            if ((uint)seat >= folk.Length || folk[seat] == null) return;
            folk[seat].Mood = mood;
            moodUntil[seat] = Time.time + 2.4f;
        }

        void Calm()
        {
            for (int s = 0; s < n; s++) if (folk[s] != null && folk[s].Mood != 0 && Time.time > moodUntil[s]) folk[s].Mood = 0;
        }

        public void Dispose()
        {
            foreach (var f in folk) f?.Free();
            if (root) UnityEngine.Object.Destroy(root.gameObject);
        }

        // ---------- Çizgi yardımcısı ----------

        LineRenderer Line(string name, float width, int color, int points, bool loop = false)
        {
            var l = Root(root, name).gameObject.AddComponent<LineRenderer>();
            l.useWorldSpace = false;
            l.loop = loop;
            l.positionCount = points;
            l.widthMultiplier = width;
            l.numCornerVertices = 2;
            l.sharedMaterial = Paint(color, true);
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            l.enabled = false;
            return l;
        }
    }
}
