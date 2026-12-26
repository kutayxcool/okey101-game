using System.Collections;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Arka oda: boş ve dolu hâli, kuş bakışı, masalarda eğlencesine oyun, satın alınan evden geçiş.
    internal static partial class CareerShots
    {
        static IEnumerator BackRoomTour()
        {
            var s = CareerMode.State;
            var data = s.Data;
            var app = Bootstrap.Current;
            var ui = app.UI;
            const float X = BackRoom.X;
            data.minute = 15 * 60;
            data.money = 200000;
            Runner.MoneyChanged();
            yield return View("a0_koridor", H(1.2f, 1.62f, .9f), H(6, 1.2f, .9f));
            var door = HouseMode.Root.Find("Arka oda/Arka oda kapısı/Menteşe").GetComponent<HouseInteractable>();
            Look(H(4.9f, 1.62f, .9f), H(7, 1.2f, .9f));
            Check(door.CurrentPrompt == "Kapıyı aç", "kapı yazısı: " + door.CurrentPrompt);
            door.Use();
            yield return new WaitForSeconds(1);
            yield return Shot("a1_kapi_acik");
            // Yürüyerek girilir: eşikte takılmaz.
            var walker = HouseMode.Walker;
            var goal = HouseMode.Root.TransformPoint(H(X + 1.6f, 0, .9f));
            walker.Drive = new Vector2(goal.x, goal.z);
            for (float until = Time.time + 5; walker.Drive != null && Time.time < until;) yield return null;
            walker.Drive = null;
            var me = HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);
            Check(BackRoom.Holds(me) && Mathf.Abs(me.y) < .1f, $"odaya yürüyerek girildi {me}");
            Check(CareerRunner.InFlat && CareerRunner.AtHome && !Runner.Sky.Outside, "arka oda evin içi sayılır");
            yield return View("a2_bos", H(X + .5f, 1.62f, 1.2f), H(X + 6, .9f, -2.4f));
            yield return View("a3_bos_kose", H(X + 7.0f, 1.7f, -3.9f), H(X + .6f, .9f, 2.6f));
            yield return View("a4_tezgah", H(X + 4.4f, 1.62f, 3.6f), H(X + 7.5f, .8f, -1.2f));
            yield return View("a5_kapi_ici", H(X + 5, 1.62f, 0), H(X, 1.2f, .6f));

            // Eşya alınır.
            foreach (var (id, x, z) in new[] { (DecorShop.Pool, X + 2.5f, -2.6f), (DecorShop.HomePoker, X + 4.6f, 1f), (DecorShop.Dartboard, X + 3.0f, 2.7f), (0, X + 5.4f, -2.6f) })
            {
                var item = HomePieces.Plan.Place(id, x, z, HomePieces.BackRoom, s.Home.items);
                string no = "yer yok";
                Check(item != null && s.BuyHome(item, out no), $"alındı {DecorShop.Of(id).Name} {no}");
                if (item != null) Debug.Log($"OKEY arka oda {DecorShop.Of(id).Name} {item.x:F2} {item.z:F2} {item.yaw}");
            }
            Runner.Home.Refresh();
            yield return null;
            yield return View("b0_dolu", H(X + .5f, 1.62f, 1.2f), H(X + 6, .8f, -1.6f));
            yield return View("b1_dolu_kose", H(X + 6.6f, 1.75f, -4.0f), H(X + 1.2f, .8f, 2.0f));
            yield return View("b2_dolu_guney", H(X + .7f, 1.7f, -3.9f), H(X + 5.5f, .7f, 1.6f));
            data.minute = 21 * 60;
            yield return View("b3_gece", H(X + 6.4f, 1.7f, 3.9f), H(X + 1.5f, .7f, -2.6f));
            data.minute = 15 * 60;
            yield return View("b4_disaridan", H(8.5f, Apartman.StreetY + 1.75f, -15), H(9.6f, -2, -4));

            // Düzenleme: arka oda ayrı bir kuş bakışıdır.
            Look(H(X + 1.2f, 1.62f, .9f), H(X + 4, .8f, 0));
            yield return null;
            var e = Runner.Home.Decorate();
            Check(e, "arka odada düzenleme açıldı");
            if (e)
            {
                e.Scripted = true;
                e.SetBird(true);
                yield return new WaitForSecondsRealtime(.6f);
                yield return Shot("c0_kus_bakisi");
                e.Storey(0);
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shot("c1_ev_kati");
                e.Storey(HomePieces.BackRoom);
                e.SetBird(false);
                e.Finish();
                yield return new WaitForSecondsRealtime(.6f);
            }

            // Her masada bir oyun açılır; cep, ün ve kayıt değişmez.
            long money = data.money;
            int fame = data.fame;
            foreach (var body in Runner.Home.Decor.Bodies.ToArray())
            {
                int only = DecorShop.GameOf(body.Item.id);
                if (only < -1 || body.Item.level != HomePieces.BackRoom) continue;
                var spot = body.transform.Find("Oyun kur").GetComponent<HouseInteractable>();
                spot.Use();
                yield return new WaitForSecondsRealtime(.4f);
                string name = DecorShop.Of(body.Item.id).Name;
                yield return Shot("d_kagit_" + body.Item.id);
                ui.CloseCareerPage();
                int table = Runner.Tables.Count - 1, game = Mathf.Max(only, RoomRules.Okey);
                Runner.Sit(table, 0, game);
                yield return Seated();
                Check(CareerMode.AtTable && app.board != null, name + " masası açıldı");
                yield return new WaitForSecondsRealtime(3);
                yield return Shot("d_oyun_" + body.Item.id);
                app.Leave();
                yield return Seated();
                Check(!CareerMode.AtTable && data.money == money && data.fame == fame && data.pendingStake == 0 && body.gameObject.activeSelf, name + " bırakıldı, cep ve ün aynı");
            }

            // Satın alınan evin kapısı aynı odaya açılır, oradan eve dönülür.
            foreach (var kind in new[] { HomeKind.Small, HomeKind.Garden, HomeKind.Villa })
            {
                data.estate.homes.Add((int)kind);
                CityHome home = CityHomes.All[(int)kind];
                var gate = home.transform.Find("Arka oda");
                var at = HouseMode.Root.InverseTransformPoint(gate.position);
                var frame = home.transform.Find("Arka oda kapısı");
                var front = HouseMode.Root.InverseTransformPoint(frame.position + frame.forward * 2.1f);
                s.Stroll(RichCity.District(s.Place, at.x, at.z));
                Runner.Places.WakeAt(s.Place, new Vector3(front.x, at.y - 1.1f, front.z), 0);
                yield return new WaitForSecondsRealtime(.6f);
                yield return View("e_ev_" + kind, new Vector3(front.x, at.y + .5f, front.z), at);
                gate.GetComponent<HouseInteractable>().Use();
                yield return new WaitForSecondsRealtime(1.6f);
                me = HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);
                Check(BackRoom.Holds(me) && s.Place == CareerPlace.Home && BackRoom.Current.Away, $"{kind} evinden arka odaya geçildi {me}");
                Check(door.CurrentPrompt.StartsWith("Eve dön"), door.CurrentPrompt);
                if (kind == HomeKind.Small) yield return Shot("e_oda");
                door.Use();
                yield return new WaitForSecondsRealtime(1.6f);
                me = HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);
                Check(CityHomes.At(me) == kind && !BackRoom.Current.Away, $"{kind} evine dönüldü {me} {s.Place}");
            }
            yield return Shot("e_donus");
        }
    }
}
