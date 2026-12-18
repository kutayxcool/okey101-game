using System;
using System.Linq;
using Okey.Core;
using Okey.Core.Bot;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Okey.Tests.Game")]

namespace Okey.Game
{
    internal interface IMatchOutput
    {
        float Now { get; }
        void Deliver(ulong id, Snapshot state);
        void Animate(GameEvent action);
        void Notify(ulong id, string message);
        void Log(string message);
    }

    // This object exists only on the server. Never serialize it.
    internal sealed class Match
    {
        readonly RuleMode mode;
        readonly Random random;
        readonly BotPlayer bot;
        readonly Chair[] seats = Enumerable.Range(0, 4).Select(_ => new Chair()).ToArray();
        readonly ulong?[] clients = new ulong?[4];
        readonly float[] sipStart = new float[4];
        readonly IMatchOutput session;
        GameState game;
        int turns;
        BotAction pending;
        float next, restart, teaAt;
        int drinking = -1;
        float Delay => .8f + (float)random.NextDouble() * 1.2f;

        public Match(IMatchOutput session, RuleMode mode, Difficulty difficulty, Random random)
        {
            this.session = session;
            this.mode = mode;
            this.random = random;
            bot = new BotPlayer(difficulty);
        }

        public int Seat(ulong id) => Array.IndexOf(clients, (ulong?)id);
        public bool Join(ulong id, string name, int avatar)
        {
            if (Seat(id) >= 0) return true;
            if (string.IsNullOrWhiteSpace(name) || name.Length > 18 || name.StartsWith("Bot · ", StringComparison.OrdinalIgnoreCase) ||
                name.Any(c => char.IsControl(c) || c == '<' || c == '>')) return false;
            int s = Array.FindIndex(seats, p => string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase));
            if (s < 0 && game == null) s = Array.IndexOf(clients, null);
            if (s < 0 || clients[s].HasValue) return false;
            clients[s] = id;
            seats[s].bot = false;
            seats[s].name = name;
            seats[s].avatar = Math.Max(0, Math.Min(avatar, 3));
            if (pending?.Seat == s) pending = null;
            if (drinking == s)
            {
                drinking = -1;
                SetProp(s, PropState.Rest);
            }
            session.Log($"OKEY connected {name} seat={s} humans={clients.Count(x => x.HasValue)}");
            Publish();
            return true;
        }

        public void Leave(ulong id)
        {
            int s = Seat(id);
            if (s < 0) return;
            clients[s] = null;
            if (game == null) seats[s] = new Chair();
            else
            {
                seats[s].bot = true;
                seats[s].selected = 0;
                SetProp(s, PropState.Rest);
                next = session.Now + Delay;
                session.Log($"OKEY bot takeover seat={s}");
            }
            Publish();
        }

        void Deal()
        {
            if (game == null)
            {
                for (int s = 0; s < 4; s++)
                {
                    if (clients[s].HasValue) continue;
                    int avatar = Enumerable.Range(0, 4).First(a => !seats.Any(c => c.name != null && c.avatar == a));
                    seats[s] = new Chair { name = "Bot · " + new[] { "Hasan", "Nihat", "Can", "Ali" }[avatar],
                        bot = true, avatar = avatar };
                }
                game = new GameState(random, mode);
            }
            else game.NewHand();
            for (int s = 0; s < seats.Length; s++)
            {
                seats[s].selected = 0;
                SetProp(s, PropState.Rest);
            }
            turns = 0;
            pending = null;
            drinking = -1;
            teaAt = session.Now + 12;
            next = session.Now + Delay;
            Publish();
        }

        public void Handle(int s, Command cmd)
        {
            if (s < 0 || cmd == null) return;
            if (game == null)
            {
                if (s == 0 && cmd.kind == Intent.Start) Deal();
                return;
            }
            var v = game.View(s);
            int held = v.Held?.Id ?? -1;
            int x = cmd.value;
            var c = seats[s];
            switch (cmd.kind)
            {
                case Intent.NewHand:
                    if (s == 0 && game.Finalized) Deal();
                    return;
                case Intent.Prop:
                    if (!SetProp(s, (PropState)x)) return;
                    break;
                case Intent.ConfirmEnd: game.ConfirmEnd(s); break;
                case Intent.Pick:
                    if (game.Pick(s, x).Ok) c.selected = 0;
                    break;
                case Intent.Drop: game.Drop(s); break;
                case Intent.DrawStack: Draw(s, false); break;
                case Intent.TakeDiscard: Draw(s, true); break;
                case Intent.Discard: game.Discard(s, held); break;
                case Intent.Meld:
                case Intent.Swap: game.AddToMeld(s, x, held, cmd.kind == Intent.Swap); break;
                case Intent.Select:
                case Intent.MoveRack:
                    var ids = cmd.ids;
                    if (ids == null || ids.Length > 30 || ids.Distinct().Count() != ids.Length) return;
                    int mask = 0;
                    foreach (int id in ids)
                    {
                        int index = Array.FindIndex(v.Rack, t => t?.Id == id);
                        if (index < 0) return;
                        mask |= 1 << index;
                    }
                    if (cmd.kind == Intent.Select)
                    {
                        if (v.Held.HasValue) game.Drop(s);
                        c.selected = mask;
                    }
                    else
                    {
                        if (x < 0 || x > 30 - ids.Length)
                        {
                            session.Notify(clients[s].Value, "Seçim bu yuvadan itibaren sığmıyor.");
                            return;
                        }
                        foreach (int id in ids)
                        {
                            game.MoveRackTile(s, id, x / 15, x % 15);
                            x++;
                        }
                        c.selected = 0;
                    }
                    break;
                case Intent.OpenMelds:
                    if (cmd.groups == null || cmd.groups.Any(g => g?.ids == null)) return;
                    if (game.OpenMelds(s, cmd.groups.Select(g => g.ids)).Ok) c.selected = 0;
                    break;
                default: return;
            }
            Publish();
        }

        void UpdateSip(int s)
        {
            if (seats[s].prop == PropState.TeaMouth)
                seats[s].sip = (byte)Math.Min(Chair.Empty, Math.Round((session.Now - sipStart[s]) * 10));
        }

        bool SetProp(int s, PropState state)
        {
            var c = seats[s];
            bool valid = state switch
            {
                PropState.Rest => c.prop != PropState.Rest,
                PropState.TeaHand => c.prop is PropState.Rest or PropState.TeaMouth,
                PropState.TeaMouth => c.prop == PropState.TeaHand,
                PropState.CigaretteHand => c.prop is PropState.Rest or PropState.CigaretteMouth,
                PropState.CigaretteMouth => c.prop == PropState.CigaretteHand,
                _ => false
            };
            if (!valid) return false;
            UpdateSip(s);
            if (state == PropState.Rest) c.sip = 0;
            if (state == PropState.TeaMouth) sipStart[s] = session.Now - c.sip * .1f;
            c.prop = state;
            return true;
        }

        void Draw(int s, bool pile)
        {
            var rack = game.View(s).Rack;
            var result = pile ? game.TakeDiscard(s) : game.DrawFromStack(s);
            if (!result.Ok) return;
            game.Pick(s, game.View(s).Rack[Array.IndexOf(rack, null)].Value.Id);
            seats[s].selected = 0;
        }

        public void Tick(bool autoStart)
        {
            if (game == null)
            {
                if (autoStart && clients.Count(x => x.HasValue) >= 2) Deal();
                return;
            }
            if (game.Finalized)
            {
                if (session.Now >= restart) Deal();
                return;
            }
            if (game.Phase == Phase.HandEnd)
            {
                bool changed = false;
                for (int i = 0; i < 4; i++)
                    if (seats[i].bot && !seats[i].confirmed) changed |= game.ConfirmEnd(i).Ok;
                if (changed) Publish();
                return;
            }

            if (session.Now >= teaAt)
            {
                if (drinking < 0)
                {
                    drinking = Array.FindIndex(seats, c => c.bot && c != seats[game.Turn]);
                    if (drinking >= 0) SetProp(drinking, PropState.TeaHand);
                }
                else if (seats[drinking].prop == PropState.TeaHand) SetProp(drinking, PropState.TeaMouth);
                else
                {
                    SetProp(drinking, PropState.Rest);
                    drinking = -1;
                }
                teaAt = session.Now + (drinking < 0 ? random.Next(15, 32) : Delay);
                if (seats.Any(c => c.bot)) Publish();
            }
            int s = game.Turn;
            if (!seats[s].bot || session.Now < next) return;
            next = session.Now + Delay;
            if (pending != null)
            {
                pending.Execute(game);
                pending = null;
            }
            else
            {
                var v = game.View(s);
                // A departing human may have left only jokers, unlike a bot-planned hand.
                if (v.Phase == Phase.MustDiscard && v.Hand.All(t => t.IsJoker(v.Okey)))
                {
                    if (v.Held.HasValue) game.Discard(s, v.Held.Value.Id);
                    else game.Pick(s, v.Hand.First().Id);
                }
                else
                {
                    var a = bot.DecideAction(v);
                    switch (a.Kind)
                    {
                        case ActionKind.Draw:
                        case ActionKind.TakeDiscard:
                            Draw(s, a.Kind == ActionKind.TakeDiscard);
                            break;
                        case ActionKind.Discard:
                        case ActionKind.Swap:
                        case ActionKind.Add:
                            game.Pick(s, a.TileId);
                            pending = a;
                            break;
                        default: a.Execute(game); break;
                    }
                }
            }
            Publish();
        }

        void Publish()
        {
            if (game != null)
            {
                while (game.TryDequeue(out var e))
                {
                    if (e.Kind == EventKind.Discard)
                    {
                        turns++;
                        next = session.Now + Delay;
                    }
                    if (e.Kind == EventKind.Finalized) restart = session.Now + 10;
                    if (e.Kind == EventKind.Error)
                    {
                        if (e.Seat >= 0 && clients[e.Seat].HasValue) session.Notify(clients[e.Seat].Value, e.Message);
                        continue;
                    }
                    session.Animate(e);
                }
                for (int s = 0; s < 4; s++)
                {
                    UpdateSip(s);
                    var v = game.View(s);
                    seats[s].heldSlot = v.Held.HasValue ? Array.FindIndex(v.Rack, t => t?.Id == v.Held.Value.Id) : -1;
                }
            }
            for (int s = 0; s < 4; s++)
            {
                if (!clients[s].HasValue) continue;
                var state = game == null ? new Snapshot { chairs = seats, me = s } : Snapshot.From(game.View(s), seats, turns);
                session.Deliver(clients[s].Value, state);
            }
        }
    }
}
