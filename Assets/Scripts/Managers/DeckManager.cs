using System;
using System.Collections.Generic;
using UnityEditor.PackageManager;

public class DeckManager
{
    private readonly Random random = new Random();
    private List<Card> deck = new List<Card>();
    public int RemainingCards => deck.Count;

    public void GenerateDeck()
    {
        deck.Clear();
        foreach (Suit suit in Enum.GetValues(typeof(Suit)))
        {
            foreach (Rank rank in Enum.GetValues(typeof(Rank)))
            {
                Card card = new Card(rank, suit);
                deck.Add(card);
            }
        }
    }

    public Card DrawCard()
    {
        if (deck.Count == 0)
        {
            throw new InvalidOperationException("The deck is empty.");
        }

        int lastIndex = deck.Count - 1;
        Card card = deck[lastIndex];

        deck.RemoveAt(lastIndex);

        return card;
    }

    public void ShuffleDeck()
    {
        for(int i = deck.Count - 1; i > 0; i--)
        {
            int randomIndex = random.Next(0, i + 1);
            Card temp = deck[randomIndex];
            deck[randomIndex] = deck[i];
            deck[i] = temp;
        }
    }
}