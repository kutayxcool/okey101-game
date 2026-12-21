using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Bot;

namespace Okey.Core.Casino
{
    public enum BjStage { Betting, Insurance, Playing, Settled }
    public enum BjOutcome { None, Win, Blackjack, Push, Lose, Bust }

    public sealed class BjHand
    {
        public readonly List<int> Cards = new();
        public int Bet;
        public bool Doubled, Done, SplitAces, FromSplit;
        public BjOutcome Outcome;
        public int Payout; // Hesaplaşmada geri dönen fiş (yatırılan dahil).
        public int Total => Blackjack.Value(Cards).total;
        public bool Soft => Blackjack.Value(Cards).soft;
        public bool Busted => Total > 21;
        public bool IsBlackjack => !FromSplit && Cards.Count == 2 && Total == 21;
    }

    // Yirmibir (Blackjack), krupiye bot: 6 deste, krupiye yumuşak 17'de durur, blackjack 3:2 öder,
    // as ya da 10'luk açık kartta krupiye gizli kartına bakar, sigorta 2:1, ikiye katlama (bölmeden sonra da),
    // en çok 4 ele bölme, bölünen aslar tek kart alır. Sunucuda çalışır; zamanlamayı Match yürütür.
    public sealed class Blackjack
    {
        public const int Seats = 4, MaxHands = 4;
        public static readonly int[] MinBets = { 100, 500, 1000, 5000 };

        readonly Shoe shoe;
        readonly List<BjHand>[] hands = Enumerable.Range(0, Seats).Select(_ => new List<BjHand>()).ToArray();
        readonly int[] bank = new int[Seats], insurance = new int[Seats], lastNet = new int[Seats], pendingBet = new int[Seats];
        readonly bool[] insuranceDecided = new bool[Seats];
        readonly List<int> dealer = new();

        public int MinBet { get; }
        public int MaxBet { get; }
        public BjStage Stage { get; private set; }
        public int TurnSeat { get; private set; } = -1;
        public int TurnHand { get; private set; }
        public int Round { get; private set; }
        public IReadOnlyList<int> Dealer => dealer;
        public bool HoleHidden => Stage is BjStage.Insurance or BjStage.Playing;
        public int DealerTotal => Value(HoleHidden ? dealer.Take(1).ToList() : dealer).total;
        public bool DealerBlackjack => dealer.Count == 2 && Value(dealer).total == 21;

        public Blackjack(Random random, int minBet = 100, Shoe shoe = null)
        {
            MinBet = Math.Max(1, minBet);
            MaxBet = MinBet * 100;
            this.shoe = shoe ?? new Shoe(random, 6, 78);
        }

        public static int CardValue(int id) => Math.Min(10, Cards.Rank(id));

        public static (int total, bool soft) Value(IReadOnlyList<int> cards)
        {
            int total = 0, aces = 0;
            foreach (int id in cards)
            {
                int r = Cards.Rank(id);
                if (r == 1) { aces++; total += 1; }
                else total += Math.Min(10, r);
            }
            bool soft = aces > 0 && total + 10 <= 21;
            return (soft ? total + 10 : total, soft);
        }

        public int Bank(int seat) => bank[seat];
        public void SetBank(int seat, int chips) => bank[seat] = Math.Max(0, chips);
        public IReadOnlyList<BjHand> Hands(int seat) => hands[seat];
        public int Insurance(int seat) => insurance[seat];
        public bool InsuranceDecided(int seat) => insuranceDecided[seat];
        public int LastNet(int seat) => lastNet[seat];
        public int PendingBet(int seat) => pendingBet[seat];
        public bool InRound(int seat) => hands[seat].Count > 0;
        public BjHand Current => TurnSeat >= 0 ? hands[TurnSeat][TurnHand] : null;

        // Bahis aşamasında koyulan bahis (öncekinin yerine). 0 bahsi geri alır.
        public bool PlaceBet(int seat, int amount)
        {
            if (Stage != BjStage.Betting || (uint)seat >= Seats) return false;
            if (amount != 0 && (amount < MinBet || amount > MaxBet)) return false;
            if (amount > bank[seat] + pendingBet[seat]) return false;
            bank[seat] += pendingBet[seat] - amount;
            pendingBet[seat] = amount;
            return true;
        }

        public bool AnyBet => pendingBet.Any(b => b > 0);

        public bool Deal()
        {
            if (Stage != BjStage.Betting || !AnyBet) return false;
            if (shoe.NeedsShuffle) shoe.Shuffle();
            Round++;
            Array.Clear(lastNet, 0, Seats);
            Array.Clear(insurance, 0, Seats);
            Array.Clear(insuranceDecided, 0, Seats);
            dealer.Clear();
            for (int s = 0; s < Seats; s++)
            {
                hands[s].Clear();
                if (pendingBet[s] > 0) hands[s].Add(new BjHand { Bet = pendingBet[s] });
                pendingBet[s] = 0;
            }
            for (int pass = 0; pass < 2; pass++)
            {
                for (int s = 0; s < Seats; s++)
                    if (hands[s].Count > 0) hands[s][0].Cards.Add(shoe.Draw());
                dealer.Add(shoe.Draw());
            }
            foreach (var h in hands.SelectMany(x => x))
                if (h.IsBlackjack) h.Done = true;

            if (Cards.Rank(dealer[0]) == 1)
            {
                Stage = BjStage.Insurance;
                for (int s = 0; s < Seats; s++)
                    insuranceDecided[s] = hands[s].Count == 0 || bank[s] < hands[s][0].Bet / 2 || hands[s][0].Bet / 2 == 0;
                if (insuranceDecided.All(d => d)) ResolvePeek();
                return true;
            }
            ResolvePeek();
            return true;
        }

        public bool Insure(int seat, bool take)
        {
            if (Stage != BjStage.Insurance || (uint)seat >= Seats || insuranceDecided[seat]) return false;
            insuranceDecided[seat] = true;
            if (take)
            {
                int cost = hands[seat][0].Bet / 2;
                bank[seat] -= cost;
                insurance[seat] = cost;
            }
            if (insuranceDecided.All(d => d)) ResolvePeek();
            return true;
        }

        void ResolvePeek()
        {
            bool peek = CardValue(dealer[0]) == 10 || Cards.Rank(dealer[0]) == 1;
            if (peek && DealerBlackjack) { Settle(); return; }
            Stage = BjStage.Playing;
            TurnSeat = -1;
            Advance();
        }

        void Advance()
        {
            for (int s = 0; s < Seats; s++)
                for (int h = 0; h < hands[s].Count; h++)
                    if (!hands[s][h].Done)
                    {
                        TurnSeat = s;
                        TurnHand = h;
                        return;
                    }
            TurnSeat = -1;
            PlayDealer();
        }

        bool IsTurn(int seat) => Stage == BjStage.Playing && seat == TurnSeat && TurnSeat >= 0;

        public bool CanDouble(int seat) => IsTurn(seat) && Current.Cards.Count == 2 && !Current.SplitAces && bank[seat] >= Current.Bet;
        public bool CanSplit(int seat) => IsTurn(seat) && Current.Cards.Count == 2 && !Current.SplitAces
            && hands[seat].Count < MaxHands && bank[seat] >= Current.Bet
            && CardValue(Current.Cards[0]) == CardValue(Current.Cards[1]);

        public bool Hit(int seat)
        {
            if (!IsTurn(seat)) return false;
            var h = Current;
            h.Cards.Add(shoe.Draw());
            if (h.Total >= 21) Finish(h);
            return true;
        }

        public bool Stand(int seat)
        {
            if (!IsTurn(seat)) return false;
            Finish(Current);
            return true;
        }

        public bool Double(int seat)
        {
            if (!CanDouble(seat)) return false;
            var h = Current;
            bank[seat] -= h.Bet;
            h.Bet *= 2;
            h.Doubled = true;
            h.Cards.Add(shoe.Draw());
            Finish(h);
            return true;
        }

        public bool Split(int seat)
        {
            if (!CanSplit(seat)) return false;
            var h = Current;
            bool aces = Cards.Rank(h.Cards[0]) == 1;
            bank[seat] -= h.Bet;
            var second = new BjHand { Bet = h.Bet, FromSplit = true, SplitAces = aces };
            second.Cards.Add(h.Cards[1]);
            h.Cards.RemoveAt(1);
            h.FromSplit = true;
            h.SplitAces = aces;
            hands[seat].Insert(TurnHand + 1, second);
            h.Cards.Add(shoe.Draw());
            second.Cards.Add(shoe.Draw());
            foreach (var x in new[] { h, second })
                if (aces || x.Total >= 21) x.Done = true;
            if (h.Done) Advance();
            return true;
        }

        void Finish(BjHand h)
        {
            h.Done = true;
            Advance();
        }

        void PlayDealer()
        {
            bool anyLive = hands.SelectMany(x => x).Any(h => !h.Busted && !h.IsBlackjack);
            if (anyLive)
                while (Value(dealer).total < 17) dealer.Add(shoe.Draw());
            Settle();
        }

        void Settle()
        {
            TurnSeat = -1;
            int d = Value(dealer).total;
            bool dealerBj = DealerBlackjack;
            for (int s = 0; s < Seats; s++)
            {
                if (hands[s].Count == 0) continue;
                int staked = insurance[s], returned = 0;
                if (insurance[s] > 0 && dealerBj) returned += insurance[s] * 3;
                foreach (var h in hands[s])
                {
                    staked += h.Bet;
                    if (h.Busted) h.Outcome = BjOutcome.Bust;
                    else if (dealerBj) h.Outcome = h.IsBlackjack ? BjOutcome.Push : BjOutcome.Lose;
                    else if (h.IsBlackjack) h.Outcome = BjOutcome.Blackjack;
                    else if (d > 21 || h.Total > d) h.Outcome = BjOutcome.Win;
                    else h.Outcome = h.Total == d ? BjOutcome.Push : BjOutcome.Lose;
                    h.Done = true;
                    h.Payout = h.Outcome switch
                    {
                        BjOutcome.Blackjack => h.Bet + h.Bet * 3 / 2,
                        BjOutcome.Win => h.Bet * 2,
                        BjOutcome.Push => h.Bet,
                        _ => 0
                    };
                    returned += h.Payout;
                }
                bank[s] += returned;
                lastNet[s] = returned - staked;
            }
            Stage = BjStage.Settled;
        }

        // Hesaplaşmadan sonra yeni bahis turu. Kartlar bir sonraki dağıtıma kadar masada görünür kalır.
        public void NewRound()
        {
            if (Stage != BjStage.Settled) return;
            Stage = BjStage.Betting;
        }

        public void ClearTable()
        {
            for (int s = 0; s < Seats; s++) hands[s].Clear();
            dealer.Clear();
        }

        public static string OutcomeText(BjOutcome o) => o switch
        {
            BjOutcome.Win => "Kazandı", BjOutcome.Blackjack => "Blackjack!", BjOutcome.Push => "Berabere",
            BjOutcome.Lose => "Kaybetti", BjOutcome.Bust => "Battı", _ => ""
        };
    }

    // Krupiyeye karşı oynayan bot. Zor: temel strateji; Orta: sade kurallar; Kolay: 15'e kadar çeker.
    public static class BlackjackBot
    {
        public enum Move { Hit, Stand, Double, Split }

        public static int ChooseBet(Blackjack g, int seat, Random r, Difficulty d)
        {
            int bank = g.Bank(seat) + g.PendingBet(seat);
            if (bank < g.MinBet) return 0;
            int units = d == Difficulty.Easy ? 1 + r.Next(5) : 1 + r.Next(3);
            return Math.Min(bank, Math.Min(g.MaxBet, g.MinBet * units));
        }

        public static bool TakeInsurance(Difficulty d, Random r) => d == Difficulty.Easy && r.Next(3) == 0;

        public static Move Choose(Blackjack g, int seat, Random r, Difficulty d)
        {
            var h = g.Current;
            int up = Blackjack.CardValue(g.Dealer[0]);
            if (up == 1) up = 11;
            int total = h.Total;
            bool soft = h.Soft;
            if (d == Difficulty.Easy) return total < 15 ? Move.Hit : Move.Stand;
            if (d == Difficulty.Normal)
            {
                if (g.CanSplit(seat) && Cards.Rank(h.Cards[0]) is 1 or 8) return Move.Split;
                if (g.CanDouble(seat) && !soft && total == 11) return Move.Double;
                if (soft) return total < 18 ? Move.Hit : Move.Stand;
                return total < 12 || (total < 17 && up >= 7) ? Move.Hit : Move.Stand;
            }

            if (g.CanSplit(seat))
            {
                int p = Blackjack.CardValue(h.Cards[0]);
                bool split = p switch
                {
                    1 => true, 8 => true, 10 => false, 5 => false,
                    9 => up is >= 2 and <= 9 && up != 7,
                    7 => up <= 7, 6 => up <= 6, 4 => up is 5 or 6,
                    2 or 3 => up <= 7,
                    _ => false
                };
                if (split) return Move.Split;
            }
            bool canDouble = g.CanDouble(seat);
            if (soft)
            {
                int other = total - 11;
                if (canDouble)
                {
                    if (other is 2 or 3 && up is 5 or 6) return Move.Double;
                    if (other is 4 or 5 && up is >= 4 and <= 6) return Move.Double;
                    if (other == 6 && up is >= 3 and <= 6) return Move.Double;
                    if (other == 7 && up is >= 2 and <= 6) return Move.Double;
                }
                if (total >= 19) return Move.Stand;
                if (total == 18) return up >= 9 ? Move.Hit : Move.Stand;
                return Move.Hit;
            }
            if (canDouble)
            {
                if (total == 11) return Move.Double;
                if (total == 10 && up <= 9) return Move.Double;
                if (total == 9 && up is >= 3 and <= 6) return Move.Double;
            }
            if (total >= 17) return Move.Stand;
            if (total >= 13) return up <= 6 ? Move.Stand : Move.Hit;
            if (total == 12) return up is >= 4 and <= 6 ? Move.Stand : Move.Hit;
            return Move.Hit;
        }
    }
}
