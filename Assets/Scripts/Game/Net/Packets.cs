using System;
using System.Linq;
using Okey.Core;

namespace Okey.Game
{
    public enum PropState { Rest, TeaHand, TeaMouth, CigaretteHand, CigaretteMouth }

    public enum Intent
    {
        Start, Pick, DrawStack, TakeDiscard, Drop, Discard, Meld, Swap, Select, OpenMelds,
        MoveRack, Prop, ConfirmEnd, NewHand
    }

    [Serializable]
    public class Group
    {
        public int[] ids;
        public int owner;
        public int[] faces;
    }

    [Serializable]
    public class Command
    {
        public Intent kind;
        public int value;
        public int[] ids;
        public Group[] groups;
    }

    // Wire types are an allowlist. Rack IDs encode faces, so only send slot masks for peers.
    [Serializable]
    public class Chair
    {
        public string name;
        public int avatar, selected, occupied, heldSlot = -1;
        public PropState prop;
        public byte sip; // Tenths of a second consumed, including the current sip.
        public const byte Empty = 120;
        public bool bot, confirmed;
        public int[] discards;
        public int score, total, penalty;
        public Opening opening;
    }

    [Serializable]
    public class Snapshot
    {
        public Chair[] chairs;
        public int me, dealer, turn, count, indicator, held, taken, winner, turns;
        public int[] rack;
        public bool playing, finalized;
        public Phase phase;
        public RuleMode mode;
        public Group[] table;
        public Face Wild => new Tile(indicator).IndicatorOkey();

        public static Snapshot From(GameView v, Chair[] chairs, int turns)
        {
            for (int i = 0; i < 4; i++)
            {
                var p = v.Seats[i];
                var c = chairs[i];
                c.occupied = 0;
                for (int j = 0; j < 30; j++) if (p.Occupied[j]) c.occupied |= 1 << j;
                c.selected &= c.occupied;
                c.discards = p.Discards.Select(t => t.Id).ToArray();
                c.score = p.HandScore ?? 0;
                c.total = p.Total;
                c.penalty = p.Penalties;
                c.confirmed = p.Confirmed;
                c.opening = p.Opening;
            }
            return new Snapshot
            {
                chairs = chairs, playing = true, me = v.Seat, turn = v.Turn, turns = turns,
                dealer = v.Dealer, phase = v.Phase, mode = v.Mode, count = v.StackCount,
                indicator = v.Indicator.Id, held = v.Held?.Id ?? -1, taken = v.Taken?.Id ?? -1,
                winner = v.Finisher ?? -1, finalized = v.Finalized,
                rack = v.Rack.Select(t => t?.Id ?? -1).ToArray(),
                table = v.Table.Select(m => new Group { owner = m.Owner,
                    ids = m.Tiles.Select(t => t.Id).ToArray(), faces = m.Faces.Select(f => f.Index).ToArray()
                }).ToArray()
            };
        }
    }
}
