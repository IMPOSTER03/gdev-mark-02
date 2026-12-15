
using System;
using System.Collections.Generic;
using System.Linq;

public static class HandEvaluator
{
    public static HandResult Evaluate(IReadOnlyList<Card> hand)
    {
        if (hand == null || hand.Count != 3)
        {
            throw new ArgumentException(
                "A Teen Patti hand must contain exactly 3 cards."
            );
        }

        int[] ranks = hand
            .Select(card => (int)card.Rank)
            .OrderByDescending(rank => rank)
            .ToArray();

        bool sameSuit = hand.All(card => card.Suit == hand[0].Suit);

        bool isTrail = ranks[0] == ranks[1] &&ranks[1] == ranks[2];

        int sequenceStrength = GetSequenceStrength(ranks);

        bool isSequence = sequenceStrength > 0;

        // 1. Trail
        if (isTrail)
        {
            return new HandResult(
                HandRank.Trail,
                new[] { ranks[0] }
            );
        }

        // 2. Pure Sequence
        if (isSequence && sameSuit)
        {
            return new HandResult(
                HandRank.PureSequence,
                new[] { sequenceStrength }
            );
        }

        // 3. Sequence
        if (isSequence)
        {
            return new HandResult(
                HandRank.Sequence,
                new[] { sequenceStrength }
            );
        }

        // 4. Color
        if (sameSuit)
        {
            return new HandResult(
                HandRank.Color,
                ranks
            );
        }

        // 5. Pair
        if (ranks[0] == ranks[1])
        {
            return new HandResult(
                HandRank.Pair,
                new[] { ranks[0], ranks[2] }
            );
        }

        if (ranks[1] == ranks[2])
        {
            return new HandResult(
                HandRank.Pair,
                new[] { ranks[1], ranks[0] }
            );
        }

        // 6. High Card
        return new HandResult(
            HandRank.HighCard,
            ranks
        );
    }

    private static int GetSequenceStrength(int[] ranks)
    {
        // A-K-Q: Highest sequence
        if (ranks[0] == 14 &&
            ranks[1] == 13 &&
            ranks[2] == 12)
        {
            return 14;
        }

        // A-2-3: Second-highest sequence
        if (ranks[0] == 14 &&
            ranks[1] == 3 &&
            ranks[2] == 2)
        {
            return 13;
        }

        // Remaining normal sequences
        if (ranks[0] - ranks[1] == 1 &&
            ranks[1] - ranks[2] == 1)
        {
            return ranks[0] - 1;
        }

        // Not a sequence
        return 0;
    }

    public static int Compare(HandResult first,HandResult second)
    {
        if (first.Rank != second.Rank)
        {
            return ((int)first.Rank).CompareTo((int)second.Rank);
        }

        for (int i = 0; i < first.TieBreakers.Count; i++)
        {
            if (first.TieBreakers[i] != second.TieBreakers[i])
            {
                return first.TieBreakers[i].CompareTo(second.TieBreakers[i]);
            }
        }

        return 0;
    }
}