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

        HouseLayout layout;
        Camera eye;
        float inside = 1;
        float[] power;
        Color windowNight;

        internal void Setup(HouseLayout house, Camera camera)
        {
            layout = house;
            eye = camera;
            power = new float[layout.SkyLights.Count];
            for (int i = 0; i < power.Length; i++) power[i] = layout.SkyLights[i].intensity / layout.SkyLights[0].intensity;
            windowNight = layout.WindowLight.color;
            // Kariyerde gece de sokakta yürünür: lambalar kaldırımı gerçekten aydınlatsın (titreyen lamba kendi hâlinde kalır).
            foreach (var lamp in layout.StreetLamps.GetComponentsInChildren<Light>(true))
                if (!lamp.GetComponent<HouseFlicker>()) lamp.intensity *= 5;
            inside = Indoors() ? 1 : 0;
        }

        // Evin ve kıraathanenin iç hacmi, ev kökünün yerel uzayında.
        bool Indoors()
        {
            if (CareerMode.AtTable) return true;
            var p = eye.transform.position;
            if (Mathf.Abs(p.x) < 6 && Mathf.Abs(p.z) < 4.5f && p.y > -1 || Apartman.Contains(p)) return true;
            var k = Quaternion.Euler(0, -Kiraathane.Yaw, 0) * (p - Kiraathane.Center);
            return Mathf.Abs(k.x) < 7.4f && Mathf.Abs(k.z) < 4.75f;
        }

        internal void Apply(float minute)
        {
            float hour = minute / 60 % 24;
            int i = 1;
            while (i < Keys.Length - 1 && Keys[i].Hour < hour) i++;
            var a = Keys[i - 1];
            var b = Keys[i];
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.Hour, b.Hour, hour));

            var sky = Color.Lerp(a.Sky, b.Sky, t);
            eye.backgroundColor = sky;
            RenderSettings.fogColor = sky;
            RenderSettings.fogEndDistance = Mathf.Lerp(a.Far, b.Far, t);
            inside = Mathf.MoveTowards(inside, Indoors() ? 1 : 0, Time.deltaTime * 1.6f);
            RenderSettings.ambientLight = Color.Lerp(Color.Lerp(a.Outdoor, b.Outdoor, t), Color.Lerp(a.Indoor, b.Indoor, t), inside);

            var tint = Color.Lerp(a.Light, b.Light, t);
            float sun = Mathf.Lerp(a.Sun, b.Sun, t);
            for (int l = 0; l < power.Length; l++)
            {
                layout.SkyLights[l].color = tint;
                layout.SkyLights[l].intensity = sun * power[l];
            }
            bool dark = hour < 7.1f || hour > 17.3f;
            if (layout.StreetLamps.gameObject.activeSelf != dark) layout.StreetLamps.gameObject.SetActive(dark);
            // Salon penceresinden giren ışık: gece sokak lambasının turuncusu, gündüz gök ışığı.
            layout.WindowLight.intensity = dark ? 1.5f : 4;
            layout.WindowLight.color = dark ? windowNight : Color.Lerp(tint, Color.white, .5f);
        }

        /// <summary>Ekran görüntüsü çekimi: yumuşak geçişi beklemeden iç/dış ışığı yerleştirir.</summary>
        internal void Snap(float minute)
        {
            inside = Indoors() ? 1 : 0;
            Apply(minute);
        }
    }
}
