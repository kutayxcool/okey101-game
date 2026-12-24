using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Oyuncunun kendi mekânı: kabuk, yüzey biçimleri, eşya, insanlar ve servis.
    internal static partial class CareerShots
    {
        static OwnShop own;

        // Dükkânın yerelindeki nokta, ev uzayında.
        static Vector3 O(float x, float y, float z) => HouseMode.Root.InverseTransformPoint(own.transform.TransformPoint(new(x, y, z)));

        static Venue Buy(int shop, int gear, int grown)
        {
            var s = CareerMode.State;
            s.Data.money = 900000;
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            var v = Runner.Venues.Grant(VenueKind.Kiraathane, shop, shop, out var why);
            Check(v != null, "dükkân alındı " + why);
            v.D.gear = gear;
            v.D.grown = grown;
            for (int i = 0; i < v.D.stock.Length; i++) v.D.stock[i] = v.Unlocked(i) ? 60 : 0;
            Runner.Venues.Rebuilt();
            return v;
        }

        // Çok lambalı salonda sobanın ışığı: zeminin parçaları arasında kesilme olmamalı.
        static IEnumerator StoveLight()
        {
            var v = Buy(1, 255, 3);
            v.D.decor.style[(int)DecorFace.Floor] = 2;
            v.D.decor.items.Add(new DecorItem { id = 27, x = -2.6f, z = -3.2f });
            Runner.Venues.Rebuilt();
            own = OwnShop.Current;
            CareerMode.State.Data.minute = 22 * 60;
            yield return View("i0_soba", O(1.4f, 1.62f, -5.8f), O(-2.6f, .4f, -3.0f));
            yield return View("i1_soba_ust", O(-1.2f, 1.62f, -5.2f), O(-2.7f, .1f, -3.0f));
            yield return View("i2_salon", O(3.2f, 1.62f, -1.0f), O(-2.6f, .9f, -7));
            yield return FrameTime("sobalı salon");
            yield return View("i3_cephe", O(-2, 1.65f, 9), O(0, 2.4f, 0));
        }

        static IEnumerator OwnShell()
        {
            var data = CareerMode.State.Data;
            data.minute = 14 * 60;
            bool Pick(int n) => picks == null || System.Array.IndexOf(picks, n) >= 0;
            if (Pick(0))
            {
                var v = Buy(0, 0, 0);
                own = OwnShop.Current;
                yield return Rounds("a", v, false);
            }
            else if (Pick(1))
            {
                var v = Buy(1, 255, 3);
                int[] style = { 5, 2, 1, 2, 3, 2, 2, 2 };
                for (int f = 0; f < style.Length; f++) v.D.decor.style[f] = style[f];
                Runner.Venues.Rebuilt();
                own = OwnShop.Current;
                yield return Rounds("b", v, true);
            }
            else if (Pick(2) || Pick(3))
            {
                var v = Buy(2, 255, 3);
                own = OwnShop.Current;
                for (int k = Pick(2) ? 0 : 4; k < (Pick(2) ? 4 : 8); k++)
                {
                    for (int f = 0; f < DecorShop.FaceCount; f++)
                    {
                        var face = DecorShop.Faces[f];
                        v.D.decor.style[f] = k % face.Length;
                    }
                    for (int f = 0; f < DecorShop.FaceCount; f++) own.Build((DecorFace)f);
                    yield return View($"c{k}_salon", O(5.6f, 1.65f, -.9f), O(-1.5f, 1.3f, -7));
                    yield return View($"c{k}_duvar", O(1, 1.6f, -6.6f), O(-2.0f, 1.5f, -1.5f));
                    data.minute = 13 * 60;
                    yield return View($"c{k}_cephe", O(-2, 1.65f, 9.5f), O(-.4f, 3.0f, 0));
                    data.minute = 21.5f * 60;
                    Runner.Sky.Snap(data.minute);
                    yield return View($"c{k}_gece", O(-2, 1.65f, 9.5f), O(-.4f, 3.0f, 0));
                    data.minute = 14 * 60;
                }
            }
            else if (Pick(4)) yield return Goods();
            else if (Pick(5)) yield return People();
            else if (Pick(6)) yield return Service();
            else if (Pick(7)) yield return Troubles();
            else if (Pick(8)) yield return Decorating();
            else if (Pick(9))
            {
                yield return Runner.Phone.VenueParade(Shot, Check, () => Buy(1, 8 + 2, 1));
                yield return MorningCards();
            }
        }

        // Sabah kartı: mekânın dünkü kârı ve haciz satırları.
        static IEnumerator MorningCards()
        {
            var ui = Bootstrap.Current.UI;
            var last = CareerMode.State.Venues[0].D.last;
            (last.sales, last.wages, last.spent, last.fines, last.guests) = (18450, 3200, 4100, 0, 96);
            ui.CareerMorning(new MorningReport(1000, false, 0, 0, CareerPhase.Playing, null, 3), true, () => { });
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("n0_sabah");
            last.fines = 14000;
            ui.CareerMorning(new MorningReport(1000, true, 25000, 0, CareerPhase.Playing, new[] { CareerGoods.Sofa }, 3, 4000, new[] { "Dev ekran", "Döner ocağı", "Gramofon", "Palmiye", "Lambader" }), true, () => { });
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("n1_haciz");
            ui.CloseCareerPage();
            yield return null;
        }

        // Düzenleme ekranı: yürürken ve kuş bakışında alma, koyma, boyama, satma.
        static IEnumerator Decorating()
        {
            var data = CareerMode.State.Data;
            data.minute = 14 * 60;
            var v = Buy(1, 255, 3);
            int[] style = { 1, 2, 1, 2, 3, 2, 2, 1 };
            for (int f = 0; f < style.Length; f++) { v.D.decor.style[f] = style[f]; v.D.decor.owned[f] |= 1 << style[f]; }
            Dress(v, 8);
            Runner.Venues.Rebuilt();
            own = OwnShop.Current;
            var items = v.D.decor.items;
            float s = v.Shop.Split, r = v.Shop.Right;
            Look(O(r - 2.2f, 1.62f, -1.8f), O(s + 1, .8f, -5));
            yield return new WaitForSeconds(.4f);
            Check(v.Present, "dükkânın içinde");
            float clock = data.minute;
            var e = Runner.Venues.Decorate();
            Check(e, "düzenleme açıldı");
            if (!e) yield break;
            e.Scripted = true;
            var eye = HouseMode.Eye.transform;
            Ray To(Vector3 p) => new(eye.position, HouseMode.Root.TransformPoint(p) - eye.position);
            DecorBody Body(int id) => own.Bodies.Find(b => b.Item.id == id);
            var table = own.Bodies.Find(b => b.Item.level == 0 && DecorShop.IsTable(b.Item.id) && b.Item.z < -3.4f);
            var aim = O(table.Item.x, .74f, table.Item.z);
            Look(O(table.Item.x + 1.3f, 1.62f, table.Item.z + 1.9f), aim);
            yield return null;
            e.Pick(e.Aim(To(aim)));
            Check(e.Picked == table, $"bakılan masa seçildi ({(e.Picked ? e.Picked.name : "yok")})");
            yield return Shot("h0_bak");

            // Yeni eşya: alınır, konur, parası ödenir.
            long money = data.money;
            int count = items.Count;
            var free = v.D.decor.items.Count;
            Check(e.Fresh(24), "gramofon elde");
            var spot = own.Plan.Place(24, s + 1.5f, -5, 0, items);
            Look(O(spot.x + 1.2f, 1.62f, spot.z + 1.8f), O(spot.x, .1f, spot.z));
            yield return null;
            e.Follow(To(O(spot.x, 0, spot.z)));
            yield return new WaitForSeconds(.3f);
            yield return Shot("h1_elde");
            Check(e.Trouble == null, "boş yere uygun: " + e.Trouble);
            Check(e.Drop(false) && items.Count == count + 1 && data.money == money - DecorShop.Items[24].Price, "gramofon alındı ve kondu");
            // Dolu yere konamaz, vazgeçince yerine döner.
            var gram = Body(24);
            float gx = gram.Item.x;
            e.Take(gram);
            Look(O(table.Item.x + 1.3f, 1.62f, table.Item.z + 1.9f), aim);
            yield return null;
            e.Follow(To(O(table.Item.x, 0, table.Item.z)));
            yield return new WaitForSeconds(.3f);
            Check(e.Trouble != null && !e.Drop(false), "masanın üstüne konmaz: " + e.Trouble);
            yield return Shot("h2_olmaz");
            e.Cancel();
            Check(Mathf.Abs(gram.Item.x - gx) < .01f, "vazgeçince yerine döndü");
            // Duvar.
            e.Fresh(10);
            var wall = O(r - .01f, 1.8f, -1.4f);
            Look(O(r - 2.6f, 1.62f, -1.6f), wall);
            yield return null;
            e.Follow(To(wall));
            yield return new WaitForSeconds(.3f);
            Debug.Log($"OKEY düzen tablo {e.InHand.Item.x:F2} {e.InHand.Item.y:F2} {e.InHand.Item.z:F2} yön={e.InHand.Item.yaw} {e.Trouble}");
            yield return Shot("h3_tablo");
            bool hung = e.Drop(false);
            Check(hung, "tablo asıldı");
            if (!hung) e.Cancel();
            e.Pick(table);
            e.ItemPage(table);
            yield return new WaitForSeconds(.3f);
            yield return Shot("h4_masa_sayfasi");
            e.FacePage(DecorFace.Wall);
            yield return new WaitForSeconds(.2f);
            yield return Shot("h5_duvar_sayfasi");
            e.SetBird(true);
            yield return new WaitForSeconds(.5f);
            yield return Shot("h6_kus");
            for (int i = 0; i < 9; i++)
            {
                e.Catalogue(i);
                yield return new WaitForSeconds(.45f);
                yield return Shot($"h7_raf{i}");
            }
            var plant = Body(19);
            e.Pick(plant);
            e.ItemPage(plant);
            yield return new WaitForSeconds(.2f);
            yield return Shot("h8_saksi");
            var px = plant.Item.x;
            e.Take(plant);
            var goal = own.Plan.Place(19, r - 1.5f, -5.4f, 0, items);
            e.Follow(new Ray(own.transform.TransformPoint(new(goal.x, 8, goal.z)), Vector3.down));
            yield return new WaitForSeconds(.3f);
            yield return Shot("h9_surukle");
            Check(e.Drop(false), "kuş bakışında kondu");
            count = items.Count;
            money = data.money;
            e.Pick(plant);
            e.Sell();
            Check(items.Count == count, "ilk X yalnız sorar");
            e.Sell();
            Check(items.Count == count - 1 && data.money == money + DecorShop.Resale(19), "ikinci X geri verir");
            e.Storey(1);
            yield return new WaitForSeconds(.4f);
            yield return Shot("h10_ust_kat");
            e.Finish();
            yield return null;
            yield return null;
            Check(!DecorEditor.Current && !Runner.Busy && !HouseHud.Paused, "düzenleme bitti, saat yürüyor");
            Check(Mathf.Abs(data.minute - clock) < .8f, $"düzenlerken saat durdu ({data.minute - clock:F1} dk)");
            Look(O(r - 2.2f, 1.62f, -1.8f), O(s + 1, .8f, -5));
            yield return new WaitForSeconds(.5f);
            yield return Shot("h11_bitti");
        }

        static void Employ(Venue v, params (StaffJob job, int speed, int smile)[] crew)
        {
            foreach (var (job, speed, smile) in crew)
            {
                var w = new WorkerData { name = VenueStaff.JobNames[(int)job] + " " + v.Crew.Count, job = (int)job, speed = speed, smile = smile, wage = 500, face = 40 + v.Crew.Count * 137 };
                v.D.pool.Add(w);
                Check(v.Hire(w, out var why), "işe alındı " + w.name + " " + why);
            }
        }

        // Boş yerlere masa ve birkaç parça eşya koyar.
        static void Dress(Venue v, int tables)
        {
            var plan = DecorPlan.Of(v.D);
            var items = v.D.decor.items;
            float s = v.Shop.Split;
            for (int i = 0; v.TableCount < tables && i < 40; i++)
            {
                int level = v.Grown(1) && i % 3 == 2 ? 1 : 0;
                var at = plan.Place(i % 5, s + 1 + i * 1.7f % 5, -1.5f - i * 1.3f % 6, level, items);
                if (at != null) { at.style = i % 5; items.Add(at); }
            }
            foreach (int id in new[] { 5, 19, 23, 9, 10, 12, 20, 18 })
            {
                var at = plan.Place(id, s + 2, -4, 0, items);
                if (at != null) { at.style = id % 3; items.Add(at); }
            }
        }

        static IEnumerator People()
        {
            var data = CareerMode.State.Data;
            data.minute = 18 * 60;
            var v = Buy(1, 255, 3);
            int[] style = { 5, 2, 1, 2, 3, 2, 2, 1 };
            for (int f = 0; f < style.Length; f++) v.D.decor.style[f] = style[f];
            Dress(v, 13);
            Employ(v, (StaffJob.Hearth, 4, 3), (StaffJob.Hearth, 3, 3), (StaffJob.Waiter, 4, 4), (StaffJob.Waiter, 3, 3), (StaffJob.Cook, 3, 3), (StaffJob.Cashier, 3, 3), (StaffJob.Cleaner, 3, 3), (StaffJob.Manager, 3, 3));
            v.D.rating = 90;
            Runner.Venues.Rebuilt();
            own = OwnShop.Current;
            Check(v.Flip(out var why), "açıldı " + why);
            float s = v.Shop.Split, r = v.Shop.Right;
            Look(O(r - 2.05f, 1.62f, -.9f), O(s + 1.4f, 1.2f, -8));
            data.minute = 19.4f * 60;
            yield return new WaitForSeconds(9);
            Debug.Log($"OKEY kariyer içeride grup={v.Parties.Count} masa={v.TableCount} kir={v.D.dirt:F0} puan={v.D.rating:F0}");
            yield return View("e0_salon", O(r - 2.05f, 1.62f, -.9f), O(s + 1.4f, 1.0f, -8));
            yield return View("e1_salon", O(s + .6f, 1.75f, -.9f), O(r - 1.5f, .9f, -8));
            yield return View("e2_tezgah", O((s + r) / 2 - .5f, 1.62f, -6.2f), O((s + r) / 2 - .8f, 1.2f, -11));
            yield return View("e3_yan", O(s + .4f, 1.62f, -1.4f), O(v.Shop.Left, .9f, -6));
            yield return View("e4_ust", O(s + .8f, 5.12f, -10.8f), O(r - 1, 4.2f, -2));
            // Yakından: oturanlar.
            int n = 0;
            foreach (var p in v.Parties)
            {
                if (n == 3 || p.Leaving || p.Table.Item.level != 0) continue;
                var i = p.Table.Item;
                var eye = new Vector3(i.x, 0, i.z) + Quaternion.Euler(0, i.yaw + 45, 0) * new Vector3(0, 0, 1.75f);
                yield return View($"e5_masa{n++}", O(eye.x, 1.62f, eye.z), O(i.x, .88f, i.z));
            }
            // Yürüyen müşteri: önden, yandan.
            for (int k = 0; k < 4; k++)
            {
                Look(O(r - 2.05f, 1.62f, 3.4f), O(r - 2.05f, 1.0f, -3));
                yield return Until(() => own.Life.Comer, 20);
                var who = own.Life.Comer;
                if (!who) break;
                for (int f = 0; f < 3 && who; f++)
                {
                    var side = HouseMode.Root.InverseTransformPoint(who.position + who.rotation * new Vector3(k % 2 == 0 ? 1.9f : .7f, 1.25f, k % 2 == 0 ? .5f : 2.0f));
                    yield return View($"e6_yuruyen{k}{f}", side, HouseMode.Root.InverseTransformPoint(who.position + Vector3.up * .95f));
                    yield return new WaitForSeconds(.18f);
                }
                yield return new WaitForSeconds(2);
            }
            // İşçiler.
            foreach (var h in own.Life.Workers)
            {
                var side = HouseMode.Root.InverseTransformPoint(h.position + h.rotation * new Vector3(.7f, 1.35f, 1.5f));
                yield return View("e7_" + h.name + own.Life.Workers.IndexOf(h), side, HouseMode.Root.InverseTransformPoint(h.position + Vector3.up * 1.0f));
            }
            yield return FrameTime("dükkân dolu");
        }

        // Oyuncu kendi eliyle: aç, demle, doldur, götür, topla, süpür, kasa.
        static IEnumerator Service()
        {
            var data = CareerMode.State.Data;
            data.minute = 12 * 60;
            var v = Buy(0, 1 << VenueGear.ToastPress, 0);
            own = OwnShop.Current;
            var act = HouseInteraction.Instance;
            float s = v.Shop.Split, r = v.Shop.Right;
            IEnumerator Do(string what, Vector3 from, Vector3 to, bool hold = true)
            {
                Look(from, to);
                yield return null;
                yield return null;
                var target = act.Aimed();
                Debug.Log($"OKEY kariyer bakış {what}: {(target ? target.CurrentPrompt : "boş")} engel={(target ? target.Blocked?.Invoke() : "")}");
                Check(target, what + " görülüyor");
                if (!target) yield break;
                if (hold)
                {
                    act.Holding = true;
                    yield return new WaitForSeconds(Mathf.Max(.05f, target.Hold?.Invoke() ?? 0) * .6f);
                    yield return Shot("f_" + what);
                    yield return Until(() => act.Working(out float part) == null || part < .3f, 5);
                    act.Holding = null;
                }
                else { target.Use(); yield return null; yield return Shot("f_" + what); }
            }
            Vector3 Eye(OwnShop.Post p) => O(p.Stand.x, 1.62f, p.Stand.z);
            Vector3 On(OwnShop.Post p) => HouseMode.Root.InverseTransformPoint(p.Spot.TransformPoint(p.Spot.GetComponent<BoxCollider>().center));
            yield return View("f0_kapi", O(r - 3.6f, 1.6f, -1.9f), O(r - 2.98f, 1.55f, -.35f));
            yield return Do("levha", O(r - 3.1f, 1.62f, -1.6f), O(r - 2.975f, 1.56f, -.36f), false);
            Check(v.D.open, "levha çevrildi, dükkân açık");
            yield return Do("demle", Eye(own.Kettle), On(own.Kettle));
            Check(v.Brewing, "çay demleniyor");
            Look(Eye(own.Kettle), On(own.Kettle));
            yield return new WaitForSeconds(2);
            yield return Shot("f1_demleniyor");
            Time.timeScale = 4;
            yield return Until(() => v.PotReady && v.Asked(VenueMenu.Tea) > 0, 40);
            Time.timeScale = 1;
            Check(v.PotReady, "çay demini aldı");
            int want = Mathf.Max(2, v.Asked(VenueMenu.Tea));
            for (int i = 0; i < Mathf.Min(want, 4); i++) yield return Do("cay" + i, Eye(own.Posts[VenueMenu.Tea]), On(own.Posts[VenueMenu.Tea]));
            Check(v.Tray.Count >= 2, $"tepside {v.Tray.Count} bardak");
            yield return Do("soda", Eye(own.Posts[VenueMenu.Soda]), On(own.Posts[VenueMenu.Soda]));
            yield return Do("simit", O(own.Posts[VenueMenu.Simit].Stand.x, 1.62f, -9.68f), On(own.Posts[VenueMenu.Simit]));
            VenueTable table = null;
            foreach (var t in v.Tables) if (t.Guests != null && t.Guests.Guests.Exists(g => g.Waits && g.Item == VenueMenu.Tea)) table = t;
            Check(table != null, "çay bekleyen masa var");
            if (table != null)
            {
                Vector3 Near() { var d = Quaternion.Euler(0, table.Item.yaw + 45, 0) * new Vector3(0, 0, 1.35f); return O(table.Item.x + d.x, 1.62f, table.Item.z + d.z); }
                int served = v.D.today.served;
                yield return Do("servis", Near(), O(table.Item.x, .74f, table.Item.z), false);
                Check(v.D.today.served > served, $"masaya bırakıldı, verilen={v.D.today.served}");
                yield return new WaitForSeconds(4);
                yield return Shot("f2_iciyorlar");
                Time.timeScale = 5;
                yield return Until(() => table.Dirty, 60);
                Time.timeScale = 1;
                Check(table.Dirty, "müşteri kalktı, masa toplanacak");
                yield return Do("topla", Near(), O(table.Item.x, .74f, table.Item.z));
                yield return Shot("f3_toplandi");
                Check(!table.Dirty && v.D.till > 0, $"hesap kasada: {v.D.till}");
            }
            v.D.dirt = 30;
            yield return new WaitForSeconds(.3f);
            var spot = own.Life.Dirt.Count > 0 ? own.Life.Dirt[0] : null;
            Check(spot, $"yerde kir var: {own.Life.Dirt.Count}");
            if (spot)
            {
                var at = own.transform.InverseTransformPoint(spot.position);
                Vector3 stand = at + Vector3.forward;
                for (int i = 0; i < 12; i++) { var p = at + Quaternion.Euler(0, i * 30, 0) * new Vector3(0, 0, .95f); if (own.Life.Nav.Free(p)) { stand = p; break; } }
                yield return Do("supur", O(stand.x, 1.62f, stand.z), O(at.x, .05f, at.z));
                Check(v.D.dirt < 25, $"süpürüldü, kir={v.D.dirt:F0}");
            }
            long money = data.money;
            yield return Do("kasa", O(own.Till.Stand.x, 1.62f, own.Till.Stand.z), On(own.Till), false);
            Check(data.money > money, $"kasa boşaldı, +{data.money - money}");
            // İşçi yokken uzaklaşınca kepenk iner.
            Look(StreetBuilder.Offset + new Vector3(-7.3f, 1.75f, 3.2f), StreetBuilder.Offset + new Vector3(-7.3f, 1.7f, -8));
            data.minute += 12;
            yield return new WaitForSeconds(.5f);
            Check(!v.D.open, "başında kimse kalmayınca kapandı");
            yield return Shot("f4_uzakta");
            // Kendi masasında oyun.
            data.minute = 14 * 60;
            var body = own.Bodies.Find(b => DecorShop.IsTable(b.Item.id));
            Look(O(body.Item.x + 1, 1.62f, body.Item.z + 1), O(body.Item.x, .7f, body.Item.z));
            yield return null;
            Bootstrap.Current.UI.OwnGames(body);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("f5_oyun_kur");
            Runner.Venues.Deal(body, Okey.Core.RoomRules.Pisti);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("f6_bahis");
            Bootstrap.Current.UI.CloseCareerPage();
            int index = -1;
            for (int i = 0; i < Runner.Tables.Count; i++) if (Runner.Tables[i].Venue == CareerVenue.Own) index = i;
            Runner.Sit(index, 1000);
            yield return Until(() => CareerMode.AtTable && !Runner.Busy, 25);
            yield return new WaitForSecondsRealtime(3);
            Check(CareerMode.AtTable, "kendi masasında oyun açıldı");
            yield return Shot("f7_masada");
            Bootstrap.Current.Leave();
            yield return Until(() => !CareerMode.AtTable && !Runner.Busy, 20);
            Check(!CareerMode.AtTable && body.gameObject.activeSelf, "masadan kalkıldı");
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("f8_kalkti");
        }

        // Olaylar sırayla: kavga, kesinti, veresiye, haraç, zabıta.
        static IEnumerator Troubles()
        {
            var data = CareerMode.State.Data;
            data.minute = 20 * 60;
            var v = Buy(1, 1 << VenueGear.Screen, 1);
            Dress(v, 9);
            Employ(v, (StaffJob.Hearth, 4, 3), (StaffJob.Waiter, 4, 4));
            v.D.rating = 90;
            Runner.Venues.Rebuilt();
            own = OwnShop.Current;
            v.Flip(out _);
            float s = v.Shop.Split, r = v.Shop.Right;
            void Inside() => Look(O(r - 2.05f, 1.62f, -1.5f), O(s + 1.4f, 1.0f, -8));
            Inside();
            data.minute = 20.8f * 60;
            yield return new WaitForSeconds(4);
            foreach (var what in new[] { VenueTrouble.Fight, VenueTrouble.Blackout, VenueTrouble.Tab, VenueTrouble.Racket, VenueTrouble.Inspector })
            {
                v.Plan(what);
                v.D.troubleAt = v.D.clock + .5f;
                Inside();
                yield return Until(() => v.Troubled(what), 30);
                Check(v.Troubled(what), "olay başladı: " + what);
                yield return new WaitForSeconds(what is VenueTrouble.Tab or VenueTrouble.Racket or VenueTrouble.Inspector ? 9 : 2.5f);
                yield return View($"g_{what}0", O(r - 2.05f, 1.62f, -1.5f), O(s + 1.4f, 1.0f, -8));
                switch (what)
                {
                    case VenueTrouble.Fight:
                        foreach (var p in v.Parties)
                            if (p.Fighting)
                            {
                                var i = p.Table.Item;
                                yield return View("g_kavga", O(i.x + 1.7f, 1.62f, i.z + 1.4f), O(i.x, 1.1f, i.z));
                            }
                        Check(v.Calm(), "kavga ayrıldı");
                        break;
                    case VenueTrouble.Blackout:
                        Check(v.Dark && own.Dark, "karanlık");
                        Check(v.LightCandles(), "mumlar yandı");
                        yield return null;
                        yield return null;
                        yield return View("g_mumlar", O(r - 2.05f, 1.62f, -1.5f), O(s + 1.4f, 1.0f, -8));
                        v.D.troubleEnd = v.D.clock;
                        yield return Until(() => !v.Dark, 10);
                        yield return null;
                        Check(!own.Dark, "elektrik geldi");
                        break;
                    case VenueTrouble.Tab:
                    case VenueTrouble.Racket:
                        yield return View($"g_{what}1", O(own.Till.Stand.x - 1.4f, 1.62f, -5.9f), O(own.Till.Stand.x - .3f, 1.2f, -8.2f));
                        Bootstrap.Current.UI.VenueAsk(v);
                        yield return new WaitForSecondsRealtime(.3f);
                        yield return Shot($"g_{what}2");
                        Bootstrap.Current.UI.CloseCareerPage();
                        if (what == VenueTrouble.Tab) v.AnswerTab(true); else v.AnswerRacket(2);
                        break;
                    default:
                        yield return View($"g_{what}1", O(s + 2.4f, 1.62f, -4.6f), O(s + 1.0f, 1.2f, -7.6f));
                        v.D.troubleEnd = v.D.clock;
                        yield return Until(() => !v.Troubled(what), 10);
                        break;
                }
                yield return new WaitForSeconds(1);
            }
        }

        static IEnumerator Rounds(string n, Venue v, bool grown)
        {
            var data = CareerMode.State.Data;
            float s = v.Shop.Split, r = v.Shop.Right;
            yield return View(n + "0_cephe", O(-2, 1.65f, 9.0f), O(0, 2.4f, 0));
            yield return View(n + "1_kapi", O(r - 3.6f, 1.6f, 2.7f), O(r - 2.0f, 1.6f, 0));
            yield return View(n + "2_giris", O(r - 2.05f, 1.62f, -.9f), O(s + 1.4f, 1.2f, -8));
            yield return View(n + "3_tezgah", O((s + r) / 2 - .5f, 1.62f, -5.6f), O((s + r) / 2 - .8f, 1.35f, -11));
            yield return View(n + "4_arka", O(s + 2.0f, 1.62f, -9.6f), O(s + 2.6f, 1.1f, -11.6f));
            yield return View(n + "5_arka2", O(s + 4.6f, 1.62f, -9.7f), O(s + 5.6f, 1.15f, -11.6f));
            yield return View(n + "6_tezgah_ici", O(r - .8f, 1.65f, -9.6f), O(s, 1.0f, -9.6f));
            yield return View(n + "7_vitrin", O(s + .8f, 1.6f, -6.5f), O(s + 2.5f, 1.4f, 0));
            yield return View(n + "8_kasa", O(r - 2.0f, 1.62f, -10.2f), O(r - 2.1f, 1.1f, -8.6f));
            if (grown)
            {
                yield return View(n + "9_merdiven", O(r - 3.4f, 1.62f, -1.2f), O(r - .6f, 1.5f, -5.5f));
                yield return View(n + "a_ust", O(s + .8f, 5.12f, -10.8f), O(r - 1, 4.4f, -2));
                yield return View(n + "b_ustten", O(r - 2.2f, 5.12f, -1.6f), O(r - .7f, 2.4f, -5.5f));
                yield return View(n + "c_yan", O(s + 1.6f, 1.62f, -4), O(v.Shop.Left, 1.2f, -5));
            }
            data.minute = 21.5f * 60;
            yield return View(n + "d_gece", O(-2, 1.65f, 9.0f), O(0, 2.4f, 0));
            yield return View(n + "e_gece_ic", O(r - 2.05f, 1.62f, -.9f), O(s + 1.4f, 1.2f, -8));
            yield return FrameTime("dükkân " + n);
            own.Blackout(true);
            yield return View(n + "f_kesinti", O(r - 2.05f, 1.62f, -.9f), O(s + 1.4f, 1.2f, -8));
        }

        // Bütün eşya ve menü kalemleri, stüdyoda sırayla.
        static IEnumerator Goods()
        {
            var v = Buy(1, 255, 3);
            v.D.decor.items.Clear();
            Runner.Venues.Rebuilt();
            own = OwnShop.Current;
            var stand = Shapes.Root(own.transform, "Sergi");
            for (int page = 0; page * 6 < DecorShop.Items.Length; page++)
            {
                foreach (Transform t in stand) Object.Destroy(t.gameObject);
                for (int i = 0; i < 6 && page * 6 + i < DecorShop.Items.Length; i++)
                {
                    int id = page * 6 + i;
                    var good = DecorShop.Items[id];
                    var body = DecorBody.Make(stand, new DecorItem { id = id, hue = -1, hue2 = -1 });
                    bool wall = good.Mount == DecorMount.Wall;
                    body.transform.localPosition = new(-5.4f + i % 3 * 2.1f, wall ? 1.4f : 0, -3.0f - i / 3 * 2.2f);
                    body.transform.localRotation = Quaternion.Euler(0, 180 + (wall ? 0 : -25), 0);
                }
                yield return View($"d{page}_esya", O(-3.3f, 1.9f, -7.9f), O(-3.3f, .55f, -3.4f));
            }
            foreach (Transform t in stand) Object.Destroy(t.gameObject);
            Shapes.Box(stand, new(-3.3f, .96f, -4), new(1.5f, .04f, .8f), 0x5a3820);
            for (int i = 0; i < VenueMenu.Count - 1; i++) VenueProps.Put(i, 2, stand, new(-3.95f + i % 7 * .22f, .98f, -4.28f + i / 7 * .2f), 180);
            yield return View("d8_menu", O(-3.3f, 1.62f, -4.95f), O(-3.3f, .98f, -4.02f));
            foreach (Transform t in stand) if (t.name != "Kutu") Object.Destroy(t.gameObject);
            Shapes.Box(stand, new(-3.3f, .96f, -4), new(1.5f, .04f, .8f), 0x5a3820);
            for (int i = 0; i < VenueMenu.Count - 1; i++) VenueProps.Put(i, i % 2, stand, new(-3.95f + i % 7 * .22f, .98f, -4.28f + i / 7 * .2f), 180);
            VenueProps.Put(VenueMenu.Hookah, 2, stand, new(-2.2f, 0, -3.6f), 180);
            yield return View("d9_menu", O(-3.1f, 1.62f, -5.1f), O(-3.1f, .9f, -4.02f));
        }
    }
}
