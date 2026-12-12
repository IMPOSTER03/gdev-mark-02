using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class Player
{
    private const int MaxHandSize = 3;

    private readonly List<Card> hand = new List<Card>();

    public string Id { get; }
    public string Name { get; }
    public int Chips { get; private set; }
    public bool IsFolded { get; private set; }

    public IReadOnlyList<Card> Hand => hand.AsReadOnly();

    public Player(string id, string name, int chips)
    {
        // Your implementation
        if(chips < 0)
        {
            throw new  ArgumentOutOfRangeException("Negative chips not allowed");
        }
        Id = id;
        Name = name;
        Chips = chips;
        IsFolded = false;
    }

    public void AddCard(Card card)
    {
        // Your implementation
        if(Hand.Count >= MaxHandSize)
        {
            throw new InvalidOperationException("Player already has 3 cards");
        }
        if (card is null)
        {
            throw new ArgumentNullException(nameof(card));
        }
        hand.Add(card);
    }

    public void ClearHand()
    {
        // Your implementation
        hand.Clear();
    }

    public void Fold()
    {
        // Your implementation
        IsFolded = true;
    }
}