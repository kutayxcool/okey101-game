using System;
using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>
    /// Kariyerde günün saati: gökyüzü rengi, sis, dış cephelere vuran güneş/ay ve sokak lambaları.
    /// Ev ve kıraathanenin içi daha loştur; oyuncu dışarı çıkınca ortam ışığı yumuşakça açılır.
    /// </summary>
    internal sealed class CareerSky : MonoBehaviour
    {
        struct Key
        {
            public float Hour, Sun, Far;
            public Color Sky, Outdoor, Indoor, Light;
            public Key(float hour, Color sky, Color outdoor, Color indoor, float sun, Color light, float far)
            {
                Hour = hour; Sky = sky; Outdoor = outdoor; Indoor = indoor; Sun = sun; Light = light; Far = far;
            }
        }

        static readonly Color NightSky = new(.05f, .06f, .08f), NightRoom = new(.15f, .14f, .13f), Moon = new(.58f, .66f, .86f);
        static readonly Key[] Keys =
        {
            new(0, NightSky, NightRoom, NightRoom, .42f, Moon, 95),
            new(6.2f, NightSky, NightRoom, NightRoom, .42f, Moon, 95),
            new(7.2f, new(.36f, .34f, .40f), new(.25f, .24f, .26f), new(.22f, .21f, .20f), .45f, new(1, .74f, .58f), 105),
            new(8.2f, new(.58f, .61f, .66f), new(.36f, .37f, .39f), new(.32f, .31f, .295f), .80f, new(1, .90f, .78f), 125),
            new(11, new(.64f, .70f, .76f), new(.42f, .43f, .45f), new(.36f, .355f, .335f), 1.0f, new(1, .96f, .90f), 135),
            new(15.5f, new(.62f, .66f, .71f), new(.40f, .40f, .41f), new(.34f, .33f, .31f), .92f, new(1, .92f, .82f), 135),
            new(17.2f, new(.60f, .49f, .45f), new(.33f, .30f, .30f), new(.24f, .22f, .205f), .60f, new(1, .76f, .58f), 115),
            new(18.4f, new(.19f, .18f, .25f), new(.21f, .20f, .23f), new(.175f, .165f, .155f), .42f, new(.70f, .66f, .80f), 100),
            new(19.8f, NightSky, NightRoom, NightRoom, .42f, Moon, 95),
            new(24, NightSky, NightRoom, NightRoom, .42f, Moon, 95),
        };

        SkyPlan home, plan, next;   // next: birbirine bağlı semtlerde öteki yan
        float share;                // onun payı, 0–1
        Camera eye;
        float inside = 1, deep;

        internal SkyPlan Home => home;
        SkyDome dome;

        void OnDestroy() { if (dome) Destroy(dome.gameObject); }

        internal void Setup(HouseLayout house, Camera camera)
        {
            eye = camera;
            home = new SkyPlan { Suns = house.SkyLights, Lamps = house.StreetLamps, Window = house.WindowLight, Zone = HomeZone };
            Strengthen(home.Lamps);
            dome = SkyDome.Create(null, camera);
            Use(home);
        }

        // Kariyerde gece de sokakta yürünür: lambalar kaldırımı gerçekten aydınlatsın (titreyen lamba kendi hâlinde kalır).
        static void Strengthen(Transform lamps)
        {
            foreach (var lamp in lamps.GetComponentsInChildren<Light>(true))
                if (!lamp.GetComponent<HouseFlicker>()) lamp.intensity *= 5;
        }

        /// <summary>Mahalleye sonradan eklenen sokakların lambaları evin göğüyle birlikte yanıp söner.</summary>
        internal void AddLamps(Transform lamps)
        {
            Strengthen(lamps);
            // Bağlantı yollarında lambalar seyrektir: her biri daha geniş bir yeri aydınlatır.
            foreach (var lamp in lamps.GetComponentsInChildren<Light>(true))
                if (lamp.type == LightType.Point && lamp.range > 14) (lamp.intensity, lamp.range) = (lamp.intensity * 1.3f, 18);
            home.More.Add(lamps);
        }

        /// <summary>Başka mekâna geçildi: ışıklar, sis ve iç/dış ayrımı artık onundur.</summary>
        internal void Use(SkyPlan next)
        {
            plan = next;
            this.next = null;
            share = 0;
            plan.Remember();
            Clear = plan.Clear;
            Settle();
        }

        float clear;
        // Görüş uzaklığının çarpanı: sis ve kameranın en uzak noktası.
        float Clear
        {
            get => clear;
            set
            {
                if (Mathf.Abs(clear - value) < .004f) return;
                clear = value;
                RenderSettings.fogStartDistance = 30 * clear;
                HouseMode.Far = eye.farClipPlane = 140 * clear;
            }
        }

        /// <summary>
        /// İki bağlı semtin arasında: bulunulan semtin göğü ile ötekininki paya göre karışır. İkisinin güneşi de açıktır,
        /// güçleri paylarıyla çarpılır; ışık sokakta yürürken fark edilmeden döner.
        /// </summary>
        internal void Between(SkyPlan here, SkyPlan there, float part)
        {
            (plan, next, share) = (here, there, part);
            here.Remember();
            there.Remember();
            Clear = Mathf.Lerp(here.Clear, there.Clear, part);
        }

        // Evin ve kıraathanenin iç hacmi, ev kökünün yerel uzayında.
        static SkyZone HomeZone(Vector3 p)
        {
            if (Mathf.Abs(p.x) < 6 && Mathf.Abs(p.z) < 4.5f && p.y > -1 || Apartman.Contains(p) || OwnShop.Holds(p) || SportHall.Holds(p)) return SkyZone.Inside;
            var k = Quaternion.Euler(0, -Kiraathane.Yaw, 0) * (p - Kiraathane.Center);
            return Mathf.Abs(k.x) < 7.4f && Mathf.Abs(k.z) < 4.75f ? SkyZone.Inside : SkyZone.Outside;
        }

        SkyZone zone = SkyZone.Inside;
        // Masadayken ev kökü kaydırılmıştır; oturulan mekânın bölgesi geçerli kalır.
        SkyZone Zone() => CareerMode.AtTable ? zone == SkyZone.Outside ? SkyZone.Inside : zone : zone = plan.Zone(eye.transform.position);

        void Settle()
        {
            var at = Zone();
            inside = at == SkyZone.Outside ? 0 : 1;
            deep = at == SkyZone.Sealed ? 1 : 0;
        }

        internal void Apply(float minute)
        {
            float hour = minute / 60 % 24;
            int i = 1;
            while (i < Keys.Length - 1 && Keys[i].Hour < hour) i++;
            var a = Keys[i - 1];
            var b = Keys[i];
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.Hour, b.Hour, hour));
            var at = Zone();
            inside = Mathf.MoveTowards(inside, at == SkyZone.Outside ? 0 : 1, Time.deltaTime * 1.6f);
            deep = Mathf.MoveTowards(deep, at == SkyZone.Sealed ? 1 : 0, Time.deltaTime * 1.6f);

            float sun = Mathf.Lerp(a.Sun, b.Sun, t);
            bool dark = hour < 7.1f || hour > 17.3f;
            float day = dark ? 0 : Mathf.InverseLerp(.42f, 1, sun), fair = (next == null ? plan.Fair : Mathf.Lerp(plan.Fair, next.Fair, share)) * day;
            var sky = Color.Lerp(a.Sky, b.Sky, t) * (1 + .12f * fair);
            eye.backgroundColor = Color.Lerp(sky, plan.Buried * .5f, deep);
            RenderSettings.fogColor = eye.backgroundColor;
            RenderSettings.fogEndDistance = Mathf.Lerp(a.Far, b.Far, t) * clear;
            var room = Color.Lerp(a.Indoor, b.Indoor, t) * plan.Room;
            RenderSettings.ambientLight = Color.Lerp(Color.Lerp(Color.Lerp(a.Outdoor, b.Outdoor, t) * (1 + .30f * fair), room, inside), plan.Buried, deep);

            var tint = Color.Lerp(a.Light, b.Light, t);
            if (dome) dome.Paint(sky, tint, day, deep > .5f);
            Shine(plan, 1 - share);
            if (next != null) Shine(next, share);
            void Shine(SkyPlan p, float part)
            {
                for (int l = 0; l < p.Suns.Count; l++)
                {
                    p.Suns[l].color = tint;
                    p.Suns[l].intensity = sun * p.Power[l] * (1 + .45f * fair) * part;
                    if (p.Suns[l].enabled != part > .001f) p.Suns[l].enabled = part > .001f;
                }
                foreach (var lamps in p.AllLamps) if (lamps && lamps.gameObject.activeSelf != dark) lamps.gameObject.SetActive(dark);
                if (!p.Window) return;
                // Salon penceresinden giren ışık: gece sokak lambasının turuncusu, gündüz gök ışığı.
                p.Window.intensity = dark ? 1.5f : 4;
                p.Window.color = dark ? p.WindowNight : Color.Lerp(tint, Color.white, .5f);
            }
            plan.Follow?.Invoke(sky, tint, day);
        }

        /// <summary>Ekran görüntüsü çekimi: yumuşak geçişi beklemeden iç/dış ışığı yerleştirir.</summary>
        internal void Snap(float minute)
        {
            Settle();
            Apply(minute);
        }
    }

    internal enum SkyZone { Outside, Inside, Sealed }

    // Bir mekânın gökle ilişkisi: dış ışıkları, sokak lambaları, içerisi neresi, sis ne kadar uzak.
    internal sealed class SkyPlan
    {
        public List<Light> Suns = new();
        public Transform Lamps;              // yalnızca karanlıkta yanar
        public readonly List<Transform> More = new(); // aynı saatte yanan başka lambalar
        public IEnumerable<Transform> AllLamps { get { yield return Lamps; foreach (var l in More) yield return l; } }
        public Light Window;
        public Func<Vector3, SkyZone> Zone;  // ev kökünün yerelindeki göz konumuna göre
        public float Clear = 1;              // görüş uzaklığının çarpanı (deniz kıyısında ufuk açıktır)
        public float Fair;                   // gündüz fazladan açıklık: geniş ve açık meydanlarda güneş daha parlaktır
        public Color Room = Color.white;     // iç ortam ışığının tonu
        public Color Buried = new(.12f, .075f, .06f); // penceresiz bodrumun ortam ışığı
        public Action<Color, Color, float> Follow;    // gök rengi, ışık rengi, gündüz oranı (0 gece)

        internal float[] Power { get; private set; }
        internal Color WindowNight { get; private set; }

        // Işıkların kurulurken verilen güçleri bir kez okunur; sonra günün saatiyle çarpılır.
        internal void Remember()
        {
            if (Power != null) return;
            Power = new float[Suns.Count];
            for (int i = 0; i < Power.Length; i++) Power[i] = Suns[i].intensity / Suns[0].intensity;
            if (Window) WindowNight = Window.color;
        }
    }
}
