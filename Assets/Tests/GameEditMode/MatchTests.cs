using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Game;

namespace Okey.Tests
{
    public class MatchTests
    {
        sealed class Output : IMatchOutput
        {
            public float Now { get; set; }
            public readonly Dictionary<ulong, Snapshot> views = new();
            public readonly List<EventKind> events = new();
            public readonly List<ulong> errors = new();
            public void Deliver(ulong id, Snapshot state) => views[id] = state;
            public string notice;
            public void Notify(ulong id, string message)
            {
                notice = message;
                errors.Add(id);
            }
            public void Log(string message) { }
            public readonly List<GameEvent> all = new();
            public void Animate(GameEvent action)
            {
                events.Add(action.Kind);
                all.Add(action);
            }
        }

        Output output;
        Match match;
        [SetUp]
        public void Connect()
        {
            output = new Output();
            match = new Match(output, RuleMode.Strict, Difficulty.Normal, new Random(1234));
            Assert.True(match.Join(0, "A", 0));
            Assert.True(match.Join(1, "B", 1));
            Assert.False(match.Join(2, "B", 2));
            match.Handle(1, new Command { kind = Intent.Start });
            Assert.False(output.views[0].playing);
            match.Handle(0, new Command { kind = Intent.Start });
            Assert.AreEqual(2, output.views[0].chairs.Count(c => c.bot));
        }

        [Test]
        public void HiddenPicksSelectionsAndRackMoves()
        {
            var first = output.views[0].rack;
            var second = output.views[1].rack;
            Assert.IsEmpty(first.Intersect(second).Where(id => id >= 0));
            match.Handle(1, new Command { kind = Intent.Pick, value = first[0] });
            CollectionAssert.AreEqual(new ulong[] { 1 }, output.errors);
            match.Handle(0, new Command { kind = Intent.Pick, value = first[2] });
            Assert.AreEqual(first[2], output.views[0].held);
            Assert.AreEqual(-1, output.views[1].held);
            Assert.AreEqual(2, output.views[1].chairs[0].heldSlot);
            var ids = new[] { first[2], first[3] };
            match.Handle(0, new Command { kind = Intent.Select, ids = ids });
            Assert.AreEqual(12, output.views[1].chairs[0].selected);
            match.Handle(0, new Command { kind = Intent.MoveRack, value = 28, ids = ids });
            CollectionAssert.AreEqual(ids, output.views[0].rack.Skip(28));
            CollectionAssert.AreEqual(second, output.views[1].rack);
            match.Handle(0, new Command { kind = Intent.Prop, value = 1 });
            match.Handle(0, new Command { kind = Intent.Prop, value = 2 });
            Assert.AreEqual(PropState.TeaMouth, output.views[1].chairs[0].prop);
        }

        // Kariyer müdavimi insanın karşısına adıyla oturur; ikisi de başka bir botla karışmaz.
        [TestCase(RoomRules.Okey, 2)]
        [TestCase(RoomRules.Pisti, 2)]
        [TestCase(RoomRules.Dama, 2)]
        [TestCase(RoomRules.Tavla, 1)]
        [TestCase(RoomRules.Satranc, 1)]
        [TestCase(RoomRules.Barbut, 2)]
        public void CareerRegularSitsAcross(int game, int seat)
        {
            var seen = new Output();
            var table = new Match(seen, RuleMode.Strict, Difficulty.Hard, new Random(5), new RoomRules { Game = game, Stake = 1000, PistiFour = true })
            {
                Guest = new Chair { name = "Emekli Hoca Nazmi", avatar = 4, look = 3 }
            };
            Assert.True(table.Join(0, "A", 4));
            table.Handle(0, new Command { kind = Intent.Start });
            var chairs = seen.views[0].chairs;
            Assert.AreEqual("Emekli Hoca Nazmi", chairs[seat].name);
            Assert.AreEqual(4, chairs[seat].avatar);
            Assert.AreEqual(3, chairs[seat].look);
            Assert.True(chairs[seat].bot);
            Assert.AreEqual(1, chairs.Count(c => c.name == "Emekli Hoca Nazmi"));
        }

        [Test]
        public void PropsAreExclusiveAndOnlyValidChangesReachBothPlayers()
        {
            void Send(PropState state, bool accepted = true)
            {
                output.views.Clear();
                match.Handle(1, new Command { kind = Intent.Prop, value = (int)state });
                Assert.AreEqual(accepted ? 2 : 0, output.views.Count);
                foreach (var view in output.views.Values)
                {
                    Assert.AreEqual(state, view.chairs[1].prop);
                    Assert.AreEqual(PropState.Rest, view.chairs[0].prop);
                }
            }

            Send(PropState.TeaMouth, false);
            Send(PropState.TeaHand);
            Send(PropState.CigaretteHand, false);
            Send(PropState.CigaretteMouth, false);
            Send(PropState.Rest);
            Send(PropState.CigaretteHand);
            Send(PropState.CigaretteMouth);
            Send((PropState)99, false);
            Send(PropState.TeaHand, false);
            output.Now = 1.1f;
            Send(PropState.CigaretteHand);
            match.Leave(1);
            Assert.AreEqual(PropState.Rest, output.views[0].chairs[1].prop);
        }

        void Cig(PropState state) => match.Handle(0, new Command { kind = Intent.Prop, value = (int)state });
        GameEvent[] Exhales => output.all.Where(e => e.Kind == EventKind.Exhale && e.Seat == 0).ToArray();

        float Puff(float start, float seconds)
        {
            output.Now = start;
            Cig(PropState.CigaretteMouth);
            Assert.AreEqual(PropState.CigaretteMouth, output.views[1].chairs[0].prop);
            output.Now = start + seconds;
            Cig(PropState.CigaretteHand);
            match.Tick(false);
            Assert.AreEqual(PropState.CigaretteHand, output.views[1].chairs[0].prop);
            return start + seconds + Match.TeaReturn + .01f;
        }

        [Test]
        public void CigarettePuffLastsOneSecondAndExhaleGrowsWithDuration()
        {
            Cig(PropState.CigaretteHand);
            Cig(PropState.CigaretteMouth);
            output.Now = .1f;
            Cig(PropState.CigaretteHand);
            match.Tick(false);
            Assert.AreEqual(PropState.CigaretteMouth, output.views[1].chairs[0].prop, "erken bırakma 1 sn'ye uzar");
            Assert.IsEmpty(Exhales);
            output.Now = 1.01f;
            match.Tick(false);
            Assert.AreEqual(PropState.CigaretteHand, output.views[1].chairs[0].prop);
            Assert.AreEqual(1, Exhales.Length);
            output.Now = 1.1f;
            Cig(PropState.CigaretteMouth);
            Assert.AreEqual(PropState.CigaretteHand, output.views[1].chairs[0].prop, "dönüş sırasında yeni çekiş yok");

            float t = Puff(20f, 3.5f);
            var e = Exhales;
            Assert.Greater(e[1].MeldIndex.Value, e[0].MeldIndex.Value);
            Assert.AreEqual("", e[1].Message);
            Puff(t + 60f, 4.2f);
            Assert.AreEqual("dizzy", Exhales.Last().Message);
        }

        [Test]
        public void RepeatedPuffsAddUpToDizziness()
        {
            Cig(PropState.CigaretteHand);
            float t = 0;
            for (int i = 0; i < 2; i++) t = Puff(t, 3f);
            Assert.IsFalse(Exhales.Any(e => e.Message == "dizzy"));
            Puff(t, 3f);
            Assert.AreEqual("dizzy", Exhales.Last().Message);
        }

        [Test]
        public void SmokeRingNeedsLitCigaretteAndRespectsLock()
        {
            int Rings() => output.all.Count(e => e.Kind == EventKind.SmokeRing && e.Seat == 0);
            void Ring() => match.Handle(0, new Command { kind = Intent.SmokeRing });
            Ring();
            Assert.AreEqual(0, Rings());
            Cig(PropState.CigaretteHand);
            Ring();
            Assert.AreEqual(1, Rings());
            output.Now = .5f;
            Ring();
            Cig(PropState.CigaretteMouth);
            Assert.AreEqual(1, Rings());
            Assert.AreEqual(PropState.CigaretteHand, output.views[1].chairs[0].prop, "halka kilidi çekişi de engeller");
            output.Now = 1.1f;
            Cig(PropState.CigaretteMouth);
            Ring();
            Assert.AreEqual(1, Rings(), "ağızdayken halka yok");
            output.Now = 2.2f;
            Cig(PropState.CigaretteHand);
            output.Now = 2.6f;
            Ring();
            Assert.AreEqual(2, Rings());
        }

        [TestCase(1f)]
        [TestCase(1.25f)]
        public void EarlyReleaseConsumesOneSecondAndBlocksRestart(float tick)
        {
            void Send(PropState state) => match.Handle(0, new Command { kind = Intent.Prop, value = (int)state });
            Send(PropState.TeaHand);
            Send(PropState.TeaMouth);
            output.Now = .1f;
            Send(PropState.TeaHand);
            output.Now = .99f;
            Send(PropState.TeaMouth);
            match.Tick(false);
            Assert.AreEqual(PropState.TeaMouth, output.views[1].chairs[0].prop);
            output.Now = tick;
            match.Tick(false);
            Assert.AreEqual(PropState.TeaHand, output.views[1].chairs[0].prop);
            Assert.AreEqual(10, output.views[1].chairs[0].sip);
            output.Now += .2f;
            Send(PropState.TeaMouth);
            Assert.AreEqual(PropState.TeaHand, output.views[1].chairs[0].prop);
            output.Now += .2f;
            Send(PropState.TeaMouth);
            Assert.AreEqual(PropState.TeaMouth, output.views[1].chairs[0].prop);
        }

        [Test]
        public void BotFinishesTeaSip()
        {
            output.Now = 12;
            match.Tick(false);
            int seat = Array.FindIndex(output.views[0].chairs, c => c.bot && c.prop == PropState.TeaHand);
            Assert.GreaterOrEqual(seat, 0);
            output.Now = 15;
            match.Tick(false);
            Assert.AreEqual(PropState.TeaMouth, output.views[0].chairs[seat].prop);
            output.Now = 18;
            match.Tick(false);
            Assert.AreEqual(PropState.Rest, output.views[0].chairs[seat].prop);
            Assert.GreaterOrEqual(output.views[0].chairs[seat].sip, 10);
        }

        [Test]
        public void TeaLevelSurvivesPausesAndRefillsOnlyAfterSpoonClink()
        {
            void Send(PropState state) => match.Handle(0, new Command { kind = Intent.Prop, value = (int)state });
            Send(PropState.TeaHand);
            Send(PropState.TeaMouth);
            output.Now = 3;
            Send(PropState.TeaHand);
            Assert.AreEqual(30, output.views[1].chairs[0].sip);
            output.Now = 6;
            Send(PropState.TeaMouth);
            match.Bye(1);
            match.Leave(1);
            output.Now = 8;
            Assert.True(match.Join(3, "B", 1));
            Assert.AreEqual(50, output.views[3].chairs[0].sip);
            output.Now = 30;
            Send(PropState.TeaHand);
            Assert.AreEqual(Chair.Empty, output.views[3].chairs[0].sip);
            // Returning empty glass to saucer keeps it empty until clinking spoon to call çaycı!
            Send(PropState.Rest);
            Assert.AreEqual(Chair.Empty, output.views[3].chairs[0].sip);
            Send(PropState.TeaClink);
            Assert.AreEqual(PropState.TeaClink, output.views[3].chairs[0].prop);
            output.Now = 32;
            match.Tick(false);
            Assert.AreEqual(PropState.Rest, output.views[3].chairs[0].prop);
            Assert.Zero(output.views[3].chairs[0].sip);
        }

        [Test]
        public void RejoinReclaimsSameRack()
        {
            var rack = output.views[1].rack;
            match.Bye(1); // kendi kalktı: koltuk beklemeden bota geçer
            match.Leave(1);
            Assert.True(output.views[0].chairs[1].bot);
            Assert.False(match.Join(2, "C", 0));
            Assert.True(match.Join(3, "B", 2));
            Assert.False(output.views[0].chairs[1].bot);
            Assert.AreEqual(1, output.views[3].me);
            CollectionAssert.AreEqual(rack, output.views[3].rack);
        }

        Snapshot CreateRoom(RoomRules rules, int seed = 1234, RuleMode mode = RuleMode.Strict, int humans = 2)
        {
            output = new Output();
            match = new Match(output, mode, Difficulty.Normal, new Random(seed), rules);
            for (int i = 0; i < humans; i++) Assert.True(match.Join((ulong)i, "Player " + i, i));
            var lobby = output.views[1];
            match.Handle(0, new Command { kind = Intent.Start });
            return lobby;
        }

        static Snapshot WireCopy(Snapshot state) =>
            UnityEngine.JsonUtility.FromJson<Snapshot>(UnityEngine.JsonUtility.ToJson(state));

        [TestCase(0)]
        [TestCase(1)]
        public void RoomRulesAndAssistedLayoutsReachPlayers(int layout)
        {
            var rules = new RoomRules { Rounds = 7, Teams = true, Assisted = true, Map = 1,
                Doubling = true, PartnerDoubling = true, Penalties = false };
            var lobby = CreateRoom(rules);
            foreach (var state in new[] { lobby, output.views[0], output.views[1] }.Select(WireCopy))
            {
                Assert.AreEqual(7, state.rounds);
                Assert.AreEqual(1, state.map);
                Assert.True(state.teams && state.assisted && state.doubling && state.partnerDoubling);
                Assert.False(state.penalties);
            }
            var view = new GameState(1234, rules).View(1);
            var expected = layout == 0 ? RackLayout.BestMelds(view) : RackLayout.Pairs(view);
            int tile = output.views[1].rack[0];
            if (layout == 0) match.Handle(1, new Command { kind = Intent.Pick, value = tile });
            else match.Handle(1, new Command { kind = Intent.Select, ids = new[] { tile } });
            match.Handle(1, new Command { kind = Intent.AutoArrange, value = layout });
            var result = WireCopy(output.views[1]);
            CollectionAssert.AreEqual(expected, result.rack);
            Assert.Zero(result.chairs[1].selected);
            Assert.AreEqual(-1, result.held);
            Assert.AreEqual(view.OpenThreshold, result.openThreshold);
        }

        [Test]
        public void UnassistedRoomRejectsArrangement()
        {
            var rack = output.views[0].rack;
            match.Handle(0, new Command { kind = Intent.AutoArrange });
            Assert.AreEqual("Bu odada yardım kapalı.", output.notice);
            CollectionAssert.AreEqual(rack, output.views[0].rack);
        }

        [Test]
        public void StrictFlipRequiresRealJokerAndBotsFlipTheirJokers()
        {
            int seed = Enumerable.Range(0, 1000).First(i =>
            {
                var game = new GameState(i);
                return BotPlayer.TilesToFlip(game.View(0)).Any() && BotPlayer.TilesToFlip(game.View(2)).Any();
            });
            CreateRoom(new RoomRules(), seed);
            var v = output.views[0];
            int plain = v.rack.First(id => id >= 0 && !new Tile(id).IsJoker(v.Wild));
            match.Handle(0, new Command { kind = Intent.FlipTile, value = plain });
            Assert.AreEqual(Snapshot.FlipWarning, output.notice);
            Assert.Zero(output.views[1].chairs[0].flippedMask);
            int slot = Array.FindIndex(v.rack, id => id >= 0 && new Tile(id).IsJoker(v.Wild));
            match.Handle(0, new Command { kind = Intent.FlipTile, value = v.rack[slot] });
            Assert.AreEqual(1 << slot, output.views[1].chairs[0].flippedMask);
            var bot = new GameState(seed).View(2);
            int mask = 0;
            for (int j = 0; j < 30; j++)
                if (bot.Rack[j]?.IsJoker(bot.Okey) == true) mask |= 1 << j;
            Assert.AreNotEqual(0, mask);
            Assert.AreEqual(mask, output.views[1].chairs[2].flippedMask);
        }

        [Test]
        public void ReturnToLeftRequiresStackDrawOnlyForCurrentPlayer()
        {
            CreateRoom(new RoomRules(), humans: 4);
            int left = output.views[0].turn, s = (left + 1) % 4;
            int tile = output.views[(ulong)left].rack[0];
            match.Handle(left, new Command { kind = Intent.Discard, ids = new[] { tile } });
            match.Handle(s, new Command { kind = Intent.TakeDiscard, seat = left });
            Assert.AreEqual(tile, output.views[(ulong)s].taken);
            match.Handle(s, new Command { kind = Intent.Discard, seat = left });
            var v = WireCopy(output.views[(ulong)s]);
            Assert.AreEqual(tile, v.chairs[left].discards.Last());
            Assert.AreEqual(s, v.turn);
            Assert.True(v.mustDrawStack);
            Assert.False(output.views[(ulong)left].mustDrawStack);
            match.Handle(s, new Command { kind = Intent.TakeDiscard, seat = left });
            Assert.AreEqual("Geri koyduğun taşı tekrar alamazsın; ortadan çek.", output.notice);
            match.Handle(s, new Command { kind = Intent.DrawStack });
            Assert.AreEqual(v.count - 1, output.views[(ulong)s].count);
            Assert.AreEqual(Phase.MustDiscard, output.views[(ulong)s].phase);
            match.Handle(s, new Command { kind = Intent.Discard });
            Assert.AreEqual((s + 1) % 4, output.views[(ulong)s].turn);
            Assert.False(output.views[(ulong)s].mustDrawStack);
        }

        [Test]
        public void FinalHandWaitsForHostToStartFreshMatch()
        {
            CreateRoom(new RoomRules { Rounds = 1, Teams = true });
            FinishHand();
            output.Now += 30;
            match.Tick(false);
            match.Handle(0, new Command { kind = Intent.NewHand });
            match.Handle(1, new Command { kind = Intent.NewMatch });
            var result = WireCopy(output.views[0]);
            Assert.AreEqual(1, result.handNumber);
            Assert.True(result.matchOver);
            Assert.True(result.chairs.Any(c => c.total != 0));
            Assert.AreEqual(result.chairs[0].total + result.chairs[2].total, result.chairs[2].teamTotal);
            match.Handle(0, new Command { kind = Intent.NewMatch });
            var next = output.views[1];
            Assert.False(next.matchOver || next.finalized);
            Assert.AreEqual(1, next.handNumber);
            Assert.True(next.chairs.All(c => c.total == 0 && c.teamTotal == 0));
        }

        void FinishHand()
        {
            for (int step = 0; step < 300 && output.views[0].phase != Phase.HandEnd; step++)
            {
                int s = output.views[0].turn;
                if (s < 2)
                {
                    var view = output.views[(ulong)s];
                    if (view.phase == Phase.MustDraw) match.Handle(s, new Command { kind = Intent.DrawStack });
                    int tile = output.views[(ulong)s].rack.First(i => i >= 0);
                    match.Handle(s, new Command { kind = Intent.Pick, value = tile });
                    match.Handle(s, new Command { kind = Intent.Discard });
                }
                output.Now += 2.1f;
                match.Tick(false);
            }
            var end = output.views[0];
            Assert.GreaterOrEqual(end.turns, 4);
            Assert.AreEqual(end.turns, output.events.Count(e => e == EventKind.Discard));
            Assert.AreEqual(end.turns, output.views[1].turns);
            Assert.AreEqual(Phase.HandEnd, end.phase);
            Console.WriteLine($"In-process match: humans=2 bots=2 turns={end.turns} phase={end.phase}");
            match.Tick(false);
            match.Handle(0, new Command { kind = Intent.ConfirmEnd });
            Assert.False(output.views[1].finalized);
            match.Handle(1, new Command { kind = Intent.ConfirmEnd });
            Assert.True(output.views[0].finalized);
        }

        [Test]
        public void EmoteVoiceScriptMatchesPhrases()
        {
            var path = System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources/Voices/lines.txt");
            var lines = System.IO.File.ReadAllLines(path, System.Text.Encoding.UTF8).Where(l => l.Length > 0).ToArray();
            CollectionAssert.AreEqual(Emotes.Lines, lines);
            Assert.GreaterOrEqual(Emotes.Lines.Length, 16);
        }

        [Test]
        public void GencUsesDedicatedV4VoiceAndAll16FilesExist()
        {
            Assert.AreEqual(Voices.GencVoice, Voices.EmoteVoiceFor(Voices.GencAvatar));
            for (int a = 0; a < Avatars.Count; a++)
                if (a != Voices.GencAvatar)
                    Assert.AreEqual(Voices.VoiceFor(a), Voices.EmoteVoiceFor(a));

            string dir = System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources/Voices/v4");
            for (int i = 0; i < 16; i++)
                Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(dir, $"emote_{i:00}.wav")),
                    $"Eksik ses dosyası: v4/emote_{i:00}.wav");
        }

        [Test]
        public void EmoteIndexIsValidatedAndRateLimited()
        {
            int before = output.events.Count(e => e == EventKind.Emote);
            match.Handle(0, new Command { kind = Intent.Emote, value = Emotes.Lines.Length });
            match.Handle(0, new Command { kind = Intent.Emote, value = -1 });
            Assert.AreEqual(before, output.events.Count(e => e == EventKind.Emote));
            output.Now += 2;
            match.Handle(0, new Command { kind = Intent.Emote, value = Emotes.Lines.Length - 1 });
            match.Handle(0, new Command { kind = Intent.Emote, value = 0 });
            Assert.AreEqual(before + 1, output.events.Count(e => e == EventKind.Emote));
        }

        [Test]
        public void FinishMoveChoiceReachesEveryPlayer()
        {
            output = new Output();
            match = new Match(output, RuleMode.Strict, Difficulty.Normal, new Random(7), new RoomRules());
            Assert.True(match.Join(0, "A", 0, 2));
            Assert.True(match.Join(1, "B", 1, 9));
            match.Handle(0, new Command { kind = Intent.Start });
            var view = WireCopy(output.views[1]);
            Assert.AreEqual(2, view.chairs[0].finishMove);
            Assert.AreEqual(2, view.chairs[1].finishMove);
            Assert.True(view.chairs.Where(c => c.bot).All(c => c.finishMove >= 0 && c.finishMove <= 2));
        }

        [Test]
        public void RackChoiceTravelsWithTheLook()
        {
            output = new Output();
            match = new Match(output, RuleMode.Strict, Difficulty.Normal, new Random(7), new RoomRules());
            int look = Cosmetics.WithRack(Cosmetics.Set(0, Cosmetics.Slot.Watch, 3), 5);
            Assert.True(match.Join(0, "A", 7, 0, look));
            Assert.True(match.Join(1, "B", 2, 0, Cosmetics.WithRack(0, 7)));
            match.Handle(0, new Command { kind = Intent.Start });
            var view = WireCopy(output.views[1]);
            Assert.AreEqual(5, Cosmetics.Rack(view.chairs[0].look), "Rakibin ıstakası masadakilere ulaşır.");
            Assert.AreEqual(3, Cosmetics.Get(view.chairs[0].look, Cosmetics.Slot.Watch), "Istaka öbür seçimleri bozmaz.");
            Assert.AreEqual(0, Cosmetics.Rack(view.chairs[1].look), "Olmayan ıstaka kayına döner.");
            for (int k = 0; k < TableSet.Options[0].Length; k++)
                Assert.AreEqual(k, Cosmetics.Rack(Cosmetics.Sanitize(Cosmetics.WithRack(-1, k))));
        }

        [Test]
        public void CosmeticsReachEveryPlayerAndAreSanitized()
        {
            output = new Output();
            match = new Match(output, RuleMode.Strict, Difficulty.Normal, new Random(7), new RoomRules());
            int look = Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Watch, 3), Cosmetics.Slot.Smoke, 4);
            Assert.True(match.Join(0, "A", 7, 0, look));
            Assert.True(match.Join(1, "B", 99, 0, Cosmetics.Set(0, Cosmetics.Slot.Rosary, 7)));
            match.Handle(0, new Command { kind = Intent.Start });
            var view = WireCopy(output.views[1]);
            Assert.AreEqual(look, view.chairs[0].look);
            Assert.AreEqual(7, view.chairs[0].avatar);
            Assert.AreEqual(0, view.chairs[1].avatar, "Geçersiz karakter numarası ilk karaktere düşer.");
            Assert.AreEqual(0, Cosmetics.Get(view.chairs[1].look, Cosmetics.Slot.Rosary), "Olmayan çeşit sıfırlanır.");
            foreach (var bot in view.chairs.Where(c => c.bot))
                Assert.AreEqual(Cosmetics.Sanitize(bot.look), bot.look);
            Assert.AreEqual(4, view.chairs.Select(c => c.avatar).Distinct().Count(), "Masadaki karakterler farklı.");
            Assert.True(Cosmetics.Options.All(o => o.Length >= 5 && o.Length <= 8));
            Assert.AreEqual(Avatars.Names.Length, Avatars.BotNames.Length);
        }

        [Test]
        public void FriendNamesAndLastSeenTextAreReadable()
        {
            Assert.AreEqual("Kutay_Kaya", FriendText.SanitizeName("  Kutay  Kaya "));
            Assert.AreEqual("Oyuncu", FriendText.SanitizeName("<>#"));
            Assert.AreEqual(20, FriendText.SanitizeName(new string('a', 40)).Length);
            Assert.AreEqual("Sukru_Cagri", FriendText.Ascii("Şükrü_Çağrı"));
            var now = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
            Assert.True(FriendText.IsOnline(true, now.AddMinutes(-2), now));
            Assert.False(FriendText.IsOnline(true, now.AddMinutes(-4), now), "Kalp atışı gelmeyen oyuncu çevrimdışı sayılır.");
            Assert.False(FriendText.IsOnline(false, now, now));
            Assert.AreEqual("son görülme az önce", FriendText.LastSeen(now.AddSeconds(-20), now));
            Assert.AreEqual("son görülme 5 dk önce", FriendText.LastSeen(now.AddMinutes(-5), now));
            Assert.AreEqual("son görülme 2 saat önce", FriendText.LastSeen(now.AddHours(-2), now));
            Assert.AreEqual("son görülme dün", FriendText.LastSeen(now.AddHours(-30), now));
            Assert.AreEqual("son görülme 3 gün önce", FriendText.LastSeen(now.AddDays(-3), now));
            Assert.AreEqual("henüz görülmedi", FriendText.LastSeen(default, now));
        }

        [Test]
        public void CemalReplyOnlyAfterHeSpeaks()
        {
            output.Now = 5;
            int Replies() => output.all.Count(e => e.Kind == EventKind.Emote && e.Message == Match.CemalReplyTag);
            match.Handle(1, new Command { kind = Intent.CemalReply, value = 0 });
            Assert.AreEqual(0, Replies());
            match.Handle(0, new Command { kind = Intent.ServeTea, seat = 1, value = 0 });
            match.Handle(1, new Command { kind = Intent.CemalReply, value = Emotes.CemalReplies.Length });
            Assert.AreEqual(0, Replies());
            match.Handle(1, new Command { kind = Intent.CemalReply, value = 2 });
            Assert.AreEqual(1, Replies());
            output.Now += 10;
            match.Handle(1, new Command { kind = Intent.CemalReply, value = 1 });
            Assert.AreEqual(1, Replies());
        }

        [Test]
        public void HandHistoryReachesPlayersAfterEachHand()
        {
            FinishHand();
            var view = WireCopy(output.views[1]);
            Assert.NotNull(view.handScoresFlat);
            Assert.AreEqual(4, view.handScoresFlat.Length);
            CollectionAssert.AreEqual(view.chairs.Select(c => c.score), view.handScoresFlat);
        }

        [Test]
        public void TwoHumansTwoBotsFinishAndRestart()
        {
            var dealer = output.views[0].dealer;
            FinishHand();
            output.Now += 9;
            match.Tick(false);
            Assert.AreEqual(Phase.HandEnd, output.views[0].phase);
            output.Now += 1;
            match.Tick(false);
            Assert.AreEqual((dealer + 1) % 4, output.views[0].dealer);
            Assert.AreEqual(2, output.views[0].handNumber);
            Assert.AreEqual(0, output.views[1].turns);
        }

        [Test]
        public void CigaretteBurnsDownThenRefillsFromPackAndLightsWithLighter()
        {
            void Send(PropState state) => match.Handle(0, new Command { kind = Intent.Prop, value = (int)state });

            // Pick up lit cigarette and inhale until it burns out.
            Send(PropState.CigaretteHand);
            Send(PropState.CigaretteMouth);
            output.Now = 3f;
            Send(PropState.CigaretteHand);
            Assert.AreEqual(30, output.views[1].chairs[0].cig);
            Assert.True(output.views[1].chairs[0].cigLit);

            // Inhale remaining length (15s total) -> burns out and automatically stubs out to Rest.
            output.Now = 3.4f; // dönüş kilidi (0,35 sn) bitsin
            Send(PropState.CigaretteMouth);
            output.Now = 16f;
            match.Tick(false);
            Assert.AreEqual(PropState.Rest, output.views[1].chairs[0].prop);
            Assert.False(output.views[1].chairs[0].cigLit);
            Assert.AreEqual(Chair.CigEmpty, output.views[1].chairs[0].cig);

            // Cannot pick up finished stub from ashtray.
            output.views.Clear();
            Send(PropState.CigaretteHand);
            Assert.AreEqual(0, output.views.Count);

            // Take fresh unlit cigarette from pack, then light with lighter on side table.
            Send(PropState.CigaretteUnlit);
            Assert.AreEqual(1, output.views[1].chairs[0].butts, "İçilen sigara küllüğe bırakılmalı.");
            Assert.AreEqual(PropState.CigaretteUnlit, output.views[1].chairs[0].prop);
            Assert.False(output.views[1].chairs[0].cigLit);
            Assert.Zero(output.views[1].chairs[0].cig);

            Send(PropState.CigaretteLighting);
            Assert.AreEqual(PropState.CigaretteLighting, output.views[1].chairs[0].prop);
            output.Now = 17.5f;
            match.Tick(false);
            Assert.AreEqual(PropState.CigaretteHand, output.views[1].chairs[0].prop);
            Assert.True(output.views[1].chairs[0].cigLit);
            Assert.Zero(output.views[1].chairs[0].cig);

            // Q on ashtray stubs it out; fresh lit cig + Q elsewhere flicks it with FlickCigarette event!
            match.Handle(0, new Command { kind = Intent.StubCigarette });
            Assert.AreEqual(PropState.Rest, output.views[1].chairs[0].prop);
            Assert.False(output.views[1].chairs[0].cigLit);
            Send(PropState.CigaretteUnlit);
            Send(PropState.CigaretteLighting);
            output.Now = 19.2f;
            match.Tick(false);
            output.events.Clear();
            match.Handle(0, new Command { kind = Intent.FlickCigarette, value = 120, x = .2f, z = 1.6f });
            Assert.AreEqual(PropState.Rest, output.views[1].chairs[0].prop);
            Assert.False(output.views[1].chairs[0].cigLit);
            CollectionAssert.Contains(output.events, EventKind.FlickCigarette);
        }

        [Test]
        public void RosaryEmoteReachAndMoveMeldWorkOverMatch()
        {
            match.Handle(0, new Command { kind = Intent.Prop, value = (int)PropState.RosaryHand });
            Assert.AreEqual(PropState.RosaryHand, output.views[1].chairs[0].prop);
            match.Handle(0, new Command { kind = Intent.Prop, value = (int)PropState.RosaryPull });
            Assert.AreEqual(PropState.RosaryPull, output.views[1].chairs[0].prop);
            match.Handle(0, new Command { kind = Intent.Prop, value = (int)PropState.Rest });
            Assert.AreEqual(PropState.Rest, output.views[1].chairs[0].prop);

            output.events.Clear();
            output.Now = 5f;
            match.Handle(0, new Command { kind = Intent.Emote, value = 1 });
            match.Handle(0, new Command { kind = Intent.Reach, x = .6f, z = .7f });
            CollectionAssert.Contains(output.events, EventKind.Emote);
            CollectionAssert.Contains(output.events, EventKind.Reach);
        }

        [Test]
        public void FreeModeCanFlipAnyTile()
        {
            CreateRoom(new RoomRules(), mode: RuleMode.Free);
            // Flip a tile face-down on rack (mask synced without leaking tile ID), then flip back face-up.
            int tile = output.views[0].rack[0];
            match.Handle(0, new Command { kind = Intent.FlipTile, value = tile });
            Assert.AreEqual(1, output.views[0].chairs[0].flippedMask & 1);
            Assert.AreEqual(1, output.views[1].chairs[0].flippedMask & 1);
            match.Handle(0, new Command { kind = Intent.FlipTile, value = tile });
            Assert.Zero(output.views[0].chairs[0].flippedMask & 1);
        }

        [Test]
        public void FreeModeMatchSyncsCustomMeldCoordinatesAndDiscardIndex()
        {
            var freeOut = new Output();
            var freeMatch = new Match(freeOut, RuleMode.Free, Difficulty.Normal, new Random(77));
            Assert.True(freeMatch.Join(0, "A", 0));
            Assert.AreEqual(RuleMode.Free, freeOut.views[0].mode);
            freeMatch.Handle(0, new Command { kind = Intent.Start });

            var tile = freeOut.views[0].rack.First(id => id >= 0);
            freeMatch.Handle(0, new Command
            {
                kind = Intent.OpenMelds,
                groups = new[] { new Group { ids = new[] { tile }, hasPos = true, x = .42f, z = -.31f } }
            });
            Assert.AreEqual(1, freeOut.views[0].table.Length);
            Assert.True(freeOut.views[0].table[0].hasPos);
            Assert.AreEqual(.42f, freeOut.views[0].table[0].x, .001f);
            // Holding a tile blocks drawing/taking a second tile until the held tile is dropped.
            int countBefore = freeOut.views[0].count;
            int holdTile = freeOut.views[0].rack.First(id => id >= 0);
            freeMatch.Handle(0, new Command { kind = Intent.Pick, value = holdTile });
            freeMatch.Handle(0, new Command { kind = Intent.DrawStack });
            Assert.AreEqual(countBefore, freeOut.views[0].count);
            freeMatch.Handle(0, new Command { kind = Intent.Drop });
            freeMatch.Handle(0, new Command { kind = Intent.DrawStack });
            Assert.AreEqual(countBefore - 1, freeOut.views[0].count);
        }

        [Test]
        public void ChatSanitizesRateLimitsAndBroadcasts()
        {
            output.all.Clear();
            output.Now = 10f;
            match.Handle(0, new Command { kind = Intent.Chat, text = "  <b>Selam gençler!</b>  " });
            var chats = output.all.Where(e => e.Kind == EventKind.Chat).ToArray();
            Assert.AreEqual(1, chats.Length);
            Assert.AreEqual("bSelam gençler!/b", chats[0].Message);

            // 0.6 sn içinde ikinci mesaj hız sınırına takılır
            output.Now = 10.2f;
            match.Handle(0, new Command { kind = Intent.Chat, text = "Spam" });
            Assert.AreEqual(1, output.all.Count(e => e.Kind == EventKind.Chat));

            output.Now = 11.0f;
            match.Handle(1, new Command { kind = Intent.Chat, text = "Hoş geldin!" });
            Assert.AreEqual(2, output.all.Count(e => e.Kind == EventKind.Chat));
        }

        [Test]
        public void ChangeSeatMovesPlayerToAnyAvailableChairBeforeStart()
        {
            var localOutput = new Output();
            var m = new Match(localOutput, RuleMode.Strict, Difficulty.Normal, new System.Random(7));
            Assert.True(m.Join(0, "Kurucu", 0));
            Assert.AreEqual(0, m.Seat(0));
            m.Handle(0, new Command { kind = Intent.ChangeSeat, value = 2 });
            Assert.AreEqual(2, m.Seat(0));
            Assert.True(m.Join(1, "Misafir", 1));
            Assert.AreEqual(0, m.Seat(1));
            m.Handle(0, new Command { kind = Intent.ChangeSeat, value = 3 });
            Assert.AreEqual(3, m.Seat(1));
            // Host can still start the game from seat 2.
            m.Handle(2, new Command { kind = Intent.Start });
            Assert.True(localOutput.views[0].playing);
        }

        [Test]
        public void TurnTimerAutoPlaysWhenHumanTimesOut()
        {
            var timedOut = new Output();
            var timedRules = new RoomRules { Game = RoomRules.Pisti, PistiFour = false, PistiTarget = 51, TurnSeconds = 30 };
            var timedMatch = new Match(timedOut, RuleMode.Strict, Difficulty.Normal, new Random(99), timedRules);
            Assert.True(timedMatch.Join(0, "A", 0));
            Assert.True(timedMatch.Join(1, "B", 1));
            timedMatch.Handle(0, new Command { kind = Intent.Start });

            int firstTurn = timedOut.views[0].turn;
            int turnsBefore = timedOut.views[0].turns;
            Assert.AreEqual(30, timedOut.views[0].turnSeconds);
            Assert.Greater(timedOut.views[0].turnRemaining, 25f);

            // Süre dolunca sunucu otomatik kart oynar ve sırayı geçirir
            timedOut.Now = 31f;
            timedMatch.Tick(false);
            Assert.Greater(timedOut.views[0].turns, turnsBefore);
            Assert.AreNotEqual(firstTurn, timedOut.views[0].turn);
            Assert.AreEqual("Süre doldu; otomatik hamle yapıldı.", timedOut.notice);
        }

        [Test]
        public void OkeyTimeoutPlaysWithoutPenaltyAndHouseRulesReachClients()
        {
            var o = new Output();
            var m = new Match(o, RuleMode.Strict, Difficulty.Normal, new Random(99), new RoomRules { TurnSeconds = 30, HouseRules = true });
            for (ulong i = 0; i < 4; i++) Assert.True(m.Join(i, "O" + i, (int)i));
            m.Handle(0, new Command { kind = Intent.Start });
            Assert.True(o.views[3].houseRules);
            for (int i = 0; i < 6; i++)
            {
                int turns = o.views[0].turns;
                o.Now += 31f;
                m.Tick(false);
                Assert.Greater(o.views[0].turns, turns);
            }
            CollectionAssert.DoesNotContain(o.events, EventKind.Penalty);
        }

        [Test]
        public void RemainingTilesAreSentOnlyAfterTheHandEnds()
        {
            var o = new Output();
            var m = new Match(o, RuleMode.Strict, Difficulty.Normal, new Random(7), new RoomRules { TurnSeconds = 30 });
            for (ulong i = 0; i < 4; i++) Assert.True(m.Join(i, "K" + i, (int)i));
            m.Handle(0, new Command { kind = Intent.Start });
            for (int i = 0; i < 80 && o.views[0].phase != Phase.HandEnd; i++)
            {
                for (ulong c = 0; c < 4; c++) Assert.True(o.views[c].chairs.All(x => x.remains == null || x.remains.Length == 0));
                o.Now += 31f;
                m.Tick(false);
            }
            Assert.AreEqual(Phase.HandEnd, o.views[0].phase);
            for (int s = 0; s < 4; s++)
            {
                var c = o.views[0].chairs[s];
                Assert.AreEqual(30, c.remains.Length);
                for (int j = 0; j < 30; j++) Assert.AreEqual((c.occupied & (1 << j)) != 0, c.remains[j] >= 0);
                CollectionAssert.AreEqual(o.views[(ulong)s].rack, c.remains);
            }
        }

        [Test]
        public void HostCanChangeTheStakeForTheNextDiceMatch()
        {
            var seen = new Output();
            var table = new Match(seen, RuleMode.Strict, Difficulty.Normal, new Random(3), new RoomRules { Game = RoomRules.BuyukZar, Stake = 100 });
            Assert.True(table.Join(0, "A", 0));
            Assert.True(table.Join(1, "B", 0));
            table.Handle(0, new Command { kind = Intent.Start });
            Assert.AreEqual(100, seen.views[0].parlor.stake);

            table.Handle(0, new Command { kind = Intent.NewMatch, value = 5000 });
            Assert.AreEqual(100, seen.views[0].parlor.stake, "Maç sürerken bahis değişmez");
            for (int i = 0; i < 400 && seen.views[0].parlor.winners.Length == 0; i++)
            {
                int turn = seen.views[0].parlor.turnSeat;
                if (turn is 0 or 1) table.Handle(turn, new Command { kind = Intent.DiceRoll });
                seen.Now += 3f;
                table.Tick(false);
            }
            Assert.AreEqual(1, seen.views[0].parlor.winners.Length);
            seen.Now += 5f;
            table.Tick(false);

            int wallet = seen.views[0].chairs[0].wallet;
            table.Handle(1, new Command { kind = Intent.NewMatch, value = 2000 });
            Assert.AreEqual(1, seen.views[0].parlor.winners.Length, "Yeni maçı yalnız kurucu açar");
            table.Handle(0, new Command { kind = Intent.NewMatch, value = 750 });
            Assert.AreEqual(750, seen.views[0].parlor.stake);
            Assert.AreEqual(wallet - 750, seen.views[0].chairs[0].wallet);
            Assert.AreEqual(3000, seen.views[0].parlor.pot);
        }

        [Test]
        public void TableKeepsTheOpponentSkillOfTheRoom()
        {
            var rules = new RoomRules { Game = RoomRules.Satranc, Skill = 1 };
            var table = new Match(new Output(), RuleMode.Strict, Difficulty.Normal, new Random(3), rules);
            var copy = (RoomRules)typeof(Match).GetField("rules", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(table);
            Assert.AreEqual(1, copy.Skill, "Kariyerdeki rakibin gücü masaya geçmeli");
        }

        [Test]
        public void PistiStakeDeductsAndSettlesAtMatchEnd()
        {
            var pOut = new Output();
            var pRules = new RoomRules { Game = RoomRules.Pisti, PistiFour = false, PistiTarget = 1, Stake = 1000 };
            var pMatch = new Match(pOut, RuleMode.Strict, Difficulty.Normal, new Random(17), pRules);
            Assert.True(pMatch.Join(0, "A", 0));
            pMatch.Handle(0, new Command { kind = Intent.Start });

            Assert.AreEqual(StakeLedger.DefaultStartingWallet - 1000, pOut.views[0].chairs[0].wallet);
            Assert.AreEqual(StakeLedger.DefaultStartingWallet - 1000, pOut.views[0].chairs[2].wallet);

            // Maç bitene kadar (hedef 51 sayı) elleri ilerlet
            for (int step = 0; step < 600 && !pOut.views[0].matchOver; step++)
            {
                var snap = pOut.views[0];
                if (snap.pisti.stage == 1)
                {
                    pOut.Now += 15f;
                    pMatch.Tick(false);
                }
                else if (snap.turn == 0 && snap.pisti.hand.Length > 0)
                    pMatch.Handle(0, new Command { kind = Intent.PlayCard, value = snap.pisti.hand[0] });
                else
                {
                    pOut.Now += 3f;
                    pMatch.Tick(false);
                }
            }
            Assert.True(pOut.views[0].matchOver);
            int w0 = pOut.views[0].chairs[0].wallet;
            int w2 = pOut.views[0].chairs[2].wallet;
            Assert.AreEqual(StakeLedger.DefaultStartingWallet * 2, w0 + w2, "Toplam kasa korunmalı");
            Assert.AreNotEqual(w0, w2, "Kazanan potu almalı");
        }

        [Test]
        public void PlayerStatsRecordsAndSerializesCleanly()
        {
            var stats = new PlayerStats(new PlayerStatsData());
            stats.RecordOkeyHand(118);
            stats.RecordOkeyHand(105);
            stats.RecordOkeyMatch(true, 2000);
            stats.RecordPistiCapture(10);
            stats.RecordPistiCapture(20);
            stats.RecordPistiMatch(false, -500);

            string json = PlayerStats.Serialize(stats.Data);
            var restored = new PlayerStats(PlayerStats.Deserialize(json));
            Assert.AreEqual(2, restored.TotalMatches);
            Assert.AreEqual(1, restored.TotalWins);
            Assert.AreEqual(50, restored.WinRatePercent);
            Assert.AreEqual(118, restored.Data.bestOpenPoints);
            Assert.AreEqual(1, restored.Data.pistiCount);
            Assert.AreEqual(1, restored.Data.jackPistiCount);
            Assert.AreEqual(1500, restored.Data.netEarnings);
        }

        [Test]
        public void ThirdMapAndPistiEmotesAreAvailable()
        {
            Assert.AreEqual(3, RoomRules.MapNames.Length);
            Assert.AreEqual("Yazlık Çay Bahçesi", RoomRules.MapNames[2]);
            Assert.GreaterOrEqual(Emotes.PistiLines.Length, 4);
            Assert.AreEqual(Emotes.PistiLines[0], Emotes.Text(Emotes.Lines.Length));
        }

        // ---------- Dart ve bilardo ----------

        static Match SportTable(Output seen, RoomRules rules, int seed = 7)
        {
            var table = new Match(seen, RuleMode.Strict, Difficulty.Easy, new Random(seed), rules);
            Assert.True(table.Join(0, "A", 0));
            table.Handle(0, new Command { kind = Intent.Start });
            return table;
        }

        static void Pass(Output seen, Match table, float seconds)
        {
            for (float t = 0; t < seconds; t += .1f) { seen.Now += .1f; table.Tick(false); }
        }

        [Test]
        public void DartTakesScoreOnlyFromTheThrowerInTurn()
        {
            var seen = new Output();
            var table = SportTable(seen, new RoomRules { Game = RoomRules.Dart, DartPlayers = 3, DartStart = 301, Stake = 500 });
            var p = seen.views[0].parlor;
            Assert.AreEqual(3, seen.views[0].chairs.Count(c => c.name != null));
            Assert.AreEqual(1500, p.pot);
            Assert.AreEqual(0, p.turnSeat, "Tek insan ilk maça başlar");
            var (x, y) = Okey.Core.Sport.DartBoard.Middle(20, 3);
            void Throw() => table.Handle(0, new Command { kind = Intent.DartThrow, ids = new[] { (int)(x * 100), (int)(y * 100) } });
            Throw();
            Assert.AreEqual(241, seen.views[0].parlor.scores[0]);
            Assert.AreEqual(4, seen.views[0].parlor.darts.Length);
            Throw();
            Throw();
            Throw(); // dördüncü ok yok
            Assert.AreEqual(121, seen.views[0].parlor.scores[0]);
            Assert.AreEqual(180, seen.views[0].parlor.best[0]);
            Pass(seen, table, 14);
            Assert.AreNotEqual(301, seen.views[0].parlor.scores[1], "Bot kendi sırasında atar");
            Assert.AreEqual(121, seen.views[0].parlor.scores[0]);
        }

        [Test]
        public void DartMatchPaysThePotToTheWinner()
        {
            var seen = new Output();
            var table = SportTable(seen, new RoomRules { Game = RoomRules.Dart, DartPlayers = 2, DartStart = 301, Stake = 1000 });
            int before = StakeLedger.DefaultStartingWallet;
            for (int step = 0; step < 900 && seen.views[0].parlor.winners.Length == 0; step++)
            {
                var p = seen.views[0].parlor;
                if (p.turnSeat == 0 && p.stage == 0)
                {
                    // Kusursuz oyuncu: önerilen bitirişi, yoksa üçlü yirmiyi atar.
                    var way = Okey.Core.Sport.DartBoard.Checkout(p.scores[0], 3 - p.darts.Length / 4);
                    var (n, t) = way != null && way.Length > 0 ? way[0] : p.scores[0] > 170 ? (20, 3) : (1, 1);
                    var (x, y) = Okey.Core.Sport.DartBoard.Middle(n, t);
                    table.Handle(0, new Command { kind = Intent.DartThrow, ids = new[] { (int)(x * 100), (int)(y * 100) } });
                }
                Pass(seen, table, .5f);
            }
            CollectionAssert.AreEqual(new[] { 0 }, seen.views[0].parlor.winners);
            Assert.AreEqual(0, seen.views[0].parlor.scores[0]);
            Assert.AreEqual(before + 1000, seen.views[0].chairs[0].wallet);
            Assert.AreEqual(ParlorHost.BotBank - 1000, seen.views[0].chairs[1].wallet, "Bot kasası milyonla açılır");
        }

        [Test]
        public void PoolShotRollsForItsOwnTimeThenPassesTheTurn()
        {
            var seen = new Output();
            var table = SportTable(seen, new RoomRules { Game = RoomRules.Bilardo, Stake = 500 });
            var p = seen.views[0].parlor;
            Assert.AreEqual(0, p.turnSeat);
            Assert.True(p.breaking);
            Assert.AreEqual(32, p.balls.Length);
            table.Handle(0, new Command { kind = Intent.PoolShoot, ids = new[] { 0, 900, 0, 0 } });
            p = seen.views[0].parlor;
            Assert.AreEqual(1, p.shotSeq);
            Assert.AreEqual((int)Okey.Core.Sport.PoolStage.Rolling, p.stage);
            var start = p.balls;
            // Oynatma istemcide yeniden hesaplanır: aynı vuruş aynı yerlerde bitmeli.
            var run = Okey.Core.Sport.PoolTable.Run(Okey.Core.Sport.PoolSpec.Eight, start, 0, new Okey.Core.Sport.PoolShot(p.shot[0], p.shot[1], p.shot[2], p.shot[3]));
            table.Handle(0, new Command { kind = Intent.PoolShoot, ids = new[] { 0, 900, 0, 0 } });
            Assert.AreEqual(1, seen.views[0].parlor.shotSeq, "Toplar dönerken vurulmaz");
            Pass(seen, table, (float)run.Duration + 1);
            p = seen.views[0].parlor;
            Assert.AreEqual((int)Okey.Core.Sport.PoolStage.Aiming, p.stage);
            for (int i = 1; i < 16; i++)
            {
                Assert.AreEqual(Okey.Core.Sport.PoolTable.On(run.Final, i), Okey.Core.Sport.PoolTable.On(p.balls, i));
                if (Okey.Core.Sport.PoolTable.On(run.Final, i)) Assert.AreEqual(run.Final[i * 2], p.balls[i * 2]);
            }
        }

        [Test]
        public void PoolBotPlaysAndResignEndsTheMatch([Values(0, 1)] int variant)
        {
            var seen = new Output();
            var table = SportTable(seen, new RoomRules { Game = RoomRules.Bilardo, PoolVariant = variant, Stake = 500 });
            // Yavaş ve boşa bir vuruş: sıra bota geçer, bot ayrı iş parçacığında düşünüp vurur.
            table.Handle(0, new Command { kind = Intent.PoolShoot, ids = new[] { 180000, 60, 0, 0 } });
            for (int i = 0; i < 4000 && seen.views[0].parlor.shotSeq < 2; i++)
            {
                seen.Now += .05f;
                table.Tick(false);
                System.Threading.Thread.Sleep(1);
            }
            Assert.GreaterOrEqual(seen.views[0].parlor.shotSeq, 2, "Bot vurdu");
            for (int i = 0; i < 8000 && !(seen.views[0].parlor.turnSeat == 0 && seen.views[0].parlor.stage == 0) && seen.views[0].parlor.winners.Length == 0; i++)
            {
                seen.Now += .05f;
                table.Tick(false);
                System.Threading.Thread.Sleep(1);
            }
            table.Handle(0, new Command { kind = Intent.SportResign });
            Pass(seen, table, 1);
            CollectionAssert.AreEqual(new[] { 1 }, seen.views[0].parlor.winners);
            Assert.AreEqual(StakeLedger.DefaultStartingWallet - 500, seen.views[0].chairs[0].wallet);
        }
    }
}
