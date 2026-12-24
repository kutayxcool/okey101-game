using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Hikâye, komşular, işçilerin derdi ve yorumlar. hikaye:0 kapıdakiler, 1 hikâyenin ilk yarısı, 2 fener ve son masa, 3 telefon sayfaları.
    // resim: hikâyenin defterdeki resimleri için yüzü boş kareler (Tools/Hikaye/boya.py boyar).
    internal static partial class CareerShots
    {
        static TalkBox Box => Object.FindFirstObjectByType<TalkBox>();
        static Vector3 InKiraathane(float x, float y, float z) =>
            HouseMode.Root.TransformPoint(StreetBuilder.Offset + Kiraathane.Place(new Vector3(x, y, z)));

        static IEnumerator Say(int pick, string shot = null)
        {
            yield return Until(() => Box, 4);
            Check(Box, "konuşma açıldı" + (shot == null ? "" : ": " + shot));
            if (!Box) yield break;
            yield return new WaitForSecondsRealtime(1.15f);
            Box.Rush();
            yield return new WaitForSecondsRealtime(.1f);
            if (shot != null) yield return Shot(shot);
            if (pick >= 0) Box.Pick(pick);
            yield return null;
            yield return null;
        }

        static IEnumerator LifeTour()
        {
            var ui = Bootstrap.Current.UI;
            var s = CareerMode.State;
            var data = s.Data;
            bool Pick(int n) => picks == null || System.Array.IndexOf(picks, n) >= 0;
            WaitForSecondsRealtime Rest(float t = .4f) => new(t);
            data.day = 4;
            data.money = 60000;
            data.minute = 19 * 60;
            s.SeedLife(4);
            if (Pick(0))
            {
                var door = Runner.Door;
                int shotNo = 0;
                foreach (var (who, kind, pick) in new[] { (0, Knock.Treat, 0), (1, Knock.Dues, 0), (2, Knock.Loan, 0), (3, Knock.Help, 1), (2, Knock.Repay, 0), (0, Knock.News, 0) })
                {
                    Look(H(-3.4f, 1.62f, .2f), H(-6, 1.3f, .9f));
                    var d = s.Door;
                    d.planned = data.day;
                    (d.who, d.kind, d.amount, d.line, d.knockAt, d.ringing) = (who, (int)kind, kind == Knock.Loan ? 1500 : kind == Knock.Repay ? 1800 : kind == Knock.Dues ? 400 : 0, shotNo, data.minute, false);
                    if (kind == Knock.Repay) d.lent[who] = 1500;
                    yield return Until(() => door.Waiting, 3);
                    Check(door.Waiting, $"kapı çaldı: {Neighbours.All[who].Name}, {kind}");
                    yield return Rest(.3f);
                    if (shotNo == 0) { Look(H(-4.5f, 1.62f, .95f), H(-6, 1.2f, .92f)); yield return Rest(.3f); Check(Prompted().Contains("Kapı çalıyor"), "kapı yazısı: " + Prompted()); yield return Shot("k0_caliyor"); }
                    foreach (var act in HouseMode.Root.GetComponentsInChildren<HouseInteractable>()) if (act.CurrentPrompt == "Kapı çalıyor, aç") { act.Use(); break; }
                    int favour = s.Favour(who);
                    yield return Say(pick, $"k{shotNo + 1}_{who}_{kind}");
                    yield return Say(0, shotNo == 0 ? "k1_cevap" : null);
                    yield return Rest(.9f);
                    Check(!s.Ringing && !door.Waiting, $"gitti, hatır {favour} → {s.Favour(who)}, para {s.Money}");
                    shotNo++;
                }
                // Açılmayan kapı.
                s.Door.planned = data.day;
                (s.Door.knockAt, s.Door.ringing) = (data.minute, false);
                yield return Until(() => door.Waiting, 3);
                data.minute += CareerState.KnockWait + 1;
                yield return Until(() => !door.Waiting, 3);
                Check(!door.Waiting && !s.Ringing, "açılmayan kapıdan gidildi");
                s.Door.favour = new[] { 7, 4, 5, 2 };
                ui.CareerBook(3);
                yield return Rest();
                yield return Shot("k9_defter");
                ui.CloseCareerPage();
            }
            if (Pick(1))
            {
                data.minute = 11 * 60;
                data.questsDone = 1;
                Runner.Story.Refresh();
                Look(InKiraathane(4.6f, 1.62f, 2.4f), InKiraathane(6.05f, 1.5f, 2.55f));
                yield return Rest(1);
                HouseMode.Layout.TeaMan.Attend(3);
                Look(InKiraathane(4.6f, 1.62f, 2.4f), HouseMode.Layout.TeaMan.transform.position + Vector3.up * 1.4f);
                yield return Rest();
                Check(Prompted().Contains("anlatacak"), "Cemal yazısı: " + Prompted());
                Runner.Story.Cemal(HouseMode.Layout.TeaMan);
                yield return Say(0, "h1_cemal");
                yield return Say(0, "h1_cemal2");
                Check(s.StoryWaits(StoryStep.AskHamdi), "birinci bölüm verildi");
                ui.CareerBook(3);
                yield return Rest();
                yield return Shot("h1_defter");
                ui.CloseCareerPage();
                yield return Arrive(CareerPlace.Beylerbeyi);
                Look(Beylerbeyi.Keeper.transform.position + Beylerbeyi.Keeper.transform.forward * 1.5f + Vector3.up * 1.62f, Beylerbeyi.Keeper.transform.position + Vector3.up * 1.5f);
                yield return Rest();
                Runner.TalkToKeeper(Beylerbeyi.Keeper);
                yield return Say(0, "h1_hamdi");
                Check(s.StoryReady, "Hamdi konuştu");
                s.CloseStory(out _, out _);
                data.day++;
                s.TakeStory();
                s.MeetRegular(0, 500, true, false);
                yield return Say(0, "h2_hoca");
                s.CloseStory(out _, out _);
                data.day++;
                s.TakeStory();
                data.minute = 14 * 60;
                yield return Arrive(CareerPlace.Meydan);
                var hollow = Runner.Places.Scene.Root.Find("Kovuk");
                yield return View("h3_kovuk_uzak", hollow.position + hollow.forward * 3.4f + Vector3.up * .28f, hollow.position);
                Look(hollow.position + hollow.forward * 1.15f + Vector3.up * .28f, hollow.position);
                yield return Rest();
                Check(Prompted().Contains("kovuğa"), "kovuk yazısı: " + Prompted());
                yield return View("h3_kovuk", hollow.position + hollow.forward * 1.15f + Vector3.up * .28f, hollow.position);
                hollow.GetComponentInChildren<HouseInteractable>().Use();
                yield return Say(0, "h3_kutu");
                yield return Rest();
                yield return Shot("h3_mektup");
                ui.CloseCareerPage();
                s.StoryHit(StoryStep.OpenHollow);
                data.minute = 11 * 60;
                yield return Arrive(CareerPlace.Home);
                Look(InKiraathane(4.6f, 1.62f, 2.4f), InKiraathane(6.05f, 1.5f, 2.55f));
                Runner.Story.Cemal(HouseMode.Layout.TeaMan);
                yield return Say(0, "h3_cemal");
                yield return Rest();
                yield return Shot("h3_kart");
                ui.CloseCareerPage();
            }
            if (Pick(2))
            {
                data.questsDone = 1;
                s.Story.chapter = 3;
                s.Story.step = 1;
                data.minute = 20.5f * 60;
                yield return Arrive(CareerPlace.Fener);
                Runner.Story.Refresh();
                Check(s.HalitThere, "Halit rıhtımda");
                Vector3 F(float x, float y, float z) => HouseMode.Root.TransformPoint(Fener.Offset + new Vector3(x, y, z));
                yield return View("h4_uzak", F(-12.4f, 1.7f, Fener.Quay - 4.4f), F(-17.6f, 1.2f, Fener.Quay));
                yield return View("h4_yan", F(-14.3f, 1.62f, Fener.Quay - 1.9f), F(-17, 1.2f, Fener.Quay - .5f));
                Look(F(-15.6f, 1.62f, Fener.Quay - 1.4f), F(-17, 1.5f, Fener.Quay - .8f));
                yield return Rest(1);
                Check(Prompted().Contains("Olta"), "Halit yazısı: " + Prompted());
                foreach (var act in Runner.Places.Scene.Root.GetComponentsInChildren<HouseInteractable>()) if (act.CurrentPrompt.StartsWith("Olta atan")) { act.Use(); break; }
                yield return Say(0, "h4_halit");
                yield return Say(0, "h4_secim");
                yield return Say(0, "h4_soz");
                Check(Runner.Places.Scene.Root.Find("Fenerdeki adam").gameObject.activeSelf, "Halit sözü bitene kadar yerinde");
                yield return Until(() => !Runner.Busy, 8);
                Check(s.StoryReady && s.Story.paid && !s.HalitThere, $"Halit geliyor, para {s.Money}");
                yield return View("h4_bos", F(-14.3f, 1.62f, Fener.Quay - 1.9f), F(-17, 1.2f, Fener.Quay - .5f));
                s.CloseStory(out _, out _);
                data.day++;
                data.minute = 15 * 60;
                s.TakeStory();
                yield return Arrive(CareerPlace.Home);
                Runner.Story.Refresh();
                yield return View("h5_masa", InKiraathane(-3.4f, 1.62f, 1.2f), InKiraathane(-5.5f, .95f, 2.6f));
                yield return View("h5_masa2", InKiraathane(-4.1f, 1.5f, 3.9f), InKiraathane(-5.7f, .95f, 2.5f));
                s.StoryHit(StoryStep.LastHand);
                Look(InKiraathane(4.6f, 1.62f, 2.4f), InKiraathane(6.05f, 1.5f, 2.55f));
                Runner.Story.Cemal(HouseMode.Layout.TeaMan);
                yield return Say(0, "h5_cemal");
                yield return Rest();
                yield return Shot("h5_kart");
                ui.CareerBook(3);
                yield return Rest();
                yield return Shot("h5_defter");
                ui.CloseCareerPage();
                Check(s.StoryDone, $"hikâye bitti, para {s.Money}, ün {s.Fame}");
                yield return Rest(1);
                yield return View("h5_vitrin", H(-.6f, 1.66f, -2.6f), H(-.42f, 1.78f, -4.3f));
                yield return View("h5_foto", H(-.5f, 1.95f, -3.5f), H(-.42f, 2.05f, -4.3f));
            }
            if (Pick(3))
            {
                data.money = 900000;
                data.phone.model = PhoneShop.Models.Length - 1;
                var v = s.BuyVenue(VenueKind.Kiraathane, 0, 0, out var why);
                Check(v != null, "dükkân " + why);
                if (v == null) yield break;
                v.SeedGossip(9);
                yield return Runner.Phone.LifeParade(Shot, v);
            }
        }

        // ---------- Defterdeki resimler ----------

        static IEnumerator StoryPictures()
        {
            var s = CareerMode.State;
            var data = s.Data;
            bool Pick(int n) => picks == null || System.Array.IndexOf(picks, n) >= 0;
            data.questsDone = 1;
            data.day = 3;
            var extras = new List<GameObject>();
            CemalBody dayi = null;
            IEnumerator Clean(string name, Vector3 from, Vector3 to, float fov = 46)
            {
                var eye = HouseMode.Eye;
                Look(from, to);
                HouseMode.Walker.enabled = false;
                var zoom = Object.FindFirstObjectByType<HouseZoom>();
                if (zoom) zoom.enabled = false;
                float was = eye.fieldOfView;
                eye.fieldOfView = fov;
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                Runner.Sky.Snap(data.minute);
                for (float t = 0; t < .9f; t += Time.unscaledDeltaTime) { dayi?.Idle(Time.deltaTime); yield return null; }
                yield return Shot(name);
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = true;
                eye.fieldOfView = was;
                if (zoom) zoom.enabled = true;
                HouseMode.Walker.enabled = true;
            }
            Bystander Person(Transform root, Vector3 at, float yaw, int style, int outfit, int hands = 0)
            {
                var b = PlaceKit.Stand(root, "Poz", at, yaw, style, outfit, hands);
                StreetBuilder.SetLayer(b.transform, StreetBuilder.Outside);
                extras.Add(b.gameObject);
                return b;
            }
            if (Pick(1))
            {
                // Üç ortağın gençliği, çınarın altında; kahvehane daha açık.
                data.minute = 15 * 60;
                data.money = 3500000;
                data.phone.model = PhoneShop.Models.Length - 1;
                s.BuyVenue(VenueKind.Kahvehane, 0, 0, out _);
                yield return Arrive(CareerPlace.Meydan);
                var root = Runner.Places.Scene.Root;
                dayi = new CemalBody(root, new Vector3(-10.4f, 0, 16.4f), -8, 1);
                StreetBuilder.SetLayer(dayi.Frame, StreetBuilder.Outside);
                extras.Add(dayi.Frame.gameObject);
                Person(root, new(-11.25f, 0, 16.3f), 0, 2, 7);
                var young = Person(root, new(-12.1f, 0, 16.4f), 8, 1, 1);
                foreach (var skin in young.GetComponentsInChildren<Renderer>())
                {
                    var mats = skin.materials;
                    foreach (var m in mats) if (m.name.Contains("_Hair")) m.SetColor("_BaseColor", new Color(.12f, .08f, .06f));
                    skin.materials = mats;
                }
                Vector3 M(float x, float y, float z) => root.TransformPoint(new Vector3(x, y, z));
                yield return Clean("foto", M(-11.25f, 1.45f, 19.6f), M(-11.25f, 1.18f, 16.4f), 44);
                yield return Clean("foto2", M(-11.25f, 1.5f, 20.6f), M(-11.25f, 1.45f, 16.4f), 50);
                dayi = null;
                s.Story.chapter = 2;
                s.Story.step = 1;
                Runner.Story.Refresh();
                var hollow = root.Find("Kovuk");
                yield return Clean("h3", hollow.TransformPoint(new Vector3(.62f, .22f, 1.15f)), hollow.TransformPoint(new Vector3(0, -.02f, 0)), 46);
                yield return Clean("h3b", hollow.TransformPoint(new Vector3(-1.3f, .3f, 2.7f)), hollow.TransformPoint(new Vector3(0, .1f, 0)), 50);
            }
            if (Pick(2))
            {
                yield return Arrive(CareerPlace.Beylerbeyi);
                data.minute = 18 * 60;
                var table = Runner.Tables[TableOf(CareerRegulars.Hoca)];
                var at = table.Spot.position;
                for (int i = 0; i < 6; i++)
                {
                    var q = Quaternion.Euler(0, i * 60, 0) * Vector3.forward;
                    yield return Clean("h2_" + i, new Vector3(at.x, HouseMode.Root.position.y + 1.45f, at.z) + q * 1.9f, new Vector3(at.x, HouseMode.Root.position.y + 1.0f, at.z), 50);
                }
            }
            if (Pick(4))
            {
                s.Story.chapter = 3;
                s.Story.step = 1;
                data.minute = 19.4f * 60;
                yield return Arrive(CareerPlace.Fener);
                Runner.Story.Refresh();
                Vector3 F(float x, float y, float z) => HouseMode.Root.TransformPoint(Fener.Offset + new Vector3(x, y, z));
                yield return Clean("h4", F(-13.6f, 1.5f, Fener.Quay - 2.6f), F(-18.4f, 1.7f, Fener.Quay + .8f), 52);
                yield return Clean("h4b", F(-12.2f, 1.35f, Fener.Quay - 1.5f), F(-19f, 2.2f, Fener.Quay + 2.6f), 48);
                yield return Clean("h4c", F(-15.6f, 1.5f, Fener.Quay - 3.6f), F(-18.6f, 2.0f, Fener.Quay + 2), 56);
            }
            if (Pick(5))
            {
                if (s.Place != CareerPlace.Home) yield return Arrive(CareerPlace.Home);
                s.Story.chapter = 4;
                s.Story.step = 1;
                data.minute = 16 * 60;
                Runner.Story.Refresh();
                var live = HouseMode.Layout.TeaMan.transform.parent;
                dayi = new CemalBody(live, new Vector3(-6.75f, 0, 3.55f), 140, 1);
                extras.Add(dayi.Frame.gameObject);
                yield return Clean("h5", InKiraathane(-3.7f, 1.5f, 1.1f), InKiraathane(-5.75f, 1.05f, 2.9f), 52);
                yield return Clean("h5b", InKiraathane(-4.4f, 1.5f, .7f), InKiraathane(-5.7f, 1.0f, 2.9f), 56);
                yield return Clean("h5c", InKiraathane(-5.6f, 1.5f, .35f), InKiraathane(-5.7f, 1.05f, 2.9f), 56);
                yield return Clean("h5d", InKiraathane(-7.1f, 1.5f, .8f), InKiraathane(-5.6f, 1.05f, 2.8f), 56);
                dayi.Frame.localPosition = new Vector3(5.55f, 0, 2.35f);
                dayi.Frame.localRotation = Quaternion.Euler(0, 245, 0);
                yield return Clean("h1", InKiraathane(4.35f, 1.55f, 1.75f), InKiraathane(5.9f, 1.36f, 2.5f), 48);
            }
            foreach (var g in extras) if (g) Object.Destroy(g);
        }
    }
}
