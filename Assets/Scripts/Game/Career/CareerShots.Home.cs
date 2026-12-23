using System.Collections;
using System.IO;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Ev paketi. ev:0 dökük ev ve katalog, 1 döşenmiş ev, 2 hayvanlar, 3 araba, 4 katalog resimleri, 5 kullanım, 6 yürüyüş,
    // 7 haciz, 8 kare süresi.
    internal static partial class CareerShots
    {
        static void Own(params int[] goods)
        {
            CareerMode.State.Data.goods = goods.ToList();
            Runner.Home.Refresh();
        }
        static int[] Everything => Enumerable.Range(0, CareerGoods.All.Length).ToArray();
        static Vector3 H(float x, float y, float z) => new(x, y, z);

        static readonly (string name, Vector3 from, Vector3 to)[] Rooms =
        {
            ("salon", new(-.7f, 1.62f, -4.0f), new(-4.6f, .9f, -1.6f)), ("salon2", new(-5.3f, 1.62f, -.5f), new(-1.2f, .7f, -3.4f)), ("salon3", new(-1.9f, 1.62f, -.5f), new(-4.6f, .8f, -3.9f)),
            ("mutfak", new(1.7f, 1.62f, -.8f), new(5.0f, .9f, -3.6f)), ("mutfak2", new(5.2f, 1.62f, -.7f), new(2.6f, .8f, -4.0f)), ("yatak", new(-1.1f, 1.62f, 2.15f), new(-3.7f, .7f, 4.0f)),
            ("yatak2", new(-2.9f, 1.62f, 2.0f), new(-.6f, .9f, 3.8f)), ("dolap", new(-1.4f, 1.62f, 3.3f), new(-5.0f, 1.2f, 1.7f)), ("koridor", new(-5.2f, 1.62f, .9f), new(2, 1.1f, .9f)), ("telefon", new(-1.2f, 1.5f, -1.1f), new(-.45f, .75f, 0)),
        };

        static IEnumerator Interior(string prefix)
        {
            foreach (var (name, from, to) in Rooms) yield return View($"{prefix}_{name}", from, to);
        }

        static IEnumerator Evim()
        {
            var ui = Bootstrap.Current.UI;
            var s = CareerMode.State;
            var data = s.Data;
            bool Pick(int n) => picks == null || System.Array.IndexOf(picks, n) >= 0;
            data.minute = 11 * 60;
            data.money = 200000;
            if (Pick(0))
            {
                yield return Interior("a");
                for (int i = 0; i < 5; i++)
                {
                    ui.CareerCatalog(i);
                    yield return new WaitForSecondsRealtime(.3f);
                    yield return Shot($"b{i}_katalog");
                }
                ui.CloseCareerPage();
                yield return null;
                long before = s.Money;
                Runner.Deliver(CareerGoods.Walls);
                yield return new WaitForSecondsRealtime(1.1f);
                yield return Shot("c0_ustalar");
                yield return Until(() => !Runner.Busy, 8);
                Check(s.Owns(CareerGoods.Walls) && s.Money == before - 4000 && data.minute >= 13 * 60, $"duvar tamiri, para={s.Money} saat={s.Clock}");
                yield return View("c1_duvar", Rooms[0].from, Rooms[0].to);
                data.minute = CareerState.OrderUntil;
                Runner.Deliver(CareerGoods.Sofa);
                yield return null;
                Check(!s.Owns(CareerGoods.Sofa) && !Runner.Busy, "22:00'den sonra sipariş alınmaz");
                data.minute = 11 * 60;
            }
            // Eski ev: hiçbir şey alınmamışken de düzenlenir.
            if (picks != null && Pick(10)) { yield return HomeDecorating(); yield break; }
            float from = Time.realtimeSinceStartup;
            Own(Everything);
            Debug.Log($"OKEY kariyer ev kuruldu {(Time.realtimeSinceStartup - from) * 1000:F0} ms");
            yield return new WaitForSeconds(.5f);
            if (Pick(1))
            {
                yield return Interior("d");
                data.minute = 21 * 60;
                yield return Interior("e");
                data.minute = 11 * 60;
                yield return Views(("f_tv", H(-3.2f, 1.2f, -2.2f), H(-5.4f, .95f, -2.2f)), ("f_koltuk", H(-3.4f, 1.3f, -1.4f), H(-1.6f, .5f, -2.4f)), ("f_berjer", H(-2.9f, 1.4f, -2.6f), H(-4.0f, .5f, -3.8f)),
                    ("f_muzik", H(-.8f, 1.3f, -2.7f), H(.95f, .65f, -3.1f)), ("f_ocak", H(4.0f, 1.45f, -1.9f), H(5.6f, 1.2f, -2.4f)), ("f_evye", H(3.5f, 1.5f, -3.0f), H(3.6f, .95f, -4.2f)), ("f_masa", H(2.4f, 1.5f, -1.8f), H(3.6f, .6f, -3.0f)),
                    ("f_takim", H(-3.4f, 1.45f, 2.5f), H(-4.15f, 1.2f, 1.6f)), ("f_saat", H(-.85f, 1.35f, 3.2f), H(-.40f, 1.0f, 3.38f)), ("f_bas", H(-2.0f, 1.3f, 2.6f), H(-3.1f, .6f, 4.1f)), ("f_perde", H(-3.2f, 1.6f, -2.8f), H(-3.4f, 1.5f, -4.6f)),
                    ("f_telefon", H(-.7f, 1.3f, -.75f), H(-.42f, .74f, .02f)), ("f_kitaplik", H(-3.6f, 1.5f, -1.5f), H(-5.5f, .9f, -4.0f)));
            }
            if (Pick(2)) yield return PetPoses();
            if (Pick(3)) yield return CarStops();
            if (Pick(5)) yield return HomeUse();
            if (Pick(6)) yield return HomeWalk();
            if (Pick(7))
            {
                data.money = 1000;
                Own(CareerGoods.Sofa, CareerGoods.Tv, CareerGoods.Walls, CareerGoods.Cat);
                yield return View("i0_once", Rooms[0].from, Rooms[0].to);
                data.goods.Remove(CareerGoods.Sofa);
                data.goods.Remove(CareerGoods.Tv);
                Runner.Home.Refresh();
                yield return View("i1_haciz", Rooms[0].from, Rooms[0].to);
                Own(Everything);
            }
            if (Pick(8))
                foreach (var (name, pos, at) in new[] { Rooms[0], Rooms[3], Rooms[5] })
                {
                    Look(pos, at);
                    yield return new WaitForSecondsRealtime(.8f);
                    yield return FrameTime("ev " + name);
                }
            if (Pick(9)) yield return Computer();
            if (Pick(11)) yield return HomeDecorating();
            if (picks != null && Pick(4)) yield return CatalogPictures();
        }

        // Bilgisayar: masadaki hâli, büyük ekranın açılması, para yatırma, saatin akması ve kapanış.
        static IEnumerator Computer()
        {
            var data = CareerMode.State.Data;
            data.minute = 11 * 60;
            data.money = 50000;
            yield return View("p0_oda", H(1.4f, 1.62f, 1.5f), H(2.7f, .8f, 4.0f));
            yield return View("p1_masa", H(2.35f, 1.32f, 2.75f), H(2.62f, .92f, 4.1f));
            yield return View("p2_yan", H(3.75f, 1.2f, 3.35f), H(2.7f, .7f, 4.0f));
            var act = Thing("Bilgisayarı aç", H(2.6f, 1, 4));
            Check(act, "bilgisayar masada");
            if (!act) yield break;
            act.Use();
            yield return new WaitForSecondsRealtime(.8f);
            float minute = data.minute;
            Check(Runner.Pc && !Runner.Phone.IsOpen, "bilgisayar açıldı");
            yield return Shot("p3_ekran");
            CareerMode.State.FundMobile(5000);
            Check(CareerMode.State.Mobile.Balance >= 5000 && data.money == 45000, $"bankadan yatırıldı, para={data.money}");
            Runner.Pc.App.Play(3);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("p4_oyun");
            Check(data.minute > minute, "bilgisayar başında saat akar");
            Runner.Pc.App.Back();
            yield return null;
            Runner.Pc.App.Back();
            yield return null;
            Check(!Runner.Pc && !HouseHud.Paused, "bilgisayar kapandı, oyuncu ayakta");
        }

        static IEnumerator PetPoses()
        {
            HomePet cat = Runner.Home.Pet(CareerGoods.Cat), dog = Runner.Home.Pet(CareerGoods.Dog);
            foreach (var (pet, key, far, high) in new[] { (cat, "kedi", .78f, .42f), (dog, "kopek", 1.55f, .85f) })
            {
                (pet == cat ? dog : cat).Show("otur", H(4, 0, .9f), 0);
                foreach (var what in new[] { "dur", "otur", "uyku" })
                {
                    var at = H(-2.2f, 0, .9f);
                    pet.Show(what, at, 0);
                    yield return new WaitForSeconds(1.3f);
                    yield return View($"g_{key}_{what}_yan", at + H(far, high, .1f), at + H(0, high * .45f, 0));
                    yield return View($"g_{key}_{what}_on", at + H(-far * .75f, high, far * .72f > .7f ? .72f : far * .72f), at + H(0, high * .45f, .05f));
                }
                pet.Show("dur", H(HomePet.Nodes[5].x, 0, HomePet.Nodes[5].y), 90);
                Look(H(-2.4f, 1.0f, .45f), H(-3.2f, .2f, .95f));
                HouseMode.Walker.enabled = false;
                pet.Send(6);
                for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(pet == cat ? .28f : .16f); if (i > 1) yield return Shot($"g_{key}_yuru{i}"); }
                HouseMode.Walker.enabled = true;
            }
            cat.Show("uyku", H(-1.6f, Runner.Home.SofaTop, -2.2f), -90);
            yield return new WaitForSeconds(1.2f);
            yield return View("g_kedi_kanepe", H(-2.7f, 1.2f, -1.6f), H(-1.6f, .55f, -2.2f));
            int fame = CareerMode.State.Fame;
            cat.Stroke();
            dog.Stroke();
            Check(CareerMode.State.Fame == fame + 1, "hayvan sevmek günde bir kez +1 ün verir");
            yield return new WaitForSeconds(.7f);
            yield return View("g_kedi_sevildi", H(-2.7f, 1.2f, -1.6f), H(-1.6f, .55f, -2.2f));
        }

        static IEnumerator CarStops()
        {
            var stop = StreetBuilder.Offset + BusStop.Home;
            yield return View("h0_ev", stop + H(5.2f, 1.7f, 1.4f), stop + H(1.2f, .7f, -4.6f));
            yield return View("h1_ev", stop + H(3.4f, 1.7f, 2.6f), stop + H(0, 1.0f, -2.6f));
            foreach (var place in new[] { CareerPlace.Beylerbeyi, CareerPlace.RiskRich })
            {
                yield return Arrive(place);
                var car = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude).First(c => c.isTrigger && c.transform.parent && c.transform.parent.name == "Araba yeri" && c.transform.parent.parent.gameObject.scene.IsValid() && (c.transform.position - HouseMode.Walker.transform.position).magnitude < 30).transform;
                var at = HouseMode.Root.InverseTransformPoint(car.position);
                var side = HouseMode.Walker.transform.position - car.position;
                side.y = 0;
                yield return View($"h2_{place}", at + side.normalized * 4.6f + Vector3.up * 1.6f, at + Vector3.up * .6f);
                yield return View($"h3_{place}", at + Quaternion.Euler(0, 55, 0) * side.normalized * 5.5f + Vector3.up * 1.7f, at + Vector3.up * .6f);
            }
            long money = CareerMode.State.Money;
            yield return Arrive(CareerPlace.Home);
            Check(CareerMode.State.Money == money, "arabayla yol parasız");
        }

        // Bulunulan semtin tavansız, üstten planı (from–to dikdörtgeni, metre); yeni mobilya yerini seçmek için.
        static void Plan(string name, Vector3 center, float height, float cut, int width = 1600)
        {
            var o = new GameObject("Plan");
            var cam = o.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = height / 2;
            cam.nearClipPlane = 20 - cut;
            cam.farClipPlane = 24;
            o.transform.SetPositionAndRotation(HouseMode.Root.TransformPoint(center + Vector3.up * 20), Quaternion.Euler(90, 0, 0));
            int high = width * 9 / 16;
            var rt = new RenderTexture(width, high, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var was = (RenderSettings.ambientLight, RenderSettings.fog);
            RenderSettings.ambientLight = Color.white;
            RenderSettings.fog = false;
            cam.Render();
            (RenderSettings.ambientLight, RenderSettings.fog) = was;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, high, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, high), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(o);
        }

        static IEnumerator Plans()
        {
            for (int id = 0; id < CareerGoods.All.Length; id++) if (!CareerMode.State.Owns(id)) CareerMode.State.Data.goods.Add(id);
            CareerMode.State.Data.minute = 12 * 60;
            Runner.MoneyChanged();
            Runner.Sky.Snap(12 * 60);
            yield return new WaitForSeconds(1);
            if (picks == null || System.Array.IndexOf(picks, 0) >= 0) Plan("plan_ev", new Vector3(0, 0, 0), 11, 2.2f);
            if (picks == null || System.Array.IndexOf(picks, 1) >= 0)
            {
                yield return Arrive(CareerPlace.RiskRich);
                yield return new WaitForSeconds(1);
                Look(K(20, 1.62f, 8), K(20, 2, 14));
                yield return new WaitForSeconds(1);
                Plan("plan_rich", RiskRich.Offset + new Vector3(20, 0, 13), 40, 3.4f, 2400);
            }
        }

        // Bakılan yere en yakın, bu yazıyla başlayan etkileşim.
        static HouseInteractable Thing(string prompt, Vector3 near) => HouseMode.Root.GetComponentsInChildren<HouseInteractable>()
            .Where(a => a.enabled && ((a.DynamicPrompt != null ? a.DynamicPrompt() : a.Prompt) ?? "").StartsWith(prompt))
            .OrderBy(a => (HouseMode.Root.InverseTransformPoint(a.transform.position) - near).sqrMagnitude).FirstOrDefault();

        static IEnumerator HomeUse()
        {
            foreach (var (prompt, name, from, to) in new[]
            {
                ("Musluğu aç", "musluk", H(3.5f, 1.45f, -3.2f), H(3.6f, 1.0f, -4.2f)), ("Kaset tak", "kaset", H(-.6f, 1.2f, -2.9f), H(.95f, .7f, -3.1f)), ("Kaseti değiştir", "kaset2", H(-.6f, 1.2f, -2.9f), H(.95f, .7f, -3.1f)),
                ("Televizyonu", "tv", H(-3.4f, 1.1f, -2.2f), H(-5.4f, .95f, -2.2f)), ("Dolabı aç", "dolap", H(3.9f, 1.6f, -2.7f), H(5.7f, 1.9f, -2.2f)),
            })
            {
                var act = Thing(prompt, to);
                Check(act, "bulundu: " + prompt);
                if (!act) continue;
                act.Use();
                yield return new WaitForSeconds(1.3f);
                yield return View("j_" + name, from, to);
            }
            int n = 0;
            foreach (var spot in HouseMode.Root.GetComponentsInChildren<HouseInteractable>().Where(a => a.enabled && a.isActiveAndEnabled && a.Prompt is "Otur" or "Yatağa uzan" or "Koltuğa otur").ToArray())
            {
                if (HouseMode.Root.InverseTransformPoint(spot.transform.position).x < -6.2f || Mathf.Abs(HouseMode.Root.InverseTransformPoint(spot.transform.position).z) > 5) continue;
                spot.Use();
                yield return new WaitForSeconds(.9f);
                yield return Shot($"k{n++}_{spot.Prompt.Split(' ')[0]}");
                HouseInteraction.Instance.Stand();
                yield return new WaitForSeconds(.7f);
            }
            Check(n >= 5, $"oturma ve yatma yeri: {n}");
        }

        // Döşenmiş evde odadan odaya yürünür; hiçbir eşya geçidi kapatmaz.
        static IEnumerator HomeWalk()
        {
            var walker = HouseMode.Walker;
            foreach (var door in HouseMode.Layout.RoomDoors.Take(4)) if (door.TryGetComponent(out HouseInteractable open) && (open.DynamicPrompt?.Invoke() ?? open.Prompt).Contains("aç")) open.Use();
            yield return new WaitForSeconds(.8f);
            walker.TeleportView(H(-4.6f, 1.62f, .9f), H(0, 90, 0));
            yield return null;
            foreach (var (name, x, z) in new[]
            {
                ("hol", -1.95f, .9f), ("salon kapısı", -1.95f, -.45f), ("salon", -.4f, -.7f), ("müzik seti", -.35f, -2.6f), ("salonun dibi", -.45f, -3.7f), ("dönüş", -.4f, -.7f),
                ("televizyon", -3.3f, -.7f), ("berjer önü", -3.5f, -2.0f), ("dönüş", -3.3f, -.7f), ("dönüş", -1.95f, -.45f), ("hol", -1.95f, .9f), ("mutfak kapısı", 4.05f, .9f), ("mutfak", 4.05f, -.6f), ("ocak", 4.75f, -1.7f), ("masa", 2.0f, -1.6f),
            })
            {
                float start = Time.time;
                walker.Drive = new Vector2(x, z);
                while (walker.Drive != null && Time.time < start + 6) yield return null;
                bool there = walker.Drive == null;
                walker.Drive = null;
                Check(there, $"ev yürüyüşü: {name} {HouseMode.Root.InverseTransformPoint(walker.transform.position):F2}");
            }
        }

        // Katalogdaki küçük resimler, bitmiş evin içinden çekilir.
        static IEnumerator CatalogPictures()
        {
            Directory.CreateDirectory(Path.Combine(folder, "katalog"));
            var data = CareerMode.State.Data;
            data.minute = 12 * 60;
            HomePet cat = Runner.Home.Pet(CareerGoods.Cat), dog = Runner.Home.Pet(CareerGoods.Dog);
            HouseMode.Walker.TeleportView(H(4, 1.62f, .9f), Vector3.zero);
            HouseMode.Walker.enabled = false;
            Runner.Sky.Snap(data.minute);
            var car = StreetBuilder.Offset + BusStop.Home + H(1.9f, 0, -5.4f);
            var shots = new (int id, Vector3 from, Vector3 to, float fov)[]
            {
                (CareerGoods.Glass, H(-3.3f, 1.5f, -2.6f), H(-3.3f, 1.55f, -4.6f), 50), (CareerGoods.Walls, H(-1.2f, 1.6f, -3.6f), H(-4.8f, 1.9f, -.2f), 56), (CareerGoods.Plumbing, H(3.25f, 1.35f, -3.5f), H(3.6f, 1.08f, -4.3f), 42),
                (CareerGoods.Wiring, H(-3.2f, 1.2f, -.7f), H(-2.6f, 2.45f, -2.2f), 46), (CareerGoods.Sofa, H(-3.9f, 1.35f, -1.1f), H(-1.7f, .45f, -2.35f), 48), (CareerGoods.Bed, H(-1.3f, 1.55f, 2.0f), H(-3.1f, .5f, 3.7f), 52),
                (CareerGoods.Kitchen, H(2.3f, 1.6f, -1.3f), H(5.0f, 1.05f, -3.4f), 58), (CareerGoods.Rug, H(-.6f, 1.9f, -.6f), H(-3.3f, 0, -2.4f), 50), (CareerGoods.Tv, H(-3.7f, 1.05f, -1.7f), H(-5.5f, .75f, -2.2f), 46), (CareerGoods.Stereo, H(-1.0f, 1.15f, -2.6f), H(.9f, .6f, -3.1f), 50),
                (CareerGoods.Suit, H(-3.6f, 1.4f, 3.1f), H(-4.15f, 1.25f, 1.6f), 40), (CareerGoods.Watch, H(-.72f, 1.24f, 3.26f), H(-.40f, 1.06f, 3.36f), 34), (CareerGoods.Car, car + H(4.2f, 1.7f, 2.6f), car + H(0, .65f, 0), 46),
                (CareerGoods.Cat, H(-1.62f, .52f, 1.42f), H(-2.2f, .27f, .9f), 42), (CareerGoods.Dog, H(-1.18f, 1.05f, 1.42f), H(-2.22f, .60f, .9f), 50),
                (CareerGoods.Computer, H(2.25f, 1.42f, 2.95f), H(2.62f, .93f, 4.05f), 50),
            };
            var tv = Thing("Televizyonu aç", H(-5.5f, 1, -2.2f));
            if (tv) tv.Use();
            var rt = new RenderTexture(568, 368, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            foreach (var (id, from, to, fov) in shots)
            {
                if (picks.Length > 1 && System.Array.IndexOf(picks, 100 + id) < 0) continue;
                cat.Show(id == CareerGoods.Cat ? "otur" : "uyku", id == CareerGoods.Cat ? H(-2.2f, 0, .9f) : H(3.4f, 0, -1.0f), 48);
                dog.Show("otur", id == CareerGoods.Dog ? H(-2.2f, 0, .9f) : H(4.05f, 0, -.55f), 52);
                yield return new WaitForSeconds(1.2f);
                var eye = HouseMode.Eye;
                float was = eye.fieldOfView;
                HouseMode.Walker.TeleportView(from, Quaternion.LookRotation(to - from).eulerAngles);
                eye.fieldOfView = fov;
                eye.transform.SetPositionAndRotation(HouseMode.Root.TransformPoint(from), HouseMode.Root.rotation * Quaternion.LookRotation(to - from));
                yield return null;
                eye.transform.SetPositionAndRotation(HouseMode.Root.TransformPoint(from), HouseMode.Root.rotation * Quaternion.LookRotation(to - from));
                eye.fieldOfView = fov;
                var target = eye.targetTexture;
                eye.targetTexture = rt;
                eye.Render();
                eye.targetTexture = target;
                eye.fieldOfView = was;
                RenderTexture.active = rt;
                var tex = new Texture2D(568, 368, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 568, 368), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, "katalog", $"{id:00}.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }
            HouseMode.Walker.enabled = true;
        }
    }
}
