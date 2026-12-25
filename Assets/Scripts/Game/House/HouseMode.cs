using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Okey.Game
{
    internal static class HouseMode
    {
        static Transform root;
        static Camera camera;
        static float previousFov;
        static HouseTv tv;
        static (bool on, FogMode mode, Color color, float start, float end) fogWas;
        internal static System.Action<string> BeforeShot = null;
        internal static HouseWalker Walker { get; private set; }
        public static bool Active => root != null;
        internal static Transform Root => root;
        internal static Camera Eye => camera;
        /// <summary>Şu an çizen göz: gezinirken yürüyenin, masada oyunun kamerası.</summary>
        internal static Camera View => camera && camera.isActiveAndEnabled ? camera : Bootstrap.Current.MainCamera;
        internal static float Far = 140; // bulunulan mekânın görüş uzaklığı
        static Color skyWas;
        public static HouseLayout Layout { get; private set; }

        /// <summary>Sokağımız RichCity'nin yollarına bağlı mı (kariyer)?</summary>
        internal static bool City { get; private set; }

        public static void Enter(Interface ui, bool city = false)
        {
            if (Active) return;
            City = city;
            root = new GameObject("HarapEv").transform;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.15f,.14f,.13f);
            fogWas = (RenderSettings.fog, RenderSettings.fogMode, RenderSettings.fogColor, RenderSettings.fogStartDistance, RenderSettings.fogEndDistance);
            // Gece mahallesi: uzak binalar sise karışır.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.05f,.06f,.08f);
            RenderSettings.fogStartDistance = 30;
            RenderSettings.fogEndDistance = 95;
            Layout = HouseRoom.Build(root);
            camera = ui.Camera;
            skyWas = camera.backgroundColor;
            previousFov = camera.fieldOfView;
            camera.fieldOfView = 72;
            camera.farClipPlane = Far = 140;
            Walker = Shapes.Root(root,"Oyuncu",Layout.Spawn).gameObject.AddComponent<HouseWalker>();
            Walker.Setup(camera,Layout);
            HouseHud.Build(ui);
            tv = Layout.TvScreen.gameObject.AddComponent<HouseTv>();
            tv.Setup(Layout,camera);
            Walker.gameObject.AddComponent<HouseInteraction>().Setup(Walker,camera,Layout,tv);
            HouseVices.Setup(Layout,camera,root);
            root.gameObject.AddComponent<HouseZoom>().Setup(camera,72);
        }

        // Kariyer: oyun masası dünya merkezine kurulur (Board). Ev ve sokak, kıraathanedeki masa merkeze gelecek
        // şekilde kaydırılır; masadan kalkınca eski yerine döner. (at, yaw) ev kökünün yerel uzayındadır.
        internal static void Suspend(Vector3 at, float yaw)
        {
            var turn = Quaternion.Inverse(Quaternion.Euler(0,yaw,0));
            root.GetComponent<HouseVices>().PutAway();
            root.GetComponent<HouseVices>().enabled = false;
            HouseHud.SetPrompt("");
            HouseHud.Hide();
            Walker.Suspend(true);
            MoveWorld(turn * -at,turn);
        }

        internal static void Resume()
        {
            MoveWorld(Vector3.zero,Quaternion.identity);
            Walker.Suspend(false);
            camera.fieldOfView = 72;
            camera.farClipPlane = Far;
            root.GetComponent<HouseVices>().enabled = true;
            HouseHud.Show();
        }

        /// <summary>Motora binildi ya da inildi: yürüyen gövde durur, göz motorun kamerasına geçer.</summary>
        internal static void Mounted(bool on)
        {
            var vices = root.GetComponent<HouseVices>();
            if (on) vices.PutAway();
            vices.enabled = !on;
            HouseHud.SetPrompt("");
            HouseHud.Aim(!on);
            Walker.Suspend(on);
            if (!on) camera.fieldOfView = 72;
        }

        /// <summary>Evin sokağı görünmez olunca açık kalan televizyon da susar.</summary>
        internal static void QuietTv() { if (tv.On) tv.Toggle(); }

        // Kariyerde başka semte gidilince evin eşyaları elden bırakılır, televizyon kapanır.
        internal static void LeaveHome()
        {
            root.GetComponent<HouseVices>().PutAway();
            if (tv.On) tv.Toggle();
        }

        static void MoveWorld(Vector3 position,Quaternion rotation)
        {
            root.SetPositionAndRotation(position,rotation);
            Physics.SyncTransforms();
            // Dünya uzayındaki duman bulutları eski yerde kalmasın.
            foreach (var smoke in root.GetComponentsInChildren<ParticleSystem>())
            {
                if (!smoke.main.loop || !smoke.isPlaying) continue;
                smoke.Clear();
                smoke.Simulate(smoke.main.startLifetime.constantMax,true,true);
                smoke.Play();
            }
        }

        public static void Exit()
        {
            if (!Active) return;
            tv.Dispose();
            tv = null;
            camera.transform.SetParent(null,true);
            camera.fieldOfView = previousFov;
            camera.farClipPlane = 40;
            camera.backgroundColor = skyWas;
            (RenderSettings.fog, RenderSettings.fogMode, RenderSettings.fogColor, RenderSettings.fogStartDistance, RenderSettings.fogEndDistance) = fogWas;
            HouseHud.Clear();
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
            root = null;
            Layout = null;
            Walker = null;
            camera = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartShots()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args,"-okeyHouseShots");
            if (i < 0 || i+1 >= args.Length) return;
            var runner = new GameObject("Ev çekimleri");
            Object.DontDestroyOnLoad(runner);
            runner.AddComponent<HouseShotRunner>().StartCoroutine(Capture(args[i+1]));
        }

        static IEnumerator Capture(string folder)
        {
            Directory.CreateDirectory(folder);
            yield return new WaitForSecondsRealtime(12);
            while (Bootstrap.Current?.UI == null) yield return null;
            Bootstrap.Current.UI.EnterHouse();
            yield return new WaitForSecondsRealtime(2.5f);
            Walker.enabled = false;
            HouseHud.Hide();
            foreach (var shot in Layout.Shots)
            {
                bool plan = shot.name.EndsWith("_plani");
                Layout.CeilingRoot.gameObject.SetActive(!plan);
                if (StreetBuilder.KiraathaneTop) StreetBuilder.KiraathaneTop.gameObject.SetActive(shot.name != "kiraathane_plani");
                RenderSettings.fog = !plan;
                RenderSettings.ambientLight = shot.name == "mahalle_plani" ? new Color(.55f,.55f,.6f) : new Color(.15f,.14f,.13f);
                bool seated = shot.name == "salon_oturma";
                bool kitchen = shot.name == "mutfak";
                bool bedroom = shot.name == "yatak_odasi";
                camera.fieldOfView = shot.name == "mahalle_plani" ? 70 : plan ? 60 : seated ? 52 : bedroom ? 84 : 76;
                if (seated) Layout.Seats[0].Target.GetComponent<HouseInteractable>().Use();
                else camera.transform.SetPositionAndRotation(shot.pos,Quaternion.Euler(shot.euler));
                if (kitchen) Layout.FridgeDoor.GetComponent<HouseInteractable>().Use();
                if (bedroom) Layout.RoomDoors[0].GetComponent<HouseInteractable>().Use();
                // Let the same scaled clock as the interaction tweens finish,
                // even if the first TV frames take longer than a normal frame.
                yield return new WaitForSeconds(.6f);
                BeforeShot?.Invoke(shot.name);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,shot.name+".png"));
                Debug.Log("OKEY ev görüntüsü: " + shot.name);
                yield return null;
                yield return new WaitForEndOfFrame();
                Layout.CeilingRoot.gameObject.SetActive(true);
                if (StreetBuilder.KiraathaneTop) StreetBuilder.KiraathaneTop.gameObject.SetActive(true);
                RenderSettings.fog = true;
                if (kitchen) Layout.FridgeDoor.GetComponent<HouseInteractable>().Use();
                if (bedroom) Layout.RoomDoors[0].GetComponent<HouseInteractable>().Use();
                if (seated)
                {
                    HouseInteraction.Instance.Stand();
                    yield return new WaitForSeconds(.6f);
                }
            }
            yield return new WaitForSecondsRealtime(1);
            Application.Quit();
        }
    }

    internal sealed class HouseShotRunner : MonoBehaviour { }
}
