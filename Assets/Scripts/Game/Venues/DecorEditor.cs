using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Okey.Game
{
    /// <summary>
    /// Mekânı döşeme: yürürken bakılan eşya alınıp konur, kuş bakışında fareyle sürüklenir. Eşya yalnız görüntüdür;
    /// yerin uygunluğunu DecorPlan, parasını mekânın kendisi (DecorSite) söyler. Düzenlerken saat durur.
    /// </summary>
    internal sealed partial class DecorEditor : MonoBehaviour
    {
        internal static DecorEditor Current { get; private set; }

        DecorSite site;
        CareerRunner runner;
        Camera sky;                      // kuş bakışı kamera
        Transform mask;                  // kuş bakışında oda dışını örten levhalar
        int level;                       // bakılan kat
        internal bool Bird { get; private set; }

        DecorBody held;                  // elde taşınan
        bool fresh, dragging;            // fresh: henüz parası ödenmedi; dragging: tuş bırakılınca konur
        (float x, float y, float z, float yaw, int level) origin;
        string trouble;                  // konamıyorsa nedeni
        internal DecorBody Picked { get; private set; }  // seçili (kuş bakışı) ya da bakılan (yürürken)
        Transform ring;
        Material ringPaint;
        float sellUntil;
        Vector3 smooth;
        Vector2 pressAt;

        internal static DecorEditor Begin(DecorSite site, CareerRunner runner)
        {
            if (Current || runner.Busy) return null;
            var e = new GameObject("Düzenleme").AddComponent<DecorEditor>();
            Current = e;
            e.site = site;
            e.runner = runner;
            runner.Hold(true);
            runner.Ui.CareerHud();
            runner.Ui.VenueHud(null);
            HouseInteraction.Idle = true;
            HouseHud.Escape = e.Back;
            e.ringPaint = new Material(Bootstrap.Current.unlit);
            e.ring = Shapes.Root(site.Root, "Yer işareti");
            for (int i = 0; i < 4; i++) PlaceKit.Put(e.ring, "Kenar", PlaceKit.Rounded(Vector3.one, .001f), e.ringPaint).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            e.ring.gameObject.SetActive(false);
            e.level = e.Standing();
            e.BuildUi();
            return e;
        }

        /// <summary>Bitirir: elde kalan yerine döner, dükkân yeni hâliyle çalışmaya başlar.</summary>
        internal void Finish()
        {
            if (this != Current) return;
            Cancel();
            ClosePage(true);
            if (Bird) SetBird(false);
            HouseHud.CloseModal();
            Current = null;
            HouseHud.Escape = null;
            HouseInteraction.Idle = false;
            if (ring) Destroy(ring.gameObject);
            Destroy(ringPaint);
            if (canvas) Destroy(canvas.gameObject);
            site.Finish();
            runner.Hold(false);
            runner.MoneyChanged();
            CareerMode.Save();
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Current != this) return;
            // Sahne kapanıyor: kilitleri bırak.
            Current = null;
            HouseHud.Escape = null;
            HouseInteraction.Idle = false;
            if (canvas) Destroy(canvas.gameObject);
        }

        Vector3 Eye => site.Root.InverseTransformPoint(HouseMode.Eye.transform.position);
        int Standing() => Mathf.Clamp(Mathf.FloorToInt((Eye.y - .6f) / site.Storey), 0, site.Levels - 1);

        /// <summary>Denemelerde fare ve klavye dinlenmez; işler doğrudan çağrılır.</summary>
        internal bool Scripted;
        internal Camera Sky => sky;
        internal DecorBody InHand => held;
        internal string Trouble => trouble;

        // ---------- Tuşlar ----------

        // Esc: elde bir şey varsa bırakır, sayfayı kapatır, kuş bakışından iner, sonunda biter.
        void Back()
        {
            if (held) { Cancel(); return; }
            if (page && !(Bird && tab >= 0)) { ClosePage(); return; }
            if (Bird) { SetBird(false); return; }
            Finish();
        }

        void Update()
        {
            if (!site.Root) { Destroy(gameObject); return; }
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys == null || mouse == null || Scripted) { Mark(); return; }
            bool open = page;                                         // imleç serbest mi
            bool over = (Bird || open) && EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            if (keys.vKey.wasPressedThisFrame) { SetBird(!Bird); return; }
            if (keys.qKey.wasPressedThisFrame) { if (!Bird && open) ClosePage(); else { Cancel(); Catalogue(); } return; }
            if (!Bird && open) { Mark(); return; }
            if (Bird) Fly(keys, mouse, over);

            if (!Bird) level = Standing();
            var ray = Bird ? sky.ScreenPointToRay(mouse.position.ReadValue()) : new Ray(HouseMode.Eye.transform.position, HouseMode.Eye.transform.forward);
            if (held) { if (!over || dragging) Follow(ray); }
            else if (!Bird) Pick(Aim(ray));

            float wheel = mouse.scroll.ReadValue().y;
            int turn = keys.rKey.wasPressedThisFrame ? keys.shiftKey.isPressed ? -1 : 1 : !Bird && held && Mathf.Abs(wheel) > .01f ? wheel > 0 ? 1 : -1 : 0;
            if (turn != 0) Turn(turn);
            if (keys.xKey.wasPressedThisFrame || keys.deleteKey.wasPressedThisFrame) Sell();
            if (keys.cKey.wasPressedThisFrame && !held)
            {
                if (Picked) ItemPage(Picked);
                else if (!Bird && site.Faces.Length > 0 && Surface(ray) is { } face) FacePage(face);
            }
            if (mouse.rightButton.wasPressedThisFrame && held) Cancel();
            if (mouse.leftButton.wasPressedThisFrame && !over)
            {
                if (held) { if (!dragging) Drop(keys.shiftKey.isPressed); }
                else if (Bird)
                {
                    var body = Aim(ray);
                    pressAt = mouse.position.ReadValue();
                    if (body) { bool again = Picked == body; Pick(body); if (!again || !page || tab >= 0) ItemPage(body); }
                    else if (Picked) { Pick(null); Catalogue(); }
                }
                else if (Picked) Take(Picked);
            }
            // Kuş bakışında tutup sürüklemek.
            if (Bird && !held && Picked && !over && mouse.leftButton.isPressed && (mouse.position.ReadValue() - pressAt).sqrMagnitude > 64 && Aim(ray) == Picked && !mouse.leftButton.wasPressedThisFrame)
            {
                if (Take(Picked)) dragging = true;
            }
            if (dragging && !mouse.leftButton.isPressed) { dragging = false; if (held && !Drop(false)) Cancel(); }
            Mark();
        }

        // ---------- Bakılan ----------

        internal void Pick(DecorBody body)
        {
            if (Picked == body) return;
            Picked = body;
            sellUntil = 0;
            hintsFor = null;
        }

        /// <summary>Işının ilk değdiği eşya; arada duvar varsa sayılmaz.</summary>
        internal DecorBody Aim(Ray ray)
        {
            float wall = !Bird && Physics.Raycast(ray, out var hit, 6, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance + .25f : 60;
            if (!Bird) wall = Mathf.Min(wall, 5.5f);
            DecorBody best = null;
            foreach (var b in site.Bodies)
            {
                if (!b || b.Item.level != level || b == held) continue;
                var box = Bounds(b);
                var local = new Ray(b.transform.InverseTransformPoint(ray.origin), b.transform.InverseTransformDirection(ray.direction));
                if (!box.IntersectRay(local, out float d) || d > wall) continue;
                // Üstünden bakılan geniş eşya alttakini gizlemesin: yakın olan, eşitse küçük olan.
                if (d < 0) d = 0;
                wall = d;
                best = b;
            }
            return best;
        }

        readonly Dictionary<DecorBody, Bounds> boxes = new();
        Bounds Bounds(DecorBody b)
        {
            if (boxes.TryGetValue(b, out var box)) return box;
            bool first = true;
            var to = b.transform.worldToLocalMatrix;
            foreach (var r in b.GetComponentsInChildren<MeshRenderer>())
            {
                var m = to * r.transform.localToWorldMatrix;
                var l = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(l.center + Vector3.Scale(l.extents, new((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (first) { box = new Bounds(p, Vector3.zero); first = false; } else box.Encapsulate(p);
                }
            }
            box.Expand(.03f);
            return boxes[b] = box;
        }

        // Bakılan yüzey: zemin, duvar, tavan ya da perde.
        DecorFace? Surface(Ray ray)
        {
            if (!Physics.Raycast(ray, out var hit, 9, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
            var n = site.Root.InverseTransformDirection(hit.normal);
            return n.y > .7f ? DecorFace.Floor : n.y < -.7f ? DecorFace.Ceiling : DecorFace.Wall;
        }

        // ---------- Taşıma ----------

        /// <summary>Eşyayı eline alır.</summary>
        internal bool Take(DecorBody body)
        {
            if (site.Busy(body.Item)) { Say("Bu masada müşteri var, kalkmalarını bekle.", true); return false; }
            var i = body.Item;
            origin = (i.x, i.y, i.z, i.yaw, i.level);
            fresh = false;
            Hold(body);
            ScreenSound.Play("tik", .6f);
            return true;
        }

        /// <summary>Katalogdan seçilen eşya, parası konunca ödenmek üzere ele alınır.</summary>
        internal bool Fresh(int id, DecorItem like = null)
        {
            Cancel();
            if (!site.CanBuy(id, out var why)) { Say(why, true); return false; }
            var at = Bird ? new Vector3(sky.transform.localPosition.x, 0, sky.transform.localPosition.z) : Eye + site.Root.InverseTransformDirection(HouseMode.Eye.transform.forward) * 2.4f;
            var item = site.Plan.Place(id, at.x, at.z, level, site.Data.items);
            if (item == null) { Say("Bu katta ona yer kalmadı.", true); return false; }
            if (like != null) (item.hue, item.hue2, item.style) = (like.hue, like.hue2, like.style);
            fresh = true;
            Hold(site.Add(item));
            if (!Bird) ClosePage();
            return true;
        }

        void Hold(DecorBody body)
        {
            held = body;
            Pick(body);
            hintsFor = null;
            trouble = null;
            sayUntil = 0;
            smooth = body.transform.localPosition;
            solids.Clear();
            foreach (var c in body.GetComponentsInChildren<Collider>(true)) if (c.enabled) { solids.Add(c); c.enabled = false; }
        }
        readonly List<Collider> solids = new();  // eldeyken kapanan çarpışmalar

        // Bırakılan eşyanın çarpışması geri gelir.
        void Loose()
        {
            if (!held) return;
            foreach (var c in solids) if (c) c.enabled = true;
            solids.Clear();
            held.transform.localPosition = site.At(held.Item);
            held.transform.localRotation = Quaternion.Euler(0, held.Item.yaw, 0);
            held = null;
            dragging = false;
            hintsFor = null;
        }

        /// <summary>Vazgeçer: yeni eşya kaybolur, eskisi yerine döner.</summary>
        internal void Cancel()
        {
            if (!held) return;
            var body = held;
            if (fresh) { held = null; dragging = false; Pick(null); boxes.Remove(body); site.Remove(body); hintsFor = null; return; }
            var i = body.Item;
            (i.x, i.y, i.z, i.yaw, i.level) = origin;
            Loose();
        }

        /// <summary>Elindekini olduğu yere koyar; yeniyse parası şimdi ödenir. more: aynısından bir tane daha.</summary>
        internal bool Drop(bool more)
        {
            if (!held) return false;
            var body = held;
            var item = body.Item;
            if (!Fits(out var why)) { Say(why, true); return false; }
            if (fresh)
            {
                if (!site.Buy(item, out why)) { Say(why, true); return false; }
                runner.MoneyChanged();
                Money();
                ScreenSound.Play("para", .55f);
                Say($"{DecorShop.Of(item.id).Name} alındı, {ScreenKit.Cash(DecorShop.Of(item.id).Price)}.");
            }
            else ScreenSound.Play("klik", .7f);
            bool again = fresh && more;
            Loose();
            if (again) Fresh(item.id, item);
            else if (Bird) ItemPage(body);
            return true;
        }

        bool Fits(out string why)
        {
            var item = held.Item;
            if (!site.Plan.Fits(item, site.Data.items, out why)) return false;
            // Yürürken eşya oyuncunun üstüne konmaz.
            if (!Bird && DecorShop.Of(item.id).Mount == DecorMount.Floor)
            {
                var g = DecorShop.Of(item.id);
                var p = Quaternion.Euler(0, -item.yaw, 0) * (Eye - new Vector3(item.x, 0, item.z));
                if (Mathf.Abs(p.x) < g.Wide / 2 + .28f && Mathf.Abs(p.z) < g.Deep / 2 + .28f) { why = "Üstünde duruyorsun, biraz geri çekil."; return false; }
            }
            return true;
        }

        internal void Turn(int step)
        {
            var body = held ? held : Picked;
            if (!body || DecorShop.Of(body.Item.id).Mount == DecorMount.Wall) { if (body) Say("Duvardaki eşya duvara göre durur."); return; }
            if (!held && site.Busy(body.Item)) { Say("Bu masada müşteri var.", true); return; }
            float was = body.Item.yaw;
            body.Item.yaw = Mathf.Repeat(was + 15 * step, 360);
            if (!held)
            {
                if (!site.Plan.Fits(body.Item, site.Data.items, out var why)) { body.Item.yaw = was; Say(why, true); return; }
                body.transform.localRotation = Quaternion.Euler(0, body.Item.yaw, 0);
            }
            ScreenSound.Play("tik", .4f);
        }

        /// <summary>Evin parçasını ilk yerine döndürür.</summary>
        internal void Home(DecorBody body)
        {
            Cancel();
            var i = body.Item;
            var was = (i.x, i.z, i.yaw);
            var first = HomePieces.Default(i.id - HomePieces.First);
            (i.x, i.z, i.yaw) = (first.x, first.z, first.yaw);
            if (CareerState.Moved(i) || !site.Plan.Fits(i, site.Data.items, out var why) && why.EndsWith("biniyor."))
            {
                (i.x, i.z, i.yaw) = was;
                Say("Eski yerinde başka eşya var.", true);
                return;
            }
            body.transform.localPosition = site.At(i);
            body.transform.localRotation = Quaternion.Euler(0, i.yaw, 0);
            ScreenSound.Play("klik", .7f);
        }

        /// <summary>Yarı fiyatına geri verir; yanlışlıkla olmasın diye iki kez istenir.</summary>
        internal void Sell()
        {
            var body = held ? held : Picked;
            if (!body) return;
            if (held && fresh) { Cancel(); return; }
            if (HomePieces.Is(body.Item.id)) { Say("Bu evin eşyası, satılmaz. Yerini değiştirebilirsin.", true); return; }
            string name = DecorShop.Of(body.Item.id).Name;
            long back = DecorShop.Resale(body.Item.id);
            if (Time.unscaledTime > sellUntil)
            {
                sellUntil = Time.unscaledTime + 3;
                Say($"{name} yarı fiyatına geri verilir (+{ScreenKit.Cash(back)}). Emin misin? Bir daha X.");
                return;
            }
            if (!site.Sell(body.Item, out var why)) { Say(why, true); return; }
            held = null;
            dragging = false;
            Pick(null);
            boxes.Remove(body);
            site.Remove(body);
            runner.MoneyChanged();
            Money();
            ScreenSound.Play("para", .55f);
            Say($"{name} geri verildi, +{ScreenKit.Cash(back)}.");
            if (page && tab < 0) { if (Bird) Catalogue(); else ClosePage(); }
        }

        // ---------- Yer bulma ----------

        static float Snap(float v) => Mathf.Round(v * 20) / 20;

        /// <summary>Elindeki eşyayı ışının gösterdiği yere götürür.</summary>
        internal void Follow(Ray world)
        {
            var i = held.Item;
            var g = DecorShop.Of(i.id);
            Vector3 o = site.Root.InverseTransformPoint(world.origin), d = site.Root.InverseTransformDirection(world.direction);
            float ground = level * site.Storey;
            // Işının katın zeminine değdiği yer; yukarı bakılıyorsa önünde bir nokta.
            Vector3 at;
            if (d.y < -.03f) at = o + d * ((ground - o.y) / d.y);
            else at = o + new Vector3(d.x, 0, d.z).normalized * 3;
            if (!Bird)
            {
                var off = new Vector3(at.x - o.x, 0, at.z - o.z);
                float reach = Mathf.Clamp(off.magnitude, .9f, 6);
                at = o + (off.sqrMagnitude > .001f ? off.normalized : new Vector3(d.x, 0, d.z).normalized) * reach;
            }
            i.level = level;
            if (g.Mount == DecorMount.Wall) Hang(i, g, o, d, at, ground);
            else
            {
                // Döndürülmüş kutunun yarısı kadar içeride: duvara kendiliğinden yaslanır.
                float a = i.yaw * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(a)), s = Mathf.Abs(Mathf.Sin(a));
                float hx = (g.Wide * c + g.Deep * s) / 2, hz = (g.Wide * s + g.Deep * c) / 2;
                float x = Snap(at.x), z = Snap(at.z), near = float.MaxValue;
                foreach (var f in site.Plan.Floors)
                {
                    if (f.Level != level || f.X1 - f.X0 < hx * 2 || f.Z1 - f.Z0 < hz * 2) continue;
                    float cx = Mathf.Clamp(at.x, f.X0 + hx, f.X1 - hx), cz = Mathf.Clamp(at.z, f.Z0 + hz, f.Z1 - hz), far = (cx - at.x) * (cx - at.x) + (cz - at.z) * (cz - at.z);
                    if (far >= near) continue;
                    near = far;
                    (x, z) = (cx == at.x ? Snap(cx) : cx, cz == at.z ? Snap(cz) : cz);
                }
                (i.x, i.y, i.z) = (x, 0, z);
            }
            bool was = trouble != null;
            trouble = Fits(out var why) ? null : why;
            if (was && trouble == null) sayUntil = 0;
        }

        void Hang(DecorItem i, DecorGood g, Vector3 o, Vector3 d, Vector3 at, float ground)
        {
            WallSpan best = null;
            float near = float.MaxValue, along = 0, y = i.y;
            foreach (var w in site.Plan.Walls)
            {
                if (w.Level != level || w.To - w.From < g.Wide) continue;
                float yaw = w.Yaw * Mathf.Deg2Rad;
                var n = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
                if (Bird)
                {
                    float a = Mathf.Clamp(w.AlongX ? at.x : at.z, w.From, w.To), off = w.AlongX ? at.z - w.At : at.x - w.At, side = (w.AlongX ? at.x : at.z) - a;
                    float far = off * off + side * side;
                    if (far < near) { near = far; best = w; along = a; }
                    continue;
                }
                float facing = Vector3.Dot(d, n);
                if (facing > -.02f) continue;
                float t = ((w.AlongX ? w.At - o.z : w.At - o.x)) / (w.AlongX ? d.z : d.x);
                if (t <= 0 || t >= near) continue;
                var p = o + d * t;
                float q = w.AlongX ? p.x : p.z;
                if (q < w.From - .4f || q > w.To + .4f) continue;
                (near, best, along, y) = (t, w, q, p.y - ground);
            }
            if (best == null) return;
            along = Mathf.Clamp(Snap(along), best.From + g.Wide / 2 + .01f, best.To - g.Wide / 2 - .01f);
            (i.x, i.z, i.yaw) = (best.X(along), best.Z(along), best.Yaw);
            i.y = Mathf.Clamp(Snap(y == 0 ? 1.75f : y), best.Low + g.Deep / 2 - .25f, best.High - g.Deep / 2);
        }

        /// <summary>Kuş bakışında duvardakini yükseltir ya da alçaltır.</summary>
        internal void Lift(float by)
        {
            if (!Picked || held) return;
            var i = Picked.Item;
            float was = i.y;
            i.y = Snap(i.y + by);
            if (!site.Plan.Fits(i, site.Data.items, out var why)) { i.y = was; Say(why, true); return; }
            Picked.transform.localPosition = site.At(i);
        }

        // ---------- Yer işareti ----------

        void Mark()
        {
            var body = held ? held : Picked;
            ring.gameObject.SetActive(body && (held || !page || Bird));
            Hints();
            if (!body) return;
            var i = body.Item;
            var g = DecorShop.Of(i.id);
            if (held)
            {
                var to = site.At(i) + (g.Mount == DecorMount.Wall ? Quaternion.Euler(0, i.yaw, 0) * new Vector3(0, 0, .05f) : new Vector3(0, .05f, 0));
                smooth = Vector3.Lerp(smooth, to, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 22));
                held.transform.localPosition = smooth;
                held.transform.localRotation = Quaternion.Slerp(held.transform.localRotation, Quaternion.Euler(0, i.yaw, 0), 1 - Mathf.Exp(-Time.unscaledDeltaTime * 18));
            }
            bool wall = g.Mount == DecorMount.Wall;
            var c = !held ? new Color(1, .86f, .5f) : trouble == null ? new Color(.36f, 1, .5f) : new Color(1, .32f, .26f);
            float pulse = held ? 1 : .78f + .22f * Mathf.Sin(Time.unscaledTime * 5);
            ringPaint.SetColor("_BaseColor", c * pulse);
            ring.localPosition = site.At(i) + (wall ? Vector3.zero : new Vector3(0, .012f, 0));
            ring.localRotation = Quaternion.Euler(0, i.yaw, 0) * (wall ? Quaternion.Euler(-90, 0, 0) : Quaternion.identity);
            float thick = Bird ? .05f : .028f, w = g.Wide + .06f, h = g.Deep + .06f;
            for (int k = 0; k < 4; k++)
            {
                var t = ring.GetChild(k);
                int s = k % 2 * 2 - 1;
                t.localPosition = k < 2 ? new Vector3(0, .006f, s * h / 2) : new Vector3(s * w / 2, .006f, 0);
                t.localScale = k < 2 ? new Vector3(w + thick, .012f, thick) : new Vector3(thick, .012f, h + thick);
            }
        }

        // ---------- Kuş bakışı ----------

        float zoom = 6;
        Vector2 drag;

        internal void SetBird(bool on)
        {
            if (on == Bird) return;
            Cancel();
            ClosePage(true);
            Bird = on;
            Pick(null);
            var eye = HouseMode.Eye;
            if (on)
            {
                level = Standing();
                if (!sky)
                {
                    sky = new GameObject("Kuş bakışı").AddComponent<Camera>();
                    sky.CopyFrom(eye);
                    sky.transform.SetParent(site.Root, false);
                    sky.orthographic = true;
                    sky.clearFlags = CameraClearFlags.SolidColor;
                    sky.backgroundColor = new Color(.045f, .038f, .034f);
                    var data = sky.GetUniversalAdditionalCameraData();
                    Bootstrap.Current.settings.ApplyGraphics(sky);
                    data.renderPostProcessing = eye.GetUniversalAdditionalCameraData().renderPostProcessing;
                }
                sky.gameObject.SetActive(true);
                eye.enabled = false;
                HouseHud.OpenModal(Back, true);
                Storey(level);
                Catalogue();
            }
            else
            {
                sky.gameObject.SetActive(false);
                eye.enabled = true;
                if (mask) Destroy(mask.gameObject);
                HouseHud.CloseModal();
            }
            Bar();
            hintsFor = null;
        }

        /// <summary>Kuş bakışında bakılan kat.</summary>
        internal void Storey(int to)
        {
            Cancel();
            Pick(null);
            level = to;
            var rooms = site.Rooms(level);
            var all = rooms[0];
            foreach (var r in rooms) all = Rect.MinMaxRect(Mathf.Min(all.xMin, r.xMin), Mathf.Min(all.yMin, r.yMin), Mathf.Max(all.xMax, r.xMax), Mathf.Max(all.yMax, r.yMax));
            // Oda, sağdaki sayfanın solunda kalan alana sığar.
            zoom = Mathf.Max(all.height / 2 + 1.3f, all.width / 2 / (sky.aspect * .70f) + .6f);
            sky.transform.localRotation = Quaternion.Euler(90, 180, 0);
            sky.transform.localPosition = new Vector3(all.center.x - zoom * sky.aspect * .22f, level * site.Storey + site.Cut + 3, all.center.y - .1f);
            // Kamera kesme düzleminin 3 metre üstündedir; tavan ve lambalar yakın düzlemin gerisinde kalır.
            sky.nearClipPlane = 3;
            sky.farClipPlane = 3 + site.Cut + .4f;
            sky.orthographicSize = zoom;
            Cover(rooms);
            Bar();
        }

        // Odaların dışı koyu, duvarların üstü açık renk: mimar çizimi gibi temiz görünür.
        void Cover(IReadOnlyList<Rect> rooms)
        {
            if (mask) Destroy(mask.gameObject);
            mask = Shapes.Root(site.Root, "Kesit");
            float y = level * site.Storey + site.Cut - .01f;
            const float Thick = .20f;
            var xs = new SortedSet<float> { -60, 60 };
            var zs = new SortedSet<float> { -60, 60 };
            foreach (var r in rooms) foreach (float k in new[] { 0, Thick }) { xs.Add(r.xMin - k); xs.Add(r.xMax + k); zs.Add(r.yMin - k); zs.Add(r.yMax + k); }
            var x = new List<float>(xs);
            var z = new List<float>(zs);
            for (int a = 0; a + 1 < x.Count; a++)
                for (int b = 0; b + 1 < z.Count; b++)
                {
                    var mid = new Vector2((x[a] + x[a + 1]) / 2, (z[b] + z[b + 1]) / 2);
                    bool inside = false, edge = false;
                    foreach (var r in rooms)
                    {
                        inside |= r.Contains(mid);
                        edge |= Rect.MinMaxRect(r.xMin - Thick, r.yMin - Thick, r.xMax + Thick, r.yMax + Thick).Contains(mid);
                    }
                    if (inside || x[a + 1] - x[a] < .002f || z[b + 1] - z[b] < .002f) continue;
                    Shapes.Box(mask, new(mid.x, y, mid.y), new(x[a + 1] - x[a] + .004f, .012f, z[b + 1] - z[b] + .004f), edge ? 0x6a5a48 : 0x0f0c0a, true);
                }
        }

        void Fly(Keyboard keys, Mouse mouse, bool over)
        {
            var move = Vector2.zero;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move.y += 1;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move.y -= 1;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) move.x += 1;
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) move.x -= 1;
            var by = move * (Time.unscaledDeltaTime * zoom * 1.1f);
            if (mouse.middleButton.isPressed || mouse.rightButton.isPressed && !held) by -= mouse.delta.ReadValue() * (2 * zoom / Screen.height);
            var p = sky.transform.localPosition + sky.transform.localRotation * new Vector3(by.x, by.y, 0);
            sky.transform.localPosition = new Vector3(Mathf.Clamp(p.x, -16, 16), p.y, Mathf.Clamp(p.z, -18, 6));
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) < .01f || over) return;
            zoom = Mathf.Clamp(zoom * (wheel > 0 ? .88f : 1.14f), 2, 11);
            sky.orthographicSize = zoom;
        }
    }
}
