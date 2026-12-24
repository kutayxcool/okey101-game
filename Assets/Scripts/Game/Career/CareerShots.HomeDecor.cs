using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Evin düzenlenmesi: eşya taşıma, süs alma, yüzey değiştirme, taşınan koltuğa oturma.
    internal static partial class CareerShots
    {
        static DecorBody HomeBody(int piece) => Runner.Home.Decor.Bodies.Find(b => b.Item.id == HomePieces.First + piece);
        static Ray Down(float x, float z) => new(HouseMode.Root.TransformPoint(new(x, 8, z)), Vector3.down);

        // Koltuklar televizyona bakar: eşya oyun içinde alınınca da, kayıtla birlikte yüklenince de, televizyon taşınmışken de.
        static IEnumerator Seats()
        {
            var ui = Bootstrap.Current.UI;
            for (int turn = 0; turn < 4; turn++)
            {
                var s = CareerMode.State;
                if (turn == 1) { s.Data.goods.Add(CareerGoods.Sofa); Runner.Home.Refresh(); yield return null; }
                if (turn > 1)
                {
                    if (turn == 2) s.Data.goods.Add(CareerGoods.Tv);
                    else (HomeBody(HomePieces.Tv).Item.x, HomeBody(HomePieces.Tv).Item.z) = (-5.6f, -1.5f);
                    CareerMode.Kept = JsonUtility.ToJson(s.Data);
                    ui.LeaveHouse();
                    yield return new WaitForSecondsRealtime(1.2f);
                    ui.EnterCareer(false);
                    while (!Runner.Places.Ready) yield return null;
                    yield return new WaitForSecondsRealtime(1.5f);
                    ui.CloseCareerPage();
                    yield return null;
                }
                int n = 0;
                foreach (var spot in HouseMode.Root.GetComponentsInChildren<HouseInteractable>())
                {
                    var at = HouseMode.Root.InverseTransformPoint(spot.transform.position);
                    if (!spot.isActiveAndEnabled || spot.Prompt != "Otur" || at.x is < -6 or > 1 || at.z is > .2f or < -5) continue;
                    spot.Use();
                    yield return new WaitForSeconds(.8f);
                    var eye = HouseMode.Eye.transform;
                    float off = Vector3.Angle(eye.forward, HouseMode.Layout.TvScreen.position - eye.position);
                    Check(off < 3, $"koltuk {turn}.{n} televizyona bakıyor ({off:F0}°)");
                    yield return Shot($"koltuk_{turn}_{n++}");
                    HouseInteraction.Instance.Stand();
                    yield return new WaitForSeconds(.7f);
                }
                Check(n == 3, $"salonda oturma yeri: {n}");
            }
            CareerMode.Kept = "";
        }

        static IEnumerator HomeDecorating()
        {
            var s = CareerMode.State;
            var data = s.Data;
            data.minute = 14 * 60;
            data.money = 400000;
            Runner.MoneyChanged();
            yield return View("q0_once", H(-.4f, 1.62f, -.5f), H(-3.6f, .8f, -3));
            // Telefondan ve katalogdan açılır.
            Runner.Ui.CareerCatalog(0);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("q1_katalog");
            Runner.Ui.CloseCareerPage();
            yield return null;
            yield return Runner.Phone.HomePage(Shot);
            var e = DecorEditor.Current ? DecorEditor.Current : Runner.Home.Decorate();
            Check(e, "evde düzenleme açıldı");
            if (!e) yield break;
            e.Scripted = true;
            var decor = Runner.Home.Decor;
            var items = s.Home.items;
            yield return new WaitForSeconds(.4f);
            yield return Shot("q2_yuru");

            // Bakılan kanepe seçilir, taşınır, döner.
            var sofa = HomeBody(HomePieces.Sofa);
            var eye = HouseMode.Eye.transform;
            Look(H(-3.4f, 1.62f, -1.0f), H(-1.7f, .5f, -2.3f));
            yield return null;
            e.Pick(e.Aim(new Ray(eye.position, HouseMode.Root.TransformPoint(H(-1.6f, .45f, -2.3f)) - eye.position)));
            Check(e.Picked == sofa, $"bakılan kanepe seçildi ({(e.Picked ? e.Picked.name : "yok")})");
            yield return Shot("q3_kanepe");
            Check(!s.SellHome(sofa.Item, out _), "kanepe satılmaz");
            e.SetBird(true);
            yield return new WaitForSeconds(.5f);
            yield return Shot("q4_kus");

            // Kuş bakışında salonu baştan kur: sehpa ve halı ortaya, kanepe güneydeki pencerenin önüne, televizyon kuzey duvarına.
            IEnumerator Move(int piece, float x, float z, float yaw)
            {
                var b = HomeBody(piece);
                string name = HomePieces.All[piece].Good.Name;
                Check(e.Take(b), "eline alındı: " + name);
                b.Item.yaw = yaw;
                e.Follow(Down(x, z));
                yield return new WaitForSeconds(.25f);
                var trouble = e.Trouble;
                bool ok = e.Drop(false);
                Check(ok, $"kondu: {name} ({b.Item.x:F2}, {b.Item.z:F2}) {trouble}");
                if (!ok) e.Cancel();
            }
            yield return Move(HomePieces.Coffee, -.5f, -3.1f, 90);
            yield return Move(HomePieces.Tv, -3.6f, -.6f, 180);
            yield return Move(HomePieces.Armchair, -5.3f, -1.6f, 90);
            yield return Shot("q5_kus_yolda");
            if (s.Owns(CareerGoods.Sofa)) yield return Move(HomePieces.Palm, .7f, -.2f, 0);
            yield return Move(HomePieces.Sofa, -3.3f, -3.5f, 0);
            yield return Move(HomePieces.Coffee, -3.3f, -2.3f, 0);
            yield return Move(HomePieces.Bed, -3.0f, 3.3f, 0);
            // Kapı önü ve koridor boş kalır.
            var chair = HomeBody(HomePieces.Armchair);
            e.Take(chair);
            e.Follow(Down(-1.95f, -.2f));
            Check(e.Trouble != null, "kapının önüne konmaz: " + e.Trouble);
            e.Cancel();
            // Süs eşyası ve tablo.
            int count = items.Count;
            long money = data.money;
            foreach (var (id, x, z) in new[] { (24, -.2f, -3.9f), (19, .6f, -2.2f), (18, -5.4f, 1.9f), (20, .55f, 3.9f) })
            {
                Check(e.Fresh(id), "elde: " + DecorShop.Items[id].Name);
                e.Follow(Down(x, z));
                if (e.Trouble != null)
                {
                    var spot = HomePieces.Plan.Place(id, x, z, 0, items);
                    e.Follow(Down(spot.x, spot.z));
                }
                Check(e.Drop(false), $"kondu: {DecorShop.Items[id].Name} {e.Trouble}");
                e.Cancel();
            }
            Check(items.Count == count + 4 && data.money < money, $"dört süs alındı, para={data.money}");
            yield return new WaitForSeconds(.3f);
            e.Catalogue(0);
            yield return new WaitForSeconds(.4f);
            yield return Shot("q6_kus_dolu");
            e.Pick(sofa);
            e.ItemPage(sofa);
            yield return new WaitForSeconds(.3f);
            yield return Shot("q7_kanepe_sayfasi");
            e.FacePage(DecorFace.Floor);
            yield return new WaitForSeconds(.3f);
            yield return Shot("q8_zemin_sayfasi");
            e.SetBird(false);

            // Tabloyu yürürken as.
            e.Fresh(10);
            var wall = H(1.13f, 1.7f, -3.0f);
            Look(H(-1.0f, 1.62f, -2.6f), wall);
            yield return null;
            e.Follow(new Ray(eye.position, HouseMode.Root.TransformPoint(wall) - eye.position));
            yield return new WaitForSeconds(.3f);
            bool hung = e.Drop(false);
            Check(hung, "tablo asıldı " + e.Trouble);
            if (!hung) e.Cancel();
            yield return Shot("q9_tablo");
            e.Finish();
            yield return null;
            Check(!DecorEditor.Current && !Runner.Busy, "düzenleme bitti");

            // Oturulan kanepe televizyona bakar.
            yield return View("r0_salon", H(-.3f, 1.62f, -.9f), H(-3.6f, .7f, -2.6f));
            yield return View("r1_salon", H(-5.4f, 1.62f, -.4f), H(-2.2f, .6f, -3.0f));
            var tv = Thing("Televizyonu", H(-3.6f, 1, -.6f));
            Check(tv && (HouseMode.Root.InverseTransformPoint(tv.transform.position) - H(-3.6f, 1, -.6f)).magnitude < 1.2f, "televizyonun düğmesi yanında");
            // Düğme çalışır ve denemenin kalanında ekran açık kalır.
            var set55 = HouseMode.Layout.TvScreen.GetComponent<HouseTv>();
            bool lit = set55.On;
            if (tv) tv.Use();
            Check(set55.On != lit, "televizyon düğmeyle açılıp kapanıyor");
            if (tv && !set55.On) tv.Use();
            yield return new WaitForSeconds(1.4f);
            // Eski kasalı ve yeni televizyonun ikisinde de bakılır.
            for (int set = 0; set < 2; set++)
            {
                if (set == 1 && !s.Owns(CareerGoods.Tv)) { s.Data.goods.Add(CareerGoods.Tv); Runner.Home.Refresh(); yield return null; }
                // Görüntü camın üstünde durur: kasanın önünden ölçülen boşluk bir santimi geçmez.
                var screen = HouseMode.Layout.TvScreen;
                float front = float.MinValue;
                foreach (var m in Runner.Home.Decor.Anchor(HomePieces.Tv).GetComponentsInChildren<MeshFilter>())
                {
                    if (m.transform.IsChildOf(screen) || !m.sharedMesh || !m.sharedMesh.isReadable) continue;
                    foreach (var v in m.sharedMesh.vertices)
                    {
                        var at = screen.InverseTransformPoint(m.transform.TransformPoint(v));
                        if (Mathf.Abs(at.x) < .42f && Mathf.Abs(at.y) < .33f) front = Mathf.Max(front, at.z);
                    }
                }
                Check(front > -.012f && front < .002f, $"{(s.Owns(CareerGoods.Tv) ? "yeni" : "eski")} televizyonun görüntüsü camda (boşluk {-front * 1000:F1} mm)");
                // Önden çapraz ve neredeyse tam yandan: havada duran görüntü en iyi buradan görünür.
                yield return View($"r3_tv_yan{set}", screen.position + screen.rotation * new Vector3(.75f, .25f, .8f), screen.position);
                yield return View($"r4_tv_yan{set}", screen.position + screen.rotation * new Vector3(-.85f, .12f, .22f), screen.position);
            }
            var seat = Thing("Otur", H(-3.3f, .4f, -3.4f));
            Check(seat, "kanepede oturma yeri");
            if (seat)
            {
                seat.Use();
                yield return new WaitForSeconds(1.1f);
                var glass = HouseMode.Layout.TvScreen.position - eye.position;
                Check(Vector3.Angle(eye.forward, glass) < 12, $"oturan televizyona bakıyor ({Vector3.Angle(eye.forward, glass):F0}°)");
                yield return Shot("r2_otur");
                HouseInteraction.Instance.Stand();
                yield return new WaitForSeconds(.7f);
            }

            // Yüzeyler: her odada birkaç takım.
            bool plaster = s.Owns(CareerGoods.Walls);
            Check(s.BuyHomeFace(DecorFace.Wall, 2, out _) == plaster, "sıvasız duvar kaplanmaz");
            int[][] sets = { new[] { 2, 2, 2, 3 }, new[] { 4, 5, 1, 2 }, new[] { 7, 7, 3, 5 }, new[] { 6, 4, 4, 1 }, new[] { 3, 3, 1, 4 }, new[] { 1, 6, 2, 3 } };
            for (int k = 0; k < sets.Length; k++)
            {
                for (int f = 0; f < 4; f++)
                {
                    if (f == 1 && !plaster) continue;
                    s.Home.style[(int)HomeSite.Skins[f]] = sets[k][f];
                    float from = Time.realtimeSinceStartup;
                    decor.Build(HomeSite.Skins[f]);
                    if (k == 0) Debug.Log($"OKEY ev yüzey {HomeSite.Skins[f]} {(Time.realtimeSinceStartup - from) * 1000:F0} ms");
                }
                yield return View($"s{k}_salon", H(-.3f, 1.62f, -.9f), H(-3.6f, 1.1f, -3.2f));
                if (k > 2 && !plaster) continue;
                yield return View($"s{k}_yatak", H(-2.0f, 1.62f, 1.9f), H(-4.2f, 1.1f, 4.2f));
                yield return View($"s{k}_mutfak", H(1.7f, 1.62f, -.5f), H(4.6f, 1.1f, -3.6f));
                yield return View($"s{k}_hol", H(-4.8f, 1.62f, .9f), H(2, 1.3f, .9f));
                yield return View($"s{k}_oda", H(2.2f, 1.62f, 1.9f), H(4.2f, 1.0f, 4.2f));
            }
            data.minute = 21 * 60;
            Runner.Sky.Snap(data.minute);
            yield return View("t0_gece", H(-.3f, 1.62f, -.9f), H(-3.6f, 1.1f, -3.2f));
            data.minute = 14 * 60;
            yield return FrameTime("evin düzeni");
            // Kedi ve köpek eşyanın içinden geçmez.
            if (s.Owns(CareerGoods.Cat))
            {
                var cat = Runner.Home.Pet(CareerGoods.Cat);
                int inside = 0;
                for (int i = 0; i < HomePet.Nodes.Length; i++)
                {
                    cat.Send(i);
                    float until = Time.time + 2.2f;
                    while (Time.time < until)
                    {
                        var p = HouseMode.Root.InverseTransformPoint(cat.transform.position);
                        if (p.y < .1f && !decor.Open(new(p.x, p.z), new(p.x, p.z))) inside++;
                        yield return null;
                    }
                }
                Check(inside == 0, $"kedi eşyanın içinden geçmedi ({inside})");
            }
            // Kayıttan dönünce ev aynı durur.
            var before = (sofa.Item.x, sofa.Item.z);
            Runner.Home.Refresh(true);
            Check(Mathf.Abs(sofa.transform.localPosition.x - before.x) < .01f && Mathf.Abs(sofa.transform.localPosition.z - before.z) < .01f, "kanepe yerinde");
            // Televizyon hacze giderse eski televizyon yeni yerinde durur.
            if (s.Owns(CareerGoods.Tv))
            {
                data.goods.Remove(CareerGoods.Tv);
                data.goods.Remove(CareerGoods.Sofa);
                Runner.Home.Refresh();
                yield return View("t1_haciz", H(-.3f, 1.62f, -.9f), H(-3.6f, .7f, -2.6f));
                yield return View("t2_haciz", H(-5.4f, 1.62f, -.4f), H(-2.2f, .6f, -3.0f));
            }
        }
    }
}
