using System.Collections;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Sahil kordonu, sokak hayvanları, yayalar ve dürbün (-okeyCareerPart sehir:19).
    internal static partial class CareerShots
    {
        static IEnumerator QuayTour()
        {
            var s = CareerMode.State;
            var ui = Bootstrap.Current.UI;
            s.Data.money = 60000;
            s.Data.minute = 14 * 60;
            s.Data.fame = 45;
            Fed();
            Vector3 K(float x, float y, float z) => CityQuay.There(x, y, z);
            foreach (var (name, at, look) in new[]
            {
                ("a01_harfler", K(-30, 1.7f, 105.4f), K(-30, 1.6f, 114)), ("a02_harfler_yan", K(-37, 1.8f, 107), K(-27, 1.2f, 114)), ("a03_simitci", K(5.6f, 1.75f, 103.6f), K(8.6f, 1.1f, 107)), ("a04_tekne", K(11.4f, 1.75f, 104.6f), K(14.4f, 1, 110)),
                ("a05_midyeci", K(18.2f, 1.75f, 104), K(20.8f, 1, 107)), ("a06_kordon", K(4.4f, 1.8f, 105.2f), K(40, 1.4f, 106.6f)), ("a07_dondurmaci", K(82.6f, 1.75f, 103.6f), K(85.8f, 1.2f, 107)), ("a08_kedi_evi", K(107.8f, 1.7f, 105), K(105, .5f, 108)),
                ("a09_cay", K(110.4f, 1.75f, 107.4f), K(117.6f, .9f, 105.4f)), ("a10_cay_ic", K(120.6f, 1.75f, 107.6f), K(114, .9f, 104.4f)), ("a11_ucurtmaci", K(122.6f, 1.75f, 104.6f), K(126, 1.7f, 107)), ("a12_ucurtma", K(120, 1.75f, 101), K(127.6f, 9, 114)),
                ("a13_marti", K(26.4f, 1.75f, 106.4f), K(24, 1.5f, 109)), ("a14_dogu", K(128, 1.8f, 104.6f), K(90, 1.6f, 107)), ("z1_ust", K(-46, 22, 92), K(-18, 0, 112)), ("z2_ust", K(96, 20, 88), K(116, 0, 108)), ("z3_ust", K(2, 16, 94), K(16, 0, 108))
            }) yield return Street(name, at, look);

            foreach (var (name, eye, face) in new[]
            {
                ("Simitçi Hasan", K(8.4f, 1.75f, 105.9f), K(8.4f, 1.3f, 108)), ("Reis İdris", K(14, 1.75f, 107.9f), K(14, 1.2f, 110.4f)), ("Midyeci Cabbar", K(20.6f, 1.75f, 105.9f), K(20.6f, 1.3f, 108)),
                ("Dondurmacı Ferit", K(85.5f, 1.75f, 105.5f), K(85.5f, 1.3f, 107.8f)), ("Çaycı Nazlı", K(114.65f, 1.75f, 106.1f), K(114.65f, 1.3f, 104.3f))
            })
            {
                yield return Stand(eye, face, .5f);
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.name == name, $"{name} bakılıyor: {(act ? act.name : "yok")}");
                string tag = name.Split(' ')[1].ToLowerInvariant();
                yield return Shot("e_" + tag);
                if (!act || act.name != name) continue;
                act.Use();
                yield return new WaitForSecondsRealtime(.5f);
                yield return Shot("f_" + tag);
                ui.CloseCareerPage();
                yield return null;
            }

            // Dürbün: yaklaşır, bırakınca eski görüş döner.
            foreach (var (name, at, look) in new[] { ("g1_durbun", K(-30.05f, 1.75f, 116.6f), K(-30.05f, 1.5f, 118)), ("g2_durbun_kule", CityHill.There(CityHill.TowerX + 1.7f, CityHill.Top + CityHill.Deck + 1.85f, CityHill.TowerZ + 1.9f), CityHill.There(CityHill.TowerX + 1.7f, CityHill.Top + CityHill.Deck + 1.6f, CityHill.TowerZ + 3)) })
            {
                yield return Stand(at, look, .6f);
                float was = HouseMode.Eye.fieldOfView;
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.name == "Dürbün bakışı", $"{name} dürbüne bakılıyor: {(act ? act.name : "yok")}");
                yield return Shot(name + "_once");
                var eye = HouseMode.Walker.transform.eulerAngles;
                CityScope.Look();
                HouseMode.Walker.TeleportView(at, new Vector3(name == "g1_durbun" ? 1.5f : 3.2f, eye.y, 0));
                yield return new WaitForSeconds(1);
                Check(CityScope.Looking && HouseMode.Eye.fieldOfView < 16, $"{name} yaklaştı {HouseMode.Eye.fieldOfView:F0}");
                yield return Shot(name);
                CityScope.Close();
                yield return null;
                Check(!CityScope.Looking && Mathf.Abs(HouseMode.Eye.fieldOfView - was) < .1f, $"{name} bırakıldı");
            }

            // Hayvanlar: her birinin yanına gidilir, biri beslenir.
            for (int i = 0; i < CityPets.List.Length; i++)
            {
                var p = CityPets.List[i];
                yield return Stand(new Vector3(p.x + .3f, Apartman.StreetY + p.y + 1.65f, p.z - 1.4f), new Vector3(p.x, Apartman.StreetY + p.y + .3f, p.z), .7f);
                var pet = CityPets.Current.All[i];
                var at = pet.transform.localPosition;
                Check(pet.Awake && Mathf.Abs(at.y - p.y) < .12f, $"{p.name} yerinde {at.y:F2} / {p.y:F2}");
                Check(Physics.Raycast(HouseMode.Root.TransformPoint(new Vector3(p.x, Apartman.StreetY + p.y + .7f, p.z)), Vector3.down, out var hit, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(HouseMode.Root.InverseTransformPoint(hit.point).y - Apartman.StreetY - p.y) < .08f, $"{p.name} yere basıyor {(hit.collider ? HouseMode.Root.InverseTransformPoint(hit.point).y - Apartman.StreetY : -9):F2}");
                yield return Shot($"h{i:00}_{(p.dog ? "kopek" : "kedi")}");
            }
            s.BuyDish(Okey.Core.Career.Dishes.Simit, pack: true);
            var one = CityPets.Current.All[8];
            yield return Stand(new Vector3(CityPets.List[8].x + 1.4f, Apartman.StreetY + 1.77f, CityPets.List[8].z), new Vector3(CityPets.List[8].x, Apartman.StreetY + .5f, CityPets.List[8].z), .6f);
            int fame = s.Data.fame;
            one.Touch();
            Check(s.PetFriend(8) && s.Data.fame == fame + 1 && s.BagCount(Okey.Core.Career.Dishes.Simit) == 0, "köpek beslendi, +1 ün");
            yield return new WaitForSeconds(.8f);
            yield return Shot("i_beslendi");

            // Yayalar: birkaç yerde beklenir, sayılır, bastıkları yer denetlenir.
            int most = 0, stuck = 0, seen = 0;
            foreach (var (name, at, look) in new[]
            {
                ("j1_bizim", new Vector3(RichCity.Home + 4.8f, Apartman.StreetY + 1.75f, -70), new Vector3(RichCity.Home + 4.8f, Apartman.StreetY + 1.4f, -110)), ("j2_yokus", CityHill.There(1, CityHill.Ledge + 1.8f, -30), CityHill.There(0, CityHill.Top + 1, -12)),
                ("j3_cicek", new Vector3(-60, Apartman.StreetY + 1.75f, -44.4f), new Vector3(-100, Apartman.StreetY + 1.4f, -44.4f)), ("j4_dogu", new Vector3(RichCity.East - 4.8f, Apartman.StreetY + 1.75f, 10), new Vector3(RichCity.East - 4.8f, Apartman.StreetY + 1.4f, 50)),
                ("j5_kordon", K(104, 1.8f, 104.4f), K(70, 1.4f, 105))
            })
            {
                yield return Stand(at, look, .2f);
                Time.timeScale = 4;
                yield return new WaitForSeconds(26);
                Time.timeScale = 1;
                yield return null;
                most = Mathf.Max(most, CityCrowd.Current.Count);
                foreach (var f in CityCrowd.Current.Folks)
                {
                    seen++;
                    var p = f.Frame.position;
                    if (Physics.CheckCapsule(p + Vector3.up * .6f, p + Vector3.up * 1.45f, .16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { stuck++; Debug.Log($"OKEY yaya sıkışık {name} {HouseMode.Root.InverseTransformPoint(p)}"); }
                    if (!Physics.Raycast(p + Vector3.up * .5f, Vector3.down, .85f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { stuck++; Debug.Log($"OKEY yaya havada {name} {HouseMode.Root.InverseTransformPoint(p)}"); }
                }
                Debug.Log($"OKEY yaya {name}: {CityCrowd.Current.Count}");
                yield return Shot(name);
            }
            Check(most >= 4 && stuck * 8 <= seen, $"yayalar yürüyor: en çok {most}, sıkışan {stuck} / {seen}");
            // Selam: en yakın yayanın önüne geçilir.
            yield return Stand(new Vector3(RichCity.Home + 4.8f, Apartman.StreetY + 1.75f, -70), new Vector3(RichCity.Home + 4.8f, Apartman.StreetY + 1.4f, -110), .2f);
            yield return new WaitForSeconds(6);
            var folk = CityCrowd.Current.Folks.OrderBy(f => (f.Frame.position - HouseMode.Eye.transform.position).sqrMagnitude).FirstOrDefault();
            if (folk != null)
            {
                var p = HouseMode.Root.InverseTransformPoint(folk.Frame.position);
                var ahead = HouseMode.Root.InverseTransformDirection(folk.Frame.forward);
                yield return Stand(p + ahead * 1.5f + Vector3.up * 1.63f, p + Vector3.up * 1.4f, .15f);
                var act = HouseInteraction.Instance.Aimed();
                Check(act && act.GetComponent<Greeting>(), $"yayaya bakılıyor: {(act ? act.name : "yok")}");
                if (act && act.GetComponent<Greeting>()) act.Use();
                yield return new WaitForSeconds(.8f);
                yield return Shot("k_selam");
                Check(s.Greeted == 1, "selam sayıldı");
            }
            s.Data.minute = 21.5f * 60;
            yield return new WaitForSecondsRealtime(.8f);
            foreach (var (name, at, look) in new[] { ("n1_kordon_gece", K(4.4f, 1.8f, 105.2f), K(40, 1.4f, 106.6f)), ("n2_harfler_gece", K(-30, 1.7f, 105.4f), K(-30, 1.6f, 114)), ("n3_cay_gece", K(110.4f, 1.75f, 107.4f), K(117.6f, .9f, 105.4f)) }) yield return Street(name, at, look);
        }
    }
}
