using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>İlan fotoğrafları: evin ya da işyerinin kendisi, öğle güneşinde bir kez çekilir. Sokaktaki saat değişmez.</summary>
    internal static class EstateArt
    {
        static readonly Texture2D[] homes = new Texture2D[4], firms = new Texture2D[3];

        internal static Texture2D Of(HomeKind k, CareerRunner runner)
        {
            if (k == HomeKind.Flat) return null;
            var (eye, look, fov) = k switch
            {
                HomeKind.Small => (new Vector3(4.6f, 3.4f, 7.2f), new Vector3(-1.6f, 1.7f, -5), 58f),
                HomeKind.Garden => (new Vector3(-7.5f, 4.2f, 8.4f), new Vector3(-.6f, 2.9f, -6), 62f),
                _ => (new Vector3(13.5f, 6.2f, 1.5f), new Vector3(1.5f, 2.2f, -14), 66f)
            };
            return Take(ref homes[(int)k], runner, CityHomes.There(k, eye.x, eye.y, eye.z), CityHomes.There(k, look.x, look.y, look.z), fov);
        }

        internal static Texture2D Of(FirmKind k, CareerRunner runner)
        {
            var (eye, look) = k switch
            {
                FirmKind.Cabs => (CityTaxi.There(7.5f, 3.6f, 6.5f), CityTaxi.There(0, 1.6f, -6)),
                FirmKind.Station => (CityStation.There(-10, 4.2f, 7), CityStation.There(1, 2, -8)),
                _ => (CityGallery.There(-11, 3.4f, 9), CityGallery.There(1, 2.6f, -7))
            };
            return Take(ref firms[(int)k], runner, eye, look, 62);
        }

        // Şehir kapalıyken (nezarethane) çekilmez; sonra yeniden denenir.
        static Texture2D Take(ref Texture2D shot, CareerRunner runner, Vector3 eye, Vector3 look, float fov)
        {
            if (shot) return shot;
            var city = runner.Places?.City;
            if (!city || !city.gameObject.activeInHierarchy) return null;
            const int W = 420, H = 280;
            var cam = new GameObject("İlan kamerası").AddComponent<Camera>();
            cam.CopyFrom(HouseMode.View);
            cam.enabled = false;
            cam.cullingMask = 1 << StreetBuilder.Outside;
            cam.fieldOfView = fov;
            cam.nearClipPlane = .1f;
            cam.aspect = (float)W / H;
            cam.transform.position = HouseMode.Root.TransformPoint(eye);
            cam.transform.LookAt(HouseMode.Root.TransformPoint(look));
            var target = RenderTexture.GetTemporary(W * 2, H * 2, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = target;
            bool fog = RenderSettings.fog;
            float now = CareerMode.State.Data.minute;
            runner.Sky.Snap(13 * 60);
            RenderSettings.fog = false;
            cam.Render();
            runner.Sky.Snap(now);
            RenderSettings.fog = fog;
            cam.targetTexture = null;
            var small = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(target, small);
            var was = RenderTexture.active;
            RenderTexture.active = small;
            shot = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "İlan", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            shot.Apply(true, true);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(target);
            RenderTexture.ReleaseTemporary(small);
            Object.Destroy(cam.gameObject);
            return shot;
        }
    }
}
