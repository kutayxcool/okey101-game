using System;
using System.Collections.Generic;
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
        readonly float[] puffStart = new float[4];
        readonly float[] lightEnd = new float[4];
        readonly float[] clinkEnd = new float[4];
        readonly float[] lastEmote = new float[4];
        readonly HashSet<int> flippedTiles = new();
        readonly IMatchOutput session;
        GameState game;
        int turns, radioChannel = -1, radioSeekSeq;
        float radioVolume = .45f, radioTime = -1f;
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
                seats[s].flippedMask = 0;
                seats[s].sip = 0;
                seats[s].cig = 0;
                seats[s].cigLit = true;
                SetProp(s, PropState.Rest);
            }
            flippedTiles.Clear();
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
                case Intent.DrawStack:
                    if (!c.bot && v.Held.HasValue) { NotifyHeld(s); return; }
                    Draw(s, false);
                    break;
                case Intent.TakeDiscard:
                    if (!c.bot && v.Held.HasValue) { NotifyHeld(s); return; }
                    Draw(s, true, cmd.seat >= 0 ? cmd.seat : (s + 3) % 4, cmd.sub);
                    break;
                case Intent.Discard:
                {
                    int tileId = held >= 0 ? held : (cmd.ids != null && cmd.ids.Length == 1 ? cmd.ids[0] : -1);
                    int targetSeat = cmd.seat >= 0 ? cmd.seat : s;
                    if (game.Discard(s, tileId, targetSeat).Ok) c.selected = 0;
                    break;
                }
                case Intent.Meld:
                case Intent.Swap:
                {
                    int tileId = held >= 0 ? held : (cmd.ids != null && cmd.ids.Length == 1 ? cmd.ids[0] : -1);
                    if (game.AddToMeld(s, x, tileId, cmd.kind == Intent.Swap, cmd.sub == 1).Ok) c.selected = 0;
                    break;
                }
                case Intent.TakeFromMeld:
                {
                    if (!c.bot && v.Held.HasValue) { NotifyHeld(s); return; }
                    var rack = game.View(s).Rack;
                    if (game.TakeFromMeld(s, x, cmd.sub).Ok)
                    {
                        int slot = Array.IndexOf(rack, null);
                        if (slot >= 0 && game.View(s).Rack[slot].HasValue)
                            game.Pick(s, game.View(s).Rack[slot].Value.Id);
                        c.selected = 0;
                    }
                    break;
                }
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
                    if (game.OpenMelds(s, cmd.groups.Select(g => g.ids),
                        cmd.groups.Select(g => (g.hasPos, g.x, g.z, g.rotation))).Ok) c.selected = 0;
                    break;
                case Intent.MoveMeld:
                    game.MoveMeld(s, x, cmd.x, cmd.z, cmd.sub);
                    break;
                case Intent.Emote:
                    if ((uint)x >= Emotes.Lines.Length || session.Now - lastEmote[s] < 1.2f) return;
                    lastEmote[s] = session.Now;
                    session.Animate(new GameEvent(EventKind.Emote, s, null, x, ""));
                    return;
                case Intent.Reach:
                {
                    float rx = Math.Max(-1.6f, Math.Min(1.6f, cmd.x));
                    float rz = Math.Max(-2.2f, Math.Min(1.6f, cmd.z));
                    string coords = rx.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ";" +
                                    rz.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
                    session.Animate(new GameEvent(EventKind.Reach, s, null, -1, coords));
                    return;
                }
                case Intent.FlipTile:
                {
                    bool allowed = Array.FindIndex(v.Rack, t => t?.Id == x) >= 0;
                    if (!allowed)
                    {
                        for (int m = 0; m < v.Table.Length; m++)
                        {
                            if ((mode == RuleMode.Free || v.Table[m].Owner == s) &&
                                v.Table[m].Tiles.Any(t => t.Id == x))
                            {
                                allowed = true;
                                break;
                            }
                        }
                    }
                    if (!allowed) return;
                    bool nowFlipped = flippedTiles.Add(x);
                    if (!nowFlipped) flippedTiles.Remove(x);
                    session.Animate(new GameEvent(EventKind.MoveRack, s));
                    if (clients[s].HasValue)
                        session.Notify(clients[s].Value, nowFlipped ? "Taş ters çevrildi." : "Taş düz çevrildi.");
                    break;
                }
                case Intent.Radio:
                    // Only Seat 0 (the player sitting next to the radio) controls it.
                    if (s != 0) return;
                    radioChannel = Math.Max(-1, Math.Min(32, x));
                    radioVolume = Math.Max(0f, Math.Min(1f, cmd.x));
                    if (cmd.sub == 1 && cmd.z >= 0f)
                    {
                        radioTime = cmd.z;
                        radioSeekSeq++;
                    }
                    break;
                case Intent.StubCigarette:
                {
                    if (c.prop is not (PropState.CigaretteHand or PropState.CigaretteMouth or PropState.CigaretteUnlit or PropState.CigaretteLighting))
                        return;
                    c.prop = PropState.Rest;
                    c.cigLit = false;
                    c.cig = Chair.CigEmpty;
                    if (clients[s].HasValue) session.Notify(clients[s].Value, "Sigara küllükte söndürüldü.");
                    break;
                }
                case Intent.FlickCigarette:
                {
                    if (c.prop is not (PropState.CigaretteHand or PropState.CigaretteMouth or PropState.CigaretteUnlit or PropState.CigaretteLighting))
                        return;
                    bool wasLit = c.cigLit && c.cig < Chair.CigEmpty;
                    c.prop = PropState.Rest;
                    c.cigLit = false;
                    c.cig = Chair.CigEmpty;
                    float tx = Math.Max(-6f, Math.Min(6f, cmd.x));
                    float ty = Math.Max(0f, Math.Min(4f, cmd.value * .01f));
                    float tz = Math.Max(-6f, Math.Min(6f, cmd.z));
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    string payload = $"{tx.ToString("F3", inv)};{ty.ToString("F3", inv)};{tz.ToString("F3", inv)}";
                    session.Animate(new GameEvent(EventKind.FlickCigarette, s, null, wasLit ? 1 : 0, payload));
                    break;
                }
                default: return;
            }
            Publish();
        }

        void NotifyHeld(int s)
        {
            if (clients[s].HasValue)
                session.Notify(clients[s].Value, "Elinde taş varken 2. taşı alamazsın; önce elindeki taşı bırak.");
        }

        void UpdateSip(int s)
        {
            if (seats[s].prop == PropState.TeaMouth)
                seats[s].sip = (byte)Math.Min(Chair.Empty, Math.Round((session.Now - sipStart[s]) * 10));
        }

        bool UpdateProps(int s)
        {
            var c = seats[s];
            bool changed = false;
            if (c.prop == PropState.CigaretteMouth && c.cigLit)
            {
                c.cig = (byte)Math.Min(Chair.CigEmpty, Math.Round((session.Now - puffStart[s]) * 10));
                if (c.cig >= Chair.CigEmpty)
                {
                    c.cigLit = false;
                    c.prop = PropState.Rest;
                    if (clients[s].HasValue)
                        session.Notify(clients[s].Value, "Sigaran bitti! Paketten yeni sigara al (E) ve çakmakla yak (E).");
                    changed = true;
                }
            }
            if (c.prop == PropState.CigaretteLighting && session.Now >= lightEnd[s])
            {
                c.cigLit = true;
                c.cig = 0;
                c.prop = PropState.CigaretteHand;
                changed = true;
            }
            if (c.prop == PropState.TeaClink && session.Now >= clinkEnd[s])
            {
                c.sip = 0;
                c.prop = PropState.Rest;
                if (clients[s].HasValue)
                    session.Notify(clients[s].Value, "Taze çay geldi!");
                changed = true;
            }
            return changed;
        }

        bool SetProp(int s, PropState state)
        {
            var c = seats[s];
            UpdateSip(s);
            UpdateProps(s);
            bool valid = state switch
            {
                PropState.Rest => c.prop != PropState.Rest,
                PropState.TeaHand => (c.prop == PropState.Rest && c.sip < Chair.Empty) || c.prop == PropState.TeaMouth,
                PropState.TeaMouth => c.prop == PropState.TeaHand && c.sip < Chair.Empty,
                PropState.TeaClink => c.prop == PropState.Rest,
                PropState.CigaretteHand => (c.prop == PropState.Rest && c.cigLit && c.cig < Chair.CigEmpty) ||
                    c.prop is PropState.CigaretteMouth or PropState.CigaretteLighting,
                PropState.CigaretteMouth => c.prop == PropState.CigaretteHand && c.cigLit && c.cig < Chair.CigEmpty,
                PropState.CigaretteUnlit => c.prop == PropState.Rest,
                PropState.CigaretteLighting => c.prop == PropState.CigaretteUnlit,
                PropState.RosaryHand => c.prop is PropState.Rest or PropState.RosaryPull,
                PropState.RosaryPull => c.prop == PropState.RosaryHand,
                _ => false
            };
            if (!valid)
            {
                if (state == PropState.TeaHand && c.prop == PropState.Rest && c.sip >= Chair.Empty)
                {
                    if (clients[s].HasValue)
                        session.Notify(clients[s].Value, "Çay bitti! Tabağa bakıp kaşıkla tıngırdat (E) ki taze çay gelsin.");
                }
                else if (state == PropState.CigaretteHand && c.prop == PropState.Rest && (!c.cigLit || c.cig >= Chair.CigEmpty))
                {
                    if (clients[s].HasValue)
                        session.Notify(clients[s].Value, "Sigara bitti! Paketten yeni sigara al (E).");
                }
                else if (state == PropState.CigaretteLighting && c.prop != PropState.CigaretteUnlit)
                {
                    if (clients[s].HasValue)
                        session.Notify(clients[s].Value, c.prop is PropState.CigaretteHand or PropState.CigaretteMouth
                            ? "Sigaran zaten yanıyor." : "Önce paketten yeni sigara al (E).");
                }
                return false;
            }
            if (state == PropState.Rest)
            {
                if (c.prop is PropState.CigaretteUnlit or PropState.CigaretteLighting) c.cigLit = false;
            }
            if (state == PropState.TeaMouth) sipStart[s] = session.Now - c.sip * .1f;
            if (state == PropState.TeaClink) clinkEnd[s] = session.Now + 1.9f;
            if (state == PropState.CigaretteMouth) puffStart[s] = session.Now - c.cig * .1f;
            if (state == PropState.CigaretteUnlit) { c.cig = 0; c.cigLit = false; }
            if (state == PropState.CigaretteLighting) lightEnd[s] = session.Now + 1.35f;
            c.prop = state;
            return true;
        }

        void Draw(int s, bool pile, int fromSeat = -1, int tileIndex = -1)
        {
            var rack = game.View(s).Rack;
            var result = pile
                ? game.TakeDiscard(s, fromSeat < 0 ? (s + 3) % 4 : fromSeat, tileIndex)
                : game.DrawFromStack(s);
            if (!result.Ok) return;
            int empty = Array.IndexOf(rack, null);
            if (empty >= 0 && game.View(s).Rack[empty].HasValue)
                game.Pick(s, game.View(s).Rack[empty].Value.Id);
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

            bool propChanged = false;
            for (int i = 0; i < 4; i++) propChanged |= UpdateProps(i);
            if (propChanged) Publish();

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
                        if (e.TileId.HasValue) flippedTiles.Remove(e.TileId.Value);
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
                    UpdateProps(s);
                    var v = game.View(s);
                    seats[s].heldSlot = v.Held.HasValue ? Array.FindIndex(v.Rack, t => t?.Id == v.Held.Value.Id) : -1;
                    int fmask = 0;
                    for (int j = 0; j < 30; j++)
                        if (v.Rack[j].HasValue && flippedTiles.Contains(v.Rack[j].Value.Id)) fmask |= 1 << j;
                    seats[s].flippedMask = fmask;
                }
            }
            for (int s = 0; s < 4; s++)
            {
                if (!clients[s].HasValue) continue;
                var state = game == null ? new Snapshot { chairs = seats, me = s, mode = mode } : Snapshot.From(game.View(s), seats, turns);
                state.radioChannel = radioChannel;
                state.radioVolume = radioVolume;
                state.radioTime = radioTime;
                state.radioSeekSeq = radioSeekSeq;
                if (state.table != null && flippedTiles.Count > 0)
                {
                    foreach (var g in state.table)
                    {
                        int gm = 0;
                        for (int ti = 0; ti < g.ids.Length; ti++)
                            if (flippedTiles.Contains(g.ids[ti])) gm |= 1 << ti;
                        g.flippedMask = gm;
                    }
                }
                session.Deliver(clients[s].Value, state);
            }
        }
    }
}
