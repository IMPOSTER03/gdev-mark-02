using System.Collections.Generic;

public class HandResult
{
    public HandRank Rank { get; }

    public IReadOnlyList<int> TieBreakers { get; }

    public HandResult(
        HandRank rank,
        IEnumerable<int> tieBreakers
    )
    {
        Rank = rank;

        TieBreakers = new List<int>(
            tieBreakers
        ).AsReadOnly();
    }
}