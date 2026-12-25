using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Patronun kumarhanedeki işleri: kapı levhası, vezne, kasa, sessiz alarm, kameralar, krupiyelik, misafirler, tamir, süpürme.
    internal sealed class PalaceWork : MonoBehaviour
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        Palace palace;
        CareerRunner runner;
        Venue V => palace.V;
        PalaceLife Life => palace.Life;
        Interface Ui => runner.Ui;
        Transform spots, plate;
        AudioSource sound, siren;
        PalaceWatch watch;
        PalaceDeal deal;

        internal PalaceWatch Watch => watch;
        internal PalaceDeal Deal => deal;
        internal bool Working => watch || deal;

        internal static PalaceWork Begin(Palace p, CareerRunner runner)
        {
            var w = p.gameObject.AddComponent<PalaceWork>();
            w.palace = p;
            w.runner = runner;
            w.sound = HouseSounds.Source(Root(p.Live, "Vezne sesi", P(13.8f, 1.2f, -5)));
            w.siren = KiraathanePeople.Source(Root(p.Live, "Alarm", P(0, 4, -4)).gameObject, 40);
            PalaceRadio.Of(p);
            p.Life.Dirty = w.Broom;
            p.Life.VipCame = w.VipCame;
            p.Life.InspectorCame = w.InspectorCame;
            w.Bind();
            return w;
        }

        static HouseInteractable Make(Transform t, System.Func<string> prompt, System.Action use, System.Func<string> blocked = null, System.Func<float> hold = null)
        {
            var a = t.GetComponent<HouseInteractable>();
            if (!a) a = t.gameObject.AddComponent<HouseInteractable>();
            a.DynamicPrompt = prompt;
            a.Use = use;
            a.Blocked = blocked;
            a.Hold = hold;
            return a;
        }

        Transform Spot(string name, Vector3 at, Vector3 size)
        {
            var t = Root(spots, name, at);
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            return t;
        }

        /// <summary>Bina kurulunca ya da eşya değişince bakılan yerleri bağlar.</summary>
        internal void Bind()
        {
            if (spots) Destroy(spots.gameObject);
            spots = Root(palace.Live, "İş yerleri");
            Plate();
            Make(Spot("Vezne", P(13.8f, 1.22f, -5.12f), P(5.3f, .62f, 1.05f)), () => $"Vezneyi boşalt: {Interface.Cash(V.D.till)}", Till, () => V.D.till == 0 ? "Veznede para yok" : null, () => .8f);
            Make(Spot("Kasa", P(16.3f, 1.3f, Palace.VaultAt.z), P(.95f, 2.3f, 2.2f)), () => "Kasayı kilitle", Lock,
                () => V.H.locked ? "Kasa kilitli" : V.RobberyComing || V.Robbed ? null : $"Kasa  ·  bugün {Interface.Cash(V.HouseToday)} bıraktı", () => 1.4f);
            Make(Spot("Sessiz alarm", P(15.55f, 1.0f, -4.9f), P(.42f, .42f, .42f)), () => "Sessiz alarma bas", Alarm,
                () => V.H.alarmed ? "Polis yolda" : V.RobberyComing || V.Robbed ? null : "Sessiz alarm: tehlike anında polisi çağırır");
            Make(Spot("Kamera masası", Palace.Desk + P(0, 1.1f, .5f), P(3.2f, 1.1f, .8f)), () => "Kameralara bak", OpenWatch,
                () => !V.HasGear(VenueGear.Cameras) ? "Kamera sistemi yok. Telefondan “Mekânlarım” sayfasında alabilirsin." : null);
            foreach (var body in palace.Bodies)
            {
                var b = body;
                if (DecorShop.IsGamble(b.Item.id) && b.transform.Find("Krupiye yeri") is { } at)
                {
                    var t = Spot("Krupiyelik", palace.transform.InverseTransformPoint(at.position) + P(0, .95f, 0), P(.95f, 1.9f, .8f));
                    t.localRotation = Quaternion.Inverse(palace.transform.rotation) * at.rotation;
                    Make(t, () => $"Krupiyenin yerine geç: {DecorShop.Items[b.Item.id].Name}", () => OpenDeal(b), () => DealSays(b));
                }
                if (DecorShop.IsMachine(b.Item.id))
                    Make(b.transform, () => $"Tamirciyi çağır: {Interface.Cash(V.H.broken * Venue.RepairPrice)}", Repair, () => Life.Broken(b) ? null : $"Makine payı %{V.H.slotEdge / 10f:0.#}");
            }
        }

        // Kapının iç yanındaki pirinç ayaklı levha.
        void Plate()
        {
            var g = Root(spots, "Açık levhası", P(-4.3f, 0, -1.6f));
            Disc(g, P(0, .02f, 0), .44f, .04f, Palace.Rose).GetComponent<Renderer>().sharedMaterial = Palace.RoseGold;
            Put(g, "Direk", Tube(new[] { P(0, .03f, 0), P(0, 1.16f, 0) }, .022f, 8), Palace.RoseGold);
            plate = HouseRoom.Group(g, "Levha", P(0, 1.42f, 0), V.D.open ? 0 : 180);
            Soft(plate, default, P(.78f, .50f, .05f), .02f, Finish(Palace.Night, .9f));
            foreach (int k in new[] { -1, 1 }) { Soft(plate, P(0, k * .25f, 0), P(.82f, .035f, .07f), .012f, Palace.RoseGold); Soft(plate, P(k * .39f, 0, 0), P(.035f, .52f, .07f), .012f, Palace.RoseGold); }
            // Bir yüzü açık, öteki yüzü kapalı.
            StreetKit.Sign(plate, "AÇIK", P(0, .03f, -.028f), .19f, new Color(.62f, 1, .72f), 0);
            StreetKit.Sign(plate, "hoş geldiniz", P(0, -.13f, -.028f), .07f, new Color(.95f, .86f, .72f), 0);
            StreetKit.Sign(plate, "KAPALI", P(0, .03f, .028f), .17f, new Color(1, .62f, .56f), 180);
            StreetKit.Sign(plate, "yarın bekleriz", P(0, -.13f, .028f), .07f, new Color(.95f, .86f, .72f), 180);
            Make(Spot("Levha", P(-4.3f, 1.2f, -1.6f), P(.9f, 1.3f, .5f)), () => V.D.open ? "Kumarhaneyi kapat" : "Kumarhaneyi aç", Flip);
            StreetKit.Blocker(g, P(0, .7f, 0), P(.42f, 1.4f, .42f));
        }

        void Flip()
        {
            if (!V.Flip(out var why)) { Ui.Toast(why); return; }
            HouseSounds.Play(sound, HouseSounds.Cue.Jingle, .3f);
            Ui.Toast(!V.D.open ? "Kapıyı kapattın. İçeridekiler oyunlarını bitirip çıkar."
                : !V.HasJob(StaffJob.Dealer) ? $"{V.Name} açıldı. Krupiyen yok, masalar boş kalır." : $"{V.Name} açıldı. Işıklar senin için yanıyor.");
            CareerMode.Save();
        }

        void Till()
        {
            long got = V.EmptyTill();
            if (got == 0) return;
            runner.MoneyChanged();
            ScreenSound.Play("para", .6f);
            Ui.Toast($"Vezneden {Interface.Cash(got)} aldın.");
        }

        void Lock()
        {
            if (!V.LockVault()) return;
            HouseSounds.Play(sound, HouseSounds.Cue.Seal, .8f);
            Ui.Toast("Kasanın çarkı döndü, kapı kilitlendi.");
        }

        void Alarm()
        {
            if (!V.Alarm()) return;
            ScreenSound.Play("tik", .7f);
            Ui.Toast("Sessiz alarma bastın. Polis yola çıktı.");
        }

        void Repair()
        {
            if (!V.Repair(out var why)) { Ui.Toast(why); return; }
            runner.MoneyChanged();
            HouseSounds.Play(sound, HouseSounds.Cue.Scrape, .3f);
            Ui.Toast("Tamirci geldi, makineler yeniden çalışıyor.");
        }

        // ---------- Misafirler ----------

        static HouseInteractable Talk(Transform frame, System.Func<string> prompt, System.Action use, System.Func<string> blocked)
        {
            var hit = frame.gameObject.AddComponent<CapsuleCollider>();
            hit.isTrigger = true;
            hit.center = P(0, .95f, 0);
            hit.height = 1.9f;
            hit.radius = .38f;
            return Make(frame, prompt, use, blocked);
        }

        void VipCame(Transform frame)
        {
            string name = V.Vip?.Name ?? "Misafir";
            Talk(frame, () => $"{name} ile ilgilen", () => Ui.HouseVipPanel(V), () => !V.VipInside ? name : V.VipSays == null ? $"{name}  ·  {Mood(V.H.vipMood)}" : null);
        }

        internal static string Mood(int mood) => mood >= 80 ? "keyfi çok yerinde" : mood >= 60 ? "keyfi yerinde" : mood >= 40 ? "idare ediyor" : "canı sıkkın";

        void InspectorCame(Transform frame) => Talk(frame, () => "Denetçiyle konuş", () => Ui.HouseAuditPanel(V), () => V.Audited ? null : "Denetçi");

        // ---------- Kir ----------

        void Broom(Transform spot)
        {
            var box = spot.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = P(0, .06f, 0);
            box.size = P(.75f, .14f, .75f);
            Make(spot, () => "Süpür", () => { Life.Swept(spot); V.Sweep(); HouseSounds.Play(sound, HouseSounds.Cue.Scrape, .12f); }, null, () => 1.3f);
        }

        // ---------- Kameralar ve krupiyelik ----------

        internal void OpenWatch()
        {
            if (Working || runner.Busy || HouseHud.Paused) return;
            watch = PalaceWatch.Open(palace, runner, () => { watch = null; Leave(); });
            Enter(watch.Close);
        }

        string DealSays(DecorBody body) => body.Item.id is not (DecorShop.Blackjack or DecorShop.Roulette or DecorShop.Wheel) ? "Krupiyelik yirmibir, rulet ve çark başında yapılır" : !V.D.open ? "Kumarhane kapalı" : !V.HouseRuns ? "Misafirler akşamüstü gelmeye başlar" : V.Robbed ? "Şimdi sırası değil!" : null;

        internal void OpenDeal(DecorBody body)
        {
            if (Working || runner.Busy || HouseHud.Paused || DealSays(body) != null) return;
            deal = PalaceDeal.Open(palace, runner, body, () => { deal = null; Leave(); });
            Enter(deal.Close);
        }

        void Enter(System.Action back)
        {
            runner.AtWork = true;
            HouseHud.OpenModal(back, true);
            Ui.VenueHud(null);
        }

        void Leave()
        {
            runner.AtWork = false;
            HouseHud.CloseModal();
            CareerMode.Save();
        }

        void OnDisable()
        {
            if (watch) watch.Close();
            if (deal) deal.Close();
            Alarmed(false);
        }

        // ---------- Haberler ----------

        /// <summary>Venue'nün kumarhane haberi: sesini ve görüntüsünü burada bulur.</summary>
        internal void News(int what, string text)
        {
            if (!isActiveAndEnabled) return;
            switch (what)
            {
                case HouseNews.Jackpot: if (V.Present) Life.Jackpot(); break;
                case HouseNews.Vip: if (V.Present) ScreenSound.Play("bildirim", .5f); break;
                case HouseNews.Cheat: if (V.Present) ScreenSound.Play("bildirim", .6f); break;
                case HouseNews.Audit: ScreenSound.Play("zil", .5f); break;
                case HouseNews.Show: if (V.Present) ScreenSound.Play("kazan1", .35f); break;
            }
            if (watch) watch.Say(text);
            if (deal) deal.Say(text);
        }

        bool ringing;
        void Alarmed(bool on)
        {
            if (on == ringing) return;
            ringing = on;
            if (!on) { if (siren) siren.Stop(); if (runner && runner.Ui != null) runner.Ui.CareerAlarm(null); return; }
            siren.clip = MachineSounds.Clip(MachineSounds.Cue.Siren);
            siren.loop = true;
        }

        void Update()
        {
            // Levha döner.
            if (plate) plate.localRotation = Quaternion.RotateTowards(plate.localRotation, Quaternion.Euler(0, V.D.open ? 0 : 180, 0), Time.deltaTime * 320);
            Board();
            bool danger = (V.RobberyComing || V.Robbed) && V.Present;
            Alarmed(danger);
            if (!danger) return;
            siren.volume = V.Robbed && V.H.alarmed ? .22f * KiraathanePeople.Volume : 0;
            if (siren.volume > 0 && !siren.isPlaying) siren.Play();
            string todo = (V.H.locked ? "Kasa kilitli" : "Veznede kasayı kilitle") + "   ·   " + (V.H.alarmed ? "Polis yolda" : "Tezgâhın altındaki sessiz alarma bas");
            Ui.CareerAlarm(V.Robbed ? $"SOYGUN!   ·   {todo}" : $"KAPIDA ŞÜPHELİ ARAÇ   ·   {todo}   ·   {Mathf.Max(0, Mathf.CeilToInt(V.RobberyIn / CareerMode.MinutesPerSecond))} sn");
        }

        // Kamera odasının büyük ekranı: oda boşken durur, içerideyken masaları sırayla gösterir.
        Camera wallEye;
        RenderTexture wall;
        Material wallPaint;
        void Board()
        {
            if (!palace.Wallboard) return;
            var at = palace.transform.InverseTransformPoint(HouseMode.Eye.transform.position);
            bool near = at.x < -Palace.RoomEdge + .3f && at.z > Palace.RoomFront - .5f && at.y < 4 && !watch;
            if (!wall)
            {
                wall = new RenderTexture(640, 360, 24) { antiAliasing = 2, name = "Kamera duvarı" };
                wallPaint = new Material(Bootstrap.Current.unlit) { mainTexture = wall };
                wallPaint.SetTexture("_BaseMap", wall);
                wallPaint.SetColor("_BaseColor", new Color(.86f, .95f, 1));
                wallEye = PalaceWatch.Lens(palace.Live, wall);
                RenderTexture.active = wall;
                GL.Clear(true, true, new Color(.02f, .04f, .07f));
                RenderTexture.active = null;
            }
            if (palace.Wallboard.sharedMaterial != wallPaint) palace.Wallboard.sharedMaterial = wallPaint;
            bool frame = near && Time.frameCount % 6 == 0;
            if (frame)
            {
                var views = PalaceWatch.Views(palace);
                PalaceWatch.Aim(wallEye, views[(int)(Time.time / 5) % views.Count]);
            }
            if (wallEye.enabled != frame) wallEye.enabled = frame;
        }

        void OnDestroy()
        {
            if (wall) wall.Release();
            Destroy(wall);
            Destroy(wallPaint);
        }
    }
}
