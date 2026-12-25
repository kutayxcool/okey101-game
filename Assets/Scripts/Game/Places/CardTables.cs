using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using Okey.Core.Casino;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Krupiyeli kart masaları: bakara, üç kart poker, kart savaşı. Yarım ay masada ortadaki sandalyeye oturulur;
    // kartlar, fişler ve krupiye gerçektir, bahis yerleri çuhaya basılı ışıklı alanlardır (bakıp tıklanır).
    internal abstract class DealerTable : CasinoMachine
    {
        protected const float Felt = CardTable.Felt;
        protected const float Big = 1.75f; // kart ve fişler oturduğu yerden rahat okunsun
        DealerFigure dealer;
        readonly List<CardMotion> cards = new();
        readonly List<Transform> piles = new();
        readonly List<TextMesh> plates = new();

        protected override int[] Bets => CareerState.TableBets;
        protected override int Minutes => 3;
        internal override string Running => "Kartlar dağıtılıyor…";
        internal override float Sight => 7;
        protected override string Action => "Dağıt";

        internal static T Build<T>(Transform p, CareerRunner runner, HouseLayout layout, string title, Vector3 at, float yaw, int cloth) where T : DealerTable
        {
            var g = Group(p, title, at, yaw);
            var m = g.gameObject.AddComponent<T>();
            var body = Root(g, "Gövde");
            Room.CasinoTop(body, 2);
            foreach (var hit in body.GetComponentsInChildren<Hit>(true)) DestroyImmediate(hit.gameObject);
            Print(body, title, cloth);
            // Kart kutusu ve kullanılmış kart tepsisi.
            Soft(body, new(.62f, Felt + .06f, .42f), new(.17f, .12f, .28f), .02f, Finish(0x14161c, .8f), "Kart kutusu").localEulerAngles = new(0, 24, 0);
            Soft(body, new(.565f, Felt + .035f, .285f), new(.13f, .05f, .04f), .012f, Gold, "Ağız").localEulerAngles = new(0, 24, 0);
            Soft(body, new(-.62f, Felt + .02f, .42f), new(.16f, .035f, .22f), .012f, Finish(0x14161c, .8f), "Tepsi").localEulerAngles = new(0, -20, 0);
            // Krupiyenin fiş tepsisi.
            Soft(body, new(0, Felt + .012f, .60f), new(.62f, .022f, .16f), .010f, Finish(0x2a1a10, .5f), "Fiş tepsisi");
            int[] tones = { 0xe8e4d8, 0xa01822, 0x1f3f8a, 0x14603c, 0x16161a, 0xc8952a };
            for (int i = 0; i < 6; i++)
                for (int k = 0; k < 9; k++)
                    Disc(body, new(-.25f + i * .1f, Felt + .040f, .54f + k * .0135f), .062f, .0118f, tones[i]).localEulerAngles = new(90, 0, 0);
            Weld(body, 0);
            Transform mine = null;
            foreach (float a in new[] { 0f, -56f, 56f })
            {
                var c = SalonChair(g, Quaternion.Euler(0, a, 0) * new Vector3(0, 0, -1.80f), a, .47f, 0xece2cc, 0x101014);
                if (a != 0) continue;
                mine = c;
                var hit = c.gameObject.AddComponent<BoxCollider>();
                hit.isTrigger = true;
                hit.center = new(0, .8f, .3f);
                hit.size = new(.9f, 1.6f, 1.2f);
            }
            m.dealer = DealerFigure.Create(g, new(0, 0, TableLayout.HalfMoonChord + .30f), 180, title.Length % 3 switch { 0 => 1, 1 => 3, _ => 7 }, 1);
            m.dealer?.Dress(Cosmetics.Set(0, Cosmetics.Slot.Outfit, 4));
            m.dealer?.Rest(new(.22f, .93f, .36f));
            m.Screen = new MachineScreen(g, new(0, Felt + .0035f, -.40f), new(90, 0, 0), 1.30f, 1300, 420, 0);
            m.Screen.Root.GetComponentInChildren<Image>().enabled = false;
            m.Draw();
            m.Setup(runner, CareerVenue.RiskRich, title, layout, mine, new(0, 1.60f, -1.34f), new(0, Felt, .12f));
            m.Display();
            m.Near(false);
            StreetKit.Blocker(g, new(0, .5f, -.1f), new(2.4f, 1, 1.7f));
            return m;
        }

        static void Print(Transform p, string title, int cloth)
        {
            var arc = new List<Vector3>();
            for (int i = 0; i <= 40; i++) arc.Add(Quaternion.Euler(0, -72 + i * 3.6f, 0) * new Vector3(0, Felt + .001f, -.93f));
            Put(p, "Çizgi", Tube(arc, .003f, 5), Finish(0xe8c668, .4f));
            var tm = StreetKit.Sign(p, title.ToUpper(new System.Globalization.CultureInfo("tr-TR")), new(0, Felt + .002f, .455f), .07f, new Color(.96f, .85f, .48f));
            tm.transform.localEulerAngles = new(90, 0, 0);
        }

        protected override float Fov => 55;
        protected abstract void Draw();

        // ---------- Kart ve fiş ----------

        /// <summary>Kutudan verilen yere bir kart uçar. id &lt; 0 ise arkası üsttedir.</summary>
        protected CardMotion Give(int id, Vector3 at, float yaw = 0)
        {
            var spawn = (new Vector3(.54f, Felt + .06f, .25f), Quaternion.Euler(0, 200, 180));
            var c = CardTable.NewCard(transform, id, spawn);
            c.transform.localScale = Vector3.one * Big;
            c.FlyTo(at + Vector3.up * (Felt + .004f + cards.Count * .0006f), Quaternion.Euler(0, yaw, 0), Big, .34f, .10f);
            cards.Add(c);
            dealer?.Reach(new(at.x * .6f, Felt + .12f, Mathf.Max(.25f, at.z)), .34f);
            if (Bootstrap.Current?.settings != null) Sound.PlayOneShot(CardTable.FlickClip, .5f * Bootstrap.Current.settings.sfxVolume);
            return c;
        }

        /// <summary>Kapalı kart yerinde açılır.</summary>
        protected void Open(ref CardMotion c, int id, float yaw = 0)
        {
            var at = c.transform.localPosition;
            int i = cards.IndexOf(c);
            Destroy(c.gameObject);
            c = CardTable.NewCard(transform, id, (at, Quaternion.Euler(0, 0, 178)));
            c.transform.localScale = Vector3.one * Big;
            c.FlyTo(at, Quaternion.Euler(0, yaw, 0), Big, .30f, .09f);
            cards[i] = c;
            dealer?.Reach(at + Vector3.up * .10f, .3f);
            if (Bootstrap.Current?.settings != null) Sound.PlayOneShot(CardTable.FlickClip, .5f * Bootstrap.Current.settings.sfxVolume);
        }

        protected Transform Pile(Vector3 at, int amount)
        {
            var t = CasinoTable.BuildStack(transform, at + Vector3.up * (Felt + .005f), Quaternion.identity, amount, true);
            t.localScale = Vector3.one * 1.35f;
            piles.Add(t);
            return t;
        }

        protected void Plate(string text, Vector3 at, Color ink)
        {
            var tm = StreetKit.Sign(transform, text, at + Vector3.up * (Felt + .05f), .070f, ink);
            tm.transform.localEulerAngles = new(48, 0, 0);
            plates.Add(tm);
        }

        protected void Clear()
        {
            foreach (var c in cards) if (c) c.Retire((new Vector3(-.62f, Felt + .05f, .42f), Quaternion.identity));
            foreach (var t in piles) if (t) Destroy(t.gameObject);
            foreach (var t in plates) if (t) Destroy(t.gameObject);
            cards.Clear();
            piles.Clear();
            plates.Clear();
        }

        protected void Unplate()
        {
            foreach (var t in plates) if (t) Destroy(t.gameObject);
            plates.Clear();
        }

        /// <summary>Kazanan fişler krupiyenin tepsisinden bahsin yanına kayar, kaybedenler tepsiye çekilir.</summary>
        protected IEnumerator Settle(int bet, int prize)
        {
            var from = piles.ConvertAll(t => t.localPosition);
            Vector3 tray = new(0, Felt + .03f, .56f);
            Transform won = prize > bet ? CasinoTable.BuildStack(transform, tray, Quaternion.identity, prize - bet, true) : null;
            if (won) { won.localScale = Vector3.one * 1.35f; piles.Add(won); }
            dealer?.Reach(new(0, Felt + .12f, .2f), .7f);
            var goal = piles.Count > 1 && from.Count > 0 ? from[0] + new Vector3(.17f, 0, .06f) : new Vector3(.2f, Felt + .005f, -.42f);
            for (float t = 0; t < .55f; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0, 1, t / .55f);
                if (won) won.localPosition = Vector3.Lerp(tray, goal, u);
                if (prize == 0) for (int i = 0; i < from.Count; i++) piles[i].localPosition = Vector3.Lerp(from[i], tray, u);
                yield return null;
            }
            if (prize == 0) { foreach (var t in piles) Destroy(t.gameObject); piles.Clear(); }
        }

        protected virtual void Update()
        {
            if (dealer == null || !HouseMode.Eye) return;
            var eye = transform.InverseTransformPoint(HouseMode.Eye.transform.position);
            if (eye.sqrMagnitude > 18 * 18) return;
            dealer.LookAt(eye.sqrMagnitude < 16 ? eye : new(Mathf.Sin(Time.time * .3f), 1.1f, -1.2f));
            dealer.Tick(Time.deltaTime);
        }

        // ---------- Oturum ----------

        protected override void Seated() => S.SitAtTable();

        protected override void Leaving()
        {
            Clear();
            int fame = S.LeaveTable(out long net);
            CareerMode.Save();
            Runner.MoneyChanged();
            if (net != 0) Runner.Ui.Toast((net > 0 ? $"Masadan {Interface.Cash(net)} kârla kalktın." : $"Masada {Interface.Cash(-net)} bıraktın.") + (fame > 0 ? $" Ün +{fame}." : ""));
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            foreach (var c in cards) if (c) Destroy(c.gameObject);
            cards.Clear();
            Clear();
        }
    }

    // ---------- Bakara ----------

    internal sealed class BaccaratTable : DealerTable
    {
        Baccarat game;
        BaccaratSide side = BaccaratSide.Player;
        readonly Image[] zones = new Image[3];
        static readonly string[] Names = { "OYUNCU", "BANKA", "BERABERE" };
        static readonly int[] Tones = { 0x1d4c9c, 0xa01826, 0x14703f };
        static readonly float[] Xs = { -.42f, .42f, 0 };

        internal override string Keys => "[↑] [↓] ya da tıkla: tarafını seç     [Boşluk] Dağıt     [←] [→] Bahis     [E] Kalk";

        protected override void Draw()
        {
            game = new Baccarat(Luck);
            string[] pays = { "1'e 1", "1'e 0,95", "8'e 1" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                zones[i] = Screen.Button(null, Xs[i] * 1000, -30, i == 2 ? 330 : 440, 190, Tones[i], () => Pick(k), 30, 0xffffff, () => Idle);
                Screen.Rim(zones[i].transform, 0, 0, i == 2 ? 330 : 440, 190, 0xf0cf74, 10, 3);
                Screen.Text(zones[i].transform, Names[i], 0, -44, 44, 420, 0xffffff);
                Screen.Text(zones[i].transform, pays[i], 0, -80, 24, 420, 0xffe6a8);
            }
        }

        internal void Pick(int i)
        {
            if (!Idle) return;
            side = (BaccaratSide)i;
            Clear();
            MachineSounds.Play(Sound, MachineSounds.Cue.Click);
            Changed();
        }

        protected override bool Extra(Keyboard keys)
        {
            // Soldan sağa: oyuncu, berabere, banka.
            int[] order = { 0, 2, 1 };
            int at = System.Array.IndexOf(order, (int)side);
            int step = keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame ? 1 : keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame ? 2 : 0;
            if (step == 0) return false;
            Pick(order[(at + step) % 3]);
            return true;
        }

        protected override void Display()
        {
            for (int i = 0; i < 3; i++)
                Screen.Tint(zones[i], i == (int)side ? Tones[i] : (Tones[i] >> 1) & 0x7f7f7f);
        }

        protected override IEnumerator Round(int bet)
        {
            Clear();
            Pile(new(Xs[(int)side], 0, -.38f), bet);
            var result = game.Deal();
            const float Z = .13f, D = .15f;
            Vector3 Spot(bool bank, int i) => i < 2 ? new(bank ? .20f + i * D : -.35f + i * D, 0, Z) : new(bank ? .53f : -.53f, 0, Z);
            for (int i = 0; i < 2; i++)
            {
                Give(game.Player[i], Spot(false, i));
                yield return new WaitForSeconds(.36f);
                Give(game.Banker[i], Spot(true, i));
                yield return new WaitForSeconds(.36f);
            }
            void Totals(int n)
            {
                Unplate();
                Plate(Baccarat.Total(game.Player.GetRange(0, Mathf.Min(n, game.Player.Count))).ToString(), new(-.275f, 0, Z + .15f), new Color(.62f, .80f, 1));
                Plate(Baccarat.Total(game.Banker.GetRange(0, Mathf.Min(n, game.Banker.Count))).ToString(), new(.275f, 0, Z + .15f), new Color(1, .62f, .58f));
            }
            Totals(2);
            yield return new WaitForSeconds(.55f);
            if (game.Player.Count > 2) { Give(game.Player[2], Spot(false, 2), 90); yield return new WaitForSeconds(.55f); }
            if (game.Banker.Count > 2) { Give(game.Banker[2], Spot(true, 2), 90); yield return new WaitForSeconds(.55f); }
            Totals(3);
            int prize = Baccarat.Prize(side, result, bet);
            string name = result == BaccaratSide.Tie ? "Berabere" : result == BaccaratSide.Player ? "Oyuncu kazandı" : "Banka kazandı";
            Prize(bet, prize, prize > bet ? $"{name}: {Interface.Cash(prize)}" : prize > 0 ? $"{name}, bahsin geri geldi" : name);
            yield return Settle(bet, prize);
        }
    }

    // ---------- Üç kart poker ----------

    internal sealed class ThreeCardTable : DealerTable
    {
        ThreeCardPoker game;
        Image play, fold;
        int answer; // 0 bekliyor, 1 devam, 2 kaç
        bool asking;

        internal override string Running => asking ? "[1] Devam (bir o kadar daha)     [2] Kaç" : base.Running;

        protected override void Draw()
        {
            game = new ThreeCardPoker(Luck);
            var pot = Screen.Box(Screen.Root, -430, -20, 250, 200, 0x0c4a34, 24);
            Screen.Rim(pot.transform, 0, 0, 250, 200, 0xf0cf74, 24, 3);
            Screen.Text(pot.transform, "BAHİS", 0, -76, 30, 240, 0xffe6a8);
            play = Screen.Button("DEVAM", 430, 34, 270, 92, 0x1f8f50, () => Reply(1), 38, 0xffffff, () => asking);
            fold = Screen.Button("KAÇ", 430, -74, 270, 92, 0x9a2430, () => Reply(2), 38, 0xffffff, () => asking);
        }

        internal void Reply(int a) { if (asking) answer = a; }

        protected override void During(Keyboard keys, bool click)
        {
            base.During(keys, click);
            if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Reply(1);
            if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) Reply(2);
        }

        protected override void Display()
        {
            Screen.Tint(play, asking ? 0x1f8f50 : 0x123a28);
            Screen.Tint(fold, asking ? 0x9a2430 : 0x3a1620);
        }

        protected override IEnumerator Round(int bet)
        {
            Clear();
            Pile(new(-.43f, 0, -.38f), bet);
            game.Deal();
            var house = new CardMotion[3];
            for (int i = 0; i < 3; i++)
            {
                Give(game.Mine[i], new((i - 1) * .15f, 0, -.36f));
                yield return new WaitForSeconds(.30f);
                house[i] = Give(-1, new((i - 1) * .15f, 0, .15f));
                yield return new WaitForSeconds(.30f);
            }
            int mine = ThreeCardPoker.Score(game.Mine);
            Plate(ThreeCardPoker.Names[ThreeCardPoker.Kind(mine)], new(0, 0, -.19f), new Color(.70f, 1, .78f));
            asking = true;
            answer = S.Purse < bet ? 2 : 0;
            Say(S.Purse < bet ? "Devam etmeye fişin yetmiyor" : "Devam mı, kaçmak mı?");
            while (answer == 0) yield return null;
            asking = false;
            if (answer == 1 && !PayMore(bet)) answer = 2;
            Say("");
            if (answer == 2)
            {
                Prize(bet, 0, "Kaçtın, bahsin krupiyenin");
                yield return Settle(bet, 0);
                yield break;
            }
            Pile(new(-.26f, 0, -.52f), bet);
            for (int i = 0; i < 3; i++) { Open(ref house[i], game.House[i]); yield return new WaitForSeconds(.32f); }
            int theirs = ThreeCardPoker.Score(game.House), prize = game.Prize(bet);
            bool opens = ThreeCardPoker.Qualifies(theirs);
            Plate(ThreeCardPoker.Names[ThreeCardPoker.Kind(theirs)], new(0, 0, .29f), new Color(1, .74f, .62f));
            yield return new WaitForSeconds(.4f);
            Prize(bet * 2, prize, !opens ? $"Krupiye açamadı: {Interface.Cash(prize)}" : prize > bet * 2 ? $"Elin üstün: {Interface.Cash(prize)}" : prize > 0 ? $"{Interface.Cash(prize)} geri geldi" : "Krupiyenin eli üstün");
            yield return Settle(bet * 2, prize);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            asking = false;
        }
    }

    // ---------- Kart savaşı ----------

    internal sealed class WarTable : DealerTable
    {
        CardWar game;
        Image fight, quit;
        int answer;
        bool asking;

        internal override string Running => asking ? "Eşit!   [1] Savaş (bir o kadar daha)     [2] Yarısıyla çekil" : base.Running;

        protected override void Draw()
        {
            game = new CardWar(Luck);
            var pot = Screen.Box(Screen.Root, -430, -20, 250, 200, 0x3a1050, 24);
            Screen.Rim(pot.transform, 0, 0, 250, 200, 0xf0cf74, 24, 3);
            Screen.Text(pot.transform, "BAHİS", 0, -76, 30, 240, 0xffe6a8);
            fight = Screen.Button("SAVAŞ", 430, 34, 270, 92, 0x9a2430, () => Reply(1), 38, 0xffffff, () => asking);
            quit = Screen.Button("ÇEKİL", 430, -74, 270, 92, 0x34507a, () => Reply(2), 38, 0xffffff, () => asking);
        }

        internal void Reply(int a) { if (asking) answer = a; }

        protected override void During(Keyboard keys, bool click)
        {
            base.During(keys, click);
            if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Reply(1);
            if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) Reply(2);
        }

        protected override void Display()
        {
            Screen.Tint(fight, asking ? 0x9a2430 : 0x3a1620);
            Screen.Tint(quit, asking ? 0x34507a : 0x16202f);
        }

        protected override IEnumerator Round(int bet)
        {
            Clear();
            Pile(new(-.43f, 0, -.38f), bet);
            game.Deal();
            Give(game.Mine, new(0, 0, -.36f));
            yield return new WaitForSeconds(.5f);
            Give(game.House, new(0, 0, .15f));
            yield return new WaitForSeconds(.6f);
            if (!game.Tied)
            {
                int won = game.Prize(bet);
                Prize(bet, won, won > 0 ? $"Kartın büyük: {Interface.Cash(won)}" : "Krupiyenin kartı büyük");
                yield return Settle(bet, won);
                yield break;
            }
            Plate("EŞİT!", new(0, 0, -.12f), new Color(1, .86f, .4f));
            asking = true;
            answer = S.Purse < bet ? 2 : 0;
            Say(answer == 2 ? "Savaşa fişin yetmiyor" : "Eşitlik!");
            while (answer == 0) yield return null;
            asking = false;
            if (answer == 1 && !PayMore(bet)) answer = 2;
            Say("");
            if (answer == 2)
            {
                int half = CardWar.Surrender(bet);
                Prize(bet, half, $"Çekildin, {Interface.Cash(half)} geri aldın");
                yield break;
            }
            Pile(new(-.26f, 0, -.52f), bet);
            int prize = game.War(bet);
            for (int i = 0; i < 3; i++) { Give(-1, new(-.34f - i * .03f, 0, .15f)); yield return new WaitForSeconds(.16f); }
            Unplate();
            Give(game.MineWar, new(.17f, 0, -.36f));
            yield return new WaitForSeconds(.6f);
            Give(game.HouseWar, new(.17f, 0, .15f));
            yield return new WaitForSeconds(.6f);
            Prize(bet * 2, prize, prize > 0 ? $"Savaşı kazandın: {Interface.Cash(prize)}" : "Savaşı krupiye kazandı");
            yield return Settle(bet * 2, prize);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            asking = false;
        }
    }
}
