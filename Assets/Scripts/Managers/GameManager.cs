using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private CardController cardPrefab;
    [SerializeField] private Transform playerHand;
    private readonly DeckManager deckManager = new DeckManager();
    private const int CardsPerPlayer = 3;
    private const int MaxPlayers = 4;
    private const int StartingChips = 1000;
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        InitialisePlayer();
        DealCards();
        RenderPlayerHand(players[0]);
        LogGameState();
    }

    private void CreateCard(Card card)
    {
        CardController cardView = Instantiate(
            cardPrefab,
            playerHand
        );

        cardView.SetCard(card);
    }

    private void InitialisePlayer()
    {
        players.Clear();
        for(int i = 0; i < MaxPlayers; i++)
        {
            Player player = new Player($"player-{i + 1}", $"Player {i + 1}", 1000);
            players.Add(player);
        }
    }

    private void DealCards()
    {
        deckManager.GenerateDeck();
        deckManager.ShuffleDeck();
        foreach (Player player in players)
        {
            player.ClearHand();
        }
        for(int i = 0; i < CardsPerPlayer; i++)
        {
            foreach (Player player in players)
            {
                Card card = deckManager.DrawCard();
                player.AddCard(card);                
            }
        }
    }

    private void RenderPlayerHand(Player player)
    {
        foreach (Card card in player.Hand)
        {
            CreateCard(card);
        }
    }

    private void LogGameState()
    {
        foreach (Player player in players)
        {
            Debug.Log(
                $"{player.Name}: {player.Hand.Count} cards, " +
                $"{player.Chips} chips"
            );
        }

        Debug.Log(
            $"Remaining cards: {deckManager.RemainingCards}"
        );
    }
}