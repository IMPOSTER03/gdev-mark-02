using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private PlayerSeatController playerSeatPrefab;
    [SerializeField] private Transform playersContainer;
    private readonly DeckManager deckManager = new DeckManager();
    private const int CardsPerPlayer = 3;
    private const int MaxPlayers = 4;
    private const int StartingChips = 1000;
    private readonly List<Player> players = new List<Player>();
    private readonly List<PlayerSeatController> playerSeats =new List<PlayerSeatController>();

    private readonly Vector2[] seatPositions =
    {
        new Vector2(0, -300),
        new Vector2(-650, 0),
        new Vector2(0, 300),
        new Vector2(650, 0)
    };
    private const int LocalPlayerIndex = 0;

    void Start()
    {
        InitialisePlayer();
        DealCards();
        CreatePlayerSeats();
        LogGameState();
        EvaluatePlayerHands();
        DetermineWinner();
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

    private void EvaluatePlayerHands()
    {
        foreach (Player player in players)
        {
            HandResult result =HandEvaluator.Evaluate(player.Hand);

            Debug.Log(
                $"{player.Name}: {result.Rank}, " +
                $"TieBreakers: " +
                $"{string.Join(", ", result.TieBreakers)}"
            );
        }   
    }

    private Player DetermineWinner()
    {
        Player winner = null;
        HandResult bestHand = null;

        foreach (Player player in players)
        {
            if (player.IsFolded)
            {
                continue;
            }

            HandResult currentHand =
                HandEvaluator.Evaluate(player.Hand);

            if (winner == null ||
                HandEvaluator.Compare(currentHand, bestHand) > 0)
            {
                winner = player;
                bestHand = currentHand;
            }
        }
        Debug.Log($"{winner.Name} is winner!!");
        return winner;
    }

    private void CreatePlayerSeats()
    {
        for (int i = 0; i < players.Count; i++)
        {
            PlayerSeatController seat = Instantiate(
                playerSeatPrefab,
                playersContainer
            );

            RectTransform rectTransform = seat.GetComponent<RectTransform>();

            rectTransform.anchoredPosition = seatPositions[i];

            bool isLocalPlayer = i == LocalPlayerIndex;
            seat.Initialize(players[i], isLocalPlayer);

            playerSeats.Add(seat);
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