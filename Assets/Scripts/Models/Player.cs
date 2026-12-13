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
    public int CurrentBet { get; private set; }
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

    public void PlaceBet(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (amount > Chips)
        {
            throw new InvalidOperationException("Insufficient chips.");
        }

        if (IsFolded)
        {
            throw new InvalidOperationException("Folded player cannot place a bet.");
        }
        Chips -= amount;
        CurrentBet += amount;
    }

    public void AddChips(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        Chips += amount;
    }

    public void ResetForNewRound()
    {
        CurrentBet = 0;
        IsFolded = false;
        ClearHand();
    }
}