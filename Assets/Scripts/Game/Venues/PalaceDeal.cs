using System;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    // Krupiyelik: oyuncu masanın arkasına geçer, kartları açar ya da topu düşürür, her misafire doğru ödemeyi yapar.
    internal sealed class PalaceDeal : MonoBehaviour
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        sealed class Place
        {
            public Vector3 Spot;                             // fiş ve kartların masadaki yeri (masanın yerelinde)
            public RectTransform Tag;
            public Image Face, Rim;
            public Text Name, Sum, Result;
            public Transform Chips;
        }

        Palace palace;
        CareerRunner runner;
        DecorBody body;
        Action closed;
        DealerShift shift;
        RectTransform canvas, calls, ending;
        Image fade, bar;
        Text head, score, say, house;
        Transform set;
        Light lamp;
        readonly Place[] places = new Place[DealerShift.SeatCount];
        readonly List<(Transform t, Vector3 from, Vector3 to, Quaternion turn, float at)> flying = new();
        Vector3 eyeAt;
        Quaternion eyeTurn;
        float dark = 1, left, sayUntil, ready, paused, leaning;
        long tips;
        int right, wrong;
        Venue V => palace.V;

        internal DealerShift Shift => shift;
        internal long Tips => tips;
        internal bool Ready => Time.time >= ready && !ending;

        internal static PalaceDeal Open(Palace palace, CareerRunner runner, DecorBody body, Action closed)
        {
            var root = BigScreen.Canvas("Krupiyelik", 245);
            var d = root.gameObject.AddComponent<PalaceDeal>();
            d.palace = palace;
            d.runner = runner;
            d.body = body;
            d.closed = closed;
            d.canvas = root;
            d.Build();
            return d;
        }

        bool Wheel => body.Item.id is DecorShop.Roulette or DecorShop.Wheel;

        void Build()
        {
            V.Dealing = true;
            V.H.shifts++;
            palace.Life.Mine = body;
            palace.Life.Jump(.8f);
            var eye = HouseMode.Eye.transform;
            (eyeAt, eyeTurn) = (eye.localPosition, eye.localRotation);
            var spot = body.transform.Find("Krupiye yeri");
            eye.position = spot.position + spot.rotation * P(0, 1.80f, -.10f);
            for (int i = 0; i < places.Length; i++)
            {
                var chair = body.Chairs[i % body.Chairs.Count];
                var c = body.transform.InverseTransformPoint(chair.position);
                var mid = body.transform.InverseTransformPoint(spot.position);
                var dir = P(c.x, 0, c.z) - P(mid.x * .4f, 0, .10f);
                places[i] = new Place { Spot = P(mid.x * .4f, 0, .10f) + dir.normalized * (dir.magnitude - .72f) };
            }

            // Masanın üstüne vuran krupiye ışığı; göz de masaya yaklaşır.
            lamp = HouseRoom.Lamp(body.transform, P(0, 2.35f, .15f), 5.2f, new Color(1, .93f, .82f), 5);
            HouseZoom.Seat = 54;

            head = Panel(0, 1, 0, -52, 760, 66, out _);
            head.fontSize = 27;
            var time = ScreenKit.Plate(canvas, 0, 0, 760, 10, new Color(1, 1, 1, .16f), 5);
            Anchor(time.rectTransform, .5f, 1, 0, -96);
            bar = ScreenKit.Plate(time.transform, 0, 0, 760, 10, ScreenKit.Hex("E0B45A"), 5);
            bar.rectTransform.pivot = new Vector2(0, .5f);
            bar.rectTransform.anchoredPosition = new Vector2(-380, 0);
            score = Panel(1, 1, -196, -52, 340, 66, out _);
            house = Panel(.5f, 1, 0, -146, 420, 58, out _);
            house.fontSize = 25;
            house.color = ScreenKit.Hex("FFD98A");
            say = Panel(.5f, 0, 0, 232, 980, 54, out var line);
            line.gameObject.SetActive(false);
            for (int i = 0; i < places.Length; i++) Tag(places[i]);
            calls = ScreenKit.Node(canvas, 0, 0, 10, 10, "Kararlar");
            Anchor(calls, .5f, 0, 0, 96);
            fade = ScreenKit.Plate(canvas, 0, 0, 4000, 3000, Color.black, 0);
            fade.raycastTarget = false;
            set = Shapes.Root(body.transform, "Krupiyelik");
            shift = new DealerShift(Wheel, (int)(V.D.clock * 7) + V.H.shifts * 131, V.H.tier);
            Deal();
            Aim(1);

            Text Panel(float ax, float ay, float x, float y, float w, float h, out Image plate)
            {
                plate = ScreenKit.Plate(canvas, 0, 0, w, h, ScreenKit.Hex("120D0AE8"), 18);
                ScreenKit.Rim(plate.transform, new Color(1, 1, 1, .15f), 18, 1.5f);
                Anchor(plate.rectTransform, ax == 0 ? .5f : ax, ay, x, y);
                return ScreenKit.Txt(plate.transform, "", 0, 0, w - 30, h - 8, 23, Color.white, heavy: true);
            }
        }

        static void Anchor(RectTransform r, float ax, float ay, float x, float y) { r.anchorMin = r.anchorMax = new Vector2(ax, ay); r.anchoredPosition = new Vector2(x, y); }

        void Tag(Place p)
        {
            p.Face = ScreenKit.Plate(canvas, 0, 0, 236, 92, ScreenKit.Hex("17110DEE"), 16);
            p.Tag = p.Face.rectTransform;
            p.Tag.anchorMin = p.Tag.anchorMax = Vector2.zero;
            p.Rim = ScreenKit.Rim(p.Tag, Color.white, 16, 2.5f);
            p.Name = ScreenKit.Txt(p.Tag, "", 0, 24, 214, 32, 21, ScreenKit.Hex("D8C8B0"), TextAnchor.MiddleLeft, true);
            p.Sum = ScreenKit.Txt(p.Tag, "", 0, -14, 214, 44, 27, Color.white, TextAnchor.MiddleLeft, true);
            p.Result = ScreenKit.Txt(p.Tag, "", 0, 0, 214, 80, 22, Color.white, TextAnchor.MiddleRight, true);
        }

        // ---------- El ----------

        void Deal()
        {
            foreach (Transform t in set) Destroy(t.gameObject);
            flying.Clear();
            right = wrong = 0;
            float delay = Time.time + .25f, top = body.Top + .004f;
            var shoe = P(.55f, top + .06f, .42f);
            // Kartlar krupiyeye doğru okunur: masanın yerelinde ters durur.
            var facing = Quaternion.Euler(0, 180, 0);
            void Card(int id, Vector3 at, float scale)
            {
                var c = CardTable.NewCard(set, id, (shoe, facing));
                c.enabled = false;
                c.transform.localScale = Vector3.one * scale;
                c.gameObject.SetActive(false);
                flying.Add((c.transform, shoe, at, facing, delay));
                delay += .13f;
            }
            for (int i = 0; i < places.Length; i++)
            {
                var p = places[i];
                var s = shift.Seats[i];
                p.Chips = Shapes.Root(set, "Bahis", P(p.Spot.x, top, p.Spot.z));
                int high = Mathf.Clamp(2 + s.Bet / Mathf.Max(1, Unit) , 2, 10);
                for (int k = 0; k < high; k++) HouseArt.Put(p.Chips, HouseArt.Of(V), HouseArt.Tone(HouseArt.Of(V), i + (k > 5 ? 2 : 0)), P(k % 2 * .002f, .004f + k * .008f, 0), .058f, .0077f, k * 41 % 360);
                p.Name.text = $"{s.Name}   ·   {ScreenKit.Cash(s.Bet)}";
                p.Result.text = "";
            }
            if (shift.Wheel)
            {
                house.text = "Top dönüyor…";
                var ball = Shapes.Ball(set, P(0, top + .02f, .2f), Vector3.one * .022f, 0xf8f6f0);
                flying.Add((ball, P(-.5f, top + .14f, .3f), P(.1f, top + .012f, .16f), Quaternion.identity, delay));
                delay += 1.1f;
                ScreenSound.Play("top_doner", .5f);
            }
            else
            {
                int most = 0;
                foreach (var s in shift.Seats) most = Mathf.Max(most, s.Cards.Count);
                for (int k = 0; k < Mathf.Max(most, shift.House.Count); k++)
                {
                    for (int i = 0; i < places.Length; i++)
                    {
                        var cards = shift.Seats[i].Cards;
                        if (k >= cards.Count) continue;
                        // Fişin krupiye yanında, hafif kaydırılarak üst üste.
                        var at = places[i].Spot + P(-(k - (cards.Count - 1) / 2f) * .040f, top + k * .0016f - places[i].Spot.y, .125f + k * .004f);
                        Card(cards[k], at, 1.12f);
                    }
                    if (k < shift.House.Count) Card(shift.House[k], P(-(k - (shift.House.Count - 1) / 2f) * .075f, top + k * .0016f, .34f), 1.22f);
                }
                house.text = "Kartlar dağıtılıyor…";
            }
            ready = delay + .35f;
            left = shift.Seconds;
            Calls();
            Refresh();
        }

        int Unit => new[] { 50, 200, 1000, 5000 }[Mathf.Clamp(V.H.tier, 0, 3)];

        void Calls()
        {
            ScreenKit.Wipe(calls);
            var names = shift.Calls;
            float w = names.Length > 4 ? 172 : 218, gap = w + 14;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                var b = ScreenKit.Btn(calls, (i - (names.Length - 1) / 2f) * gap, 0, w, 74, "", ScreenKit.Hex(i == 0 ? "8A2A24" : !shift.Wheel && i == 1 ? "4A5468" : "2F7A4A"), () => Answer(k), 25, 18);
                ScreenKit.Txt(b.transform, names[i], 12, 0, w - 44, 64, 25, Color.white, heavy: true);
                ScreenKit.Txt(b.transform, (i + 1).ToString(), -w / 2 + 22, 18, 30, 26, 18, new Color(1, 1, 1, .62f), heavy: true);
            }
        }

        void Refresh()
        {
            head.text = $"{DecorShop.Items[body.Item.id].Name}   ·   El {shift.Round} / {DealerShift.Rounds}";
            score.text = $"<color=#6FD08A>{shift.Right} doğru</color>   <color=#FF8A7A>{shift.Wrong} yanlış</color>";
            bool open = Ready;
            for (int i = 0; i < places.Length; i++)
            {
                var p = places[i];
                var s = shift.Seats[i];
                bool turn = open && shift.Turn == i, done = s.Given >= 0 || s.Given < -1;
                p.Sum.text = !open ? "" : shift.Wheel ? s.On : s.Total > 21 ? $"{s.Total}  battı" : s.Natural ? "21  doğal" : s.Total.ToString();
                p.Rim.color = turn ? ScreenKit.Hex("FFD24A") : new Color(1, 1, 1, .16f);
                p.Face.color = ScreenKit.Hex(turn ? "3A2A16F6" : done ? "17110DB0" : "17110DEE");
                if (done) p.Result.text = s.Given == s.Right ? "<color=#6FD08A>✓</color>" : $"<color=#FF8A7A>{shift.Calls[s.Right]}</color>";
            }
            if (open) house.text = shift.Wheel ? shift.Number == 0 ? "0   YEŞİL" : $"{shift.Number}   {(DealerShift.Red(shift.Number) ? "KIRMIZI" : "SİYAH")}" : shift.HouseTotal > 21 ? $"Kasa {shift.HouseTotal}, battı" : $"Kasa {shift.HouseTotal}";
        }

        internal void Answer(int call)
        {
            int seat = shift.Turn;
            if (!Ready || seat < 0 || call >= shift.Calls.Length || paused > 0) return;
            bool good = shift.Answer(seat, call);
            if (good) right++; else wrong++;
            ScreenSound.Play(good ? "para" : "hata", good ? .5f : .55f);
            Move(seat);
            if (shift.Settled) Settle();
            Refresh();
        }

        // Alınan fiş krupiyeye gelir, ödenen fişin yanına yenisi konur.
        void Move(int seat)
        {
            var s = shift.Seats[seat];
            var p = places[seat];
            var at = p.Chips.localPosition;
            if (s.Right == DealerShift.Take) { flying.Add((p.Chips, at, P(-.3f, at.y, .55f), Quaternion.identity, Time.time)); return; }
            if (!shift.Wheel && s.Right == DealerShift.Push) return;
            var pay = Shapes.Root(set, "Ödeme", P(-.3f, at.y, .55f));
            for (int k = 0; k < 7; k++) HouseArt.Put(pay, HouseArt.Of(V), HouseArt.Tone(HouseArt.Of(V), seat + 1), P(0, .004f + k * .008f, 0), .058f, .0077f, k * 41 % 360);
            flying.Add((pay, pay.localPosition, at + P(-.075f, 0, 0), Quaternion.identity, Time.time));
        }

        void Settle()
        {
            long tip = V.DealtHand(right, wrong);
            tips += tip;
            runner.MoneyChanged();
            paused = 1.7f;
            Say(wrong == 0 ? $"Kusursuz el! Bahşiş {ScreenKit.Cash(tip)}" : right == 0 ? "Bu el hiç tutmadı. Misafirler söyleniyor." : $"{right} doğru, {wrong} yanlış. Bahşiş {ScreenKit.Cash(tip)}");
        }

        internal void Say(string text)
        {
            if (string.IsNullOrEmpty(text) || !say) return;
            say.text = text;
            sayUntil = Time.unscaledTime + 3.4f;
        }

        // ---------- Kare kare ----------

        void Aim(float ease)
        {
            var eye = HouseMode.Eye.transform;
            var spot = body.transform.Find("Krupiye yeri");
            leaning = Mathf.Lerp(leaning, shift.Turn < 0 ? 0 : places[shift.Turn].Spot.x, 1 - Mathf.Exp(-Time.deltaTime * 2.5f));
            var to = body.transform.TransformPoint(P(leaning * .28f, body.Top - .02f, -.24f));
            var want = Quaternion.LookRotation(to - eye.position);
            eye.rotation = ease >= 1 ? want : Quaternion.Slerp(eye.rotation, want, 1 - Mathf.Exp(-Time.deltaTime * 6));
        }

        void Update()
        {
            if (!palace || !palace.isActiveAndEnabled || !body) { Close(); return; }
            dark = Mathf.MoveTowards(dark, 0, Time.unscaledDeltaTime * 1.7f);
            fade.color = new Color(0, 0, 0, dark);
            Aim(0);
            Fly();
            var cam = HouseMode.Eye;
            foreach (var p in places)
            {
                // Künye, oturanın önünde masanın kenarında durur.
                var v = cam.WorldToViewportPoint(body.transform.TransformPoint(P(p.Spot.x * 1.13f, body.Top + .02f, p.Spot.z - .20f)));
                p.Tag.anchoredPosition = new Vector2(Mathf.Clamp(v.x, .08f, .92f) * canvas.rect.width, Mathf.Clamp(v.y, .2f, .80f) * canvas.rect.height + 40);
            }
            Spread();
            var line = say.transform.parent.gameObject;
            if (line.activeSelf != Time.unscaledTime < sayUntil) line.SetActive(Time.unscaledTime < sayUntil);
            if (ending) return;
            if (V.Robbed || !V.HouseRuns) { Finish(); return; }
            if (!Ready) return;
            if (house.text.EndsWith("…")) { Refresh(); if (shift.Wheel) ScreenSound.Play("top_duser", .5f); }
            if (paused > 0)
            {
                paused -= Time.deltaTime;
                if (paused > 0) return;
                if (shift.Next()) Deal(); else Finish();
                return;
            }
            left -= Time.deltaTime;
            float part = Mathf.Clamp01(left / shift.Seconds);
            bar.rectTransform.sizeDelta = new Vector2(760 * part, 10);
            bar.color = part < .25f ? ScreenKit.Hex("FF6A55") : ScreenKit.Hex("E0B45A");
            if (left <= 0)
            {
                int missed = 0;
                for (int i = 0; i < DealerShift.SeatCount; i++) if (shift.Seats[i].Given < 0) missed++;
                wrong += missed;
                shift.TimeOut();
                ScreenSound.Play("hata", .6f);
                Settle();
                Say(missed == 1 ? "Süre bitti, bir misafirin ödemesi kaldı." : $"Süre bitti, {missed} misafirin ödemesi kaldı.");
                Refresh();
                return;
            }
            var keys = Keyboard.current;
            if (keys == null || Scripted) return;
            for (int i = 0; i < shift.Calls.Length; i++) if (keys[Key.Digit1 + i].wasPressedThisFrame || keys[Key.Numpad1 + i].wasPressedThisFrame) { Answer(i); return; }
        }
        internal bool Scripted;

        // Künyeler soldan sağa dizilir, birbirine değenler iki yana açılır.
        void Spread()
        {
            const float Gap = 250;
            System.Array.Copy(places, order, places.Length);
            System.Array.Sort(order, (a, b) => a.Tag.anchoredPosition.x.CompareTo(b.Tag.anchoredPosition.x));
            for (int pass = 0; pass < 8; pass++)
                for (int i = 0; i + 1 < order.Length; i++)
                {
                    var (a, b) = (order[i].Tag.anchoredPosition, order[i + 1].Tag.anchoredPosition);
                    float need = Gap - (b.x - a.x);
                    if (need <= 0 || Mathf.Abs(a.y - b.y) > 100) continue;
                    order[i].Tag.anchoredPosition = a + Vector2.left * need / 2;
                    order[i + 1].Tag.anchoredPosition = b + Vector2.right * need / 2;
                }
        }
        readonly Place[] order = new Place[DealerShift.SeatCount];

        void Fly()
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var (t, from, to, turn, at) = flying[i];
                if (!t) { flying.RemoveAt(i); continue; }
                float k = (Time.time - at) / .32f;
                if (k < 0) continue;
                if (!t.gameObject.activeSelf) { t.gameObject.SetActive(true); if (!shift.Wheel) ScreenSound.Play("kart", .35f); }
                float u = ScreenKit.Out(Mathf.Clamp01(k));
                t.localPosition = Vector3.Lerp(from, to, u) + Vector3.up * (.05f * Mathf.Sin(u * Mathf.PI));
                t.localRotation = turn;
                if (k >= 1) flying.RemoveAt(i);
            }
        }

        // ---------- Bitiş ----------

        void Finish()
        {
            if (ending) return;
            ScreenKit.Wipe(calls);
            foreach (var p in places) p.Tag.gameObject.SetActive(false);
            var card = ScreenKit.Plate(canvas, 0, 0, 620, 380, ScreenKit.Hex("17110DF6"), 24);
            card.raycastTarget = true;
            ScreenKit.Rim(card.transform, ScreenKit.Hex("E0B45A88"), 24, 2);
            ending = card.rectTransform;
            int all = Mathf.Max(1, shift.Right + shift.Wrong);
            string grade = shift.Wrong == 0 ? "Usta krupiye" : shift.Right >= all * .8f ? "Eli hızlı" : shift.Right >= all * .5f ? "Çırak" : "Masa seni bekliyor";
            ScreenKit.Txt(ending, "Vardiya bitti", 0, 144, 560, 44, 32, ScreenKit.Hex("E0B45A"), heavy: true);
            ScreenKit.Txt(ending, grade, 0, 96, 560, 40, 27, Color.white, heavy: true);
            void Row(float y, string a, string b, string tone)
            {
                ScreenKit.Txt(ending, a, 0, y, 460, 36, 23, ScreenKit.Hex("C4B49C"), TextAnchor.MiddleLeft);
                ScreenKit.Txt(ending, b, 0, y, 460, 36, 25, ScreenKit.Hex(tone), TextAnchor.MiddleRight, true);
            }
            Row(44, "Doğru ödeme", $"{shift.Right} / {all}", "FFFFFF");
            Row(4, "Bahşiş", ScreenKit.Cash(tips), "6FD08A");
            Row(-36, "Salonun namı", V.TrustName, "FFFFFF");
            bool more = V.HouseRuns && !V.Robbed;
            if (more) ScreenKit.Btn(ending, -148, -122, 270, 62, "Bir vardiya daha", ScreenKit.Hex("2F7A4A"), Again, 24, 16);
            ScreenKit.Btn(ending, more ? 148 : 0, -122, 230, 62, "Masadan kalk", ScreenKit.Hex("4A3828"), Close, 24, 16).Sound = "kapat";
            ScreenSound.Play(shift.Wrong == 0 ? "kazan2" : "kazan1", .6f);
        }

        internal void Again()
        {
            Destroy(ending.gameObject);
            ending = null;
            foreach (var p in places) p.Tag.gameObject.SetActive(true);
            tips = 0;
            V.H.shifts++;
            shift = new DealerShift(Wheel, (int)(V.D.clock * 7) + V.H.shifts * 131, V.H.tier);
            Deal();
        }

        internal void Close()
        {
            if (!this || closed == null) return;
            var done = closed;
            closed = null;
            V.Dealing = false;
            if (set) Destroy(set.gameObject);
            if (lamp) Destroy(lamp.gameObject);
            HouseZoom.Seat = 0;
            if (palace && palace.Life) { palace.Life.Mine = null; palace.Life.Jump(.3f); }
            var eye = HouseMode.Eye ? HouseMode.Eye.transform : null;
            if (eye) { eye.localPosition = eyeAt; eye.localRotation = eyeTurn; }
            Destroy(gameObject);
            done();
        }
    }
}
