using System.Collections.Generic;
using UnityEngine;
using System;

public class GameManager : MonoBehaviour
{
    // Inspector References
    [SerializeField] private PlayerSeatController playerSeatPrefab;
    [SerializeField] private Transform playersContainer;

    // Managers
    private readonly DeckManager deckManager = new DeckManager();
    private readonly TurnManager turnManager = new TurnManager();
    private readonly BettingManager bettingManager = new BettingManager();

    // Game Configuration
    private const int CardsPerPlayer = 3;
    private const int MaxPlayers = 4;
    private const int StartingChips = 1000;
    private const int LocalPlayerIndex = 0;

    // Players and UI Seats
    private readonly List<Player> players = new List<Player>();

    private readonly List<PlayerSeatController> playerSeats =
        new List<PlayerSeatController>();

    // Round State
    public RoundState State { get; private set; } = RoundState.Waiting;

    // Seat Positions
    private readonly Vector2[] seatPositions =
    {
        new Vector2(0, -220),
        new Vector2(-650, 0),
        new Vector2(0, 300),
        new Vector2(650, 0)
    };
    public int Pot => bettingManager.Pot;

    public int CurrentBet => bettingManager.CurrentBet;

    public Player CurrentPlayer =>
        State == RoundState.Betting
            ? turnManager.CurrentPlayer
            : null;

    public int AmountToCall =>
        CurrentPlayer != null
            ? bettingManager.GetAmountToCall(CurrentPlayer)
            : 0;

    public string WinnerMessage { get; private set; } = "";

    public bool CanStartNewRound =>
        State == RoundState.Completed &&
        players.FindAll(player => player.Chips > 0).Count >= 2;
    public event Action OnGameStateChanged;

    private void Start()
    {
        InitialisePlayer();

        StartNewRound();

        // Uncomment for testing
        // TestRound();
    }

    // ==========================================
    // PLAYER INITIALIZATION
    // ==========================================

    private void InitialisePlayer()
    {
        players.Clear();

        for (int i = 0; i < MaxPlayers; i++)
        {
            Player player = new Player(
                $"player-{i + 1}",
                $"Player {i + 1}",
                StartingChips
            );

            players.Add(player);
        }
    }

    // ==========================================
    // ROUND MANAGEMENT
    // ==========================================

    public void StartNewRound()
    {
        if (State != RoundState.Waiting &&
            State != RoundState.Completed)
        {
            return;
        }
        WinnerMessage = "";
        bettingManager.Reset();

        foreach (Player player in players)
        {
            player.ResetForNewRound();

            // Players without chips cannot participate
            if (player.Chips == 0)
            {
                player.Fold();
            }
        }

        if (HasInsufficientPlayers())
        {
            State = RoundState.Completed;

            RefreshAllSeats();

            foreach (PlayerSeatController seat in playerSeats)
            {
                seat.RenderHand();
            }
            WinnerMessage = "Not enough players with chips.";
            OnGameStateChanged?.Invoke();

            Debug.Log("Not enough players with chips.");

            return;
        }

        State = RoundState.Dealing;

        DealCards();

        // Create seats only during the first round
        if (playerSeats.Count == 0)
        {
            CreatePlayerSeats();
        }
        else
        {
            foreach (PlayerSeatController seat in playerSeats)
            {
                seat.RefreshPlayerInfo();
                seat.RenderHand();
            }
        }

        turnManager.Initialize(players);

        // Skip the first player if they are sitting out
        if (turnManager.CurrentPlayer.IsFolded)
        {
            turnManager.MoveToNextPlayer(
                bettingManager.CurrentBet
            );
        }

        State = RoundState.Betting;

        LogGameState();

        LogCurrentTurn();
        RefreshAllSeats();
        OnGameStateChanged?.Invoke();
    }

    private bool HasInsufficientPlayers()
    {
        int eligiblePlayers = 0;

        foreach (Player player in players)
        {
            if (!player.IsFolded)
            {
                eligiblePlayers++;
            }
        }

        return eligiblePlayers < 2;
    }

    // ==========================================
    // CARD MANAGEMENT
    // ==========================================

    private void DealCards()
    {
        deckManager.GenerateDeck();

        deckManager.ShuffleDeck();

        for (int i = 0; i < CardsPerPlayer; i++)
        {
            foreach (Player player in players)
            {
                if (player.IsFolded)
                {
                    continue;
                }

                Card card = deckManager.DrawCard();

                player.AddCard(card);
            }
        }
    }

    // ==========================================
    // PLAYER SEAT MANAGEMENT
    // ==========================================

    private void CreatePlayerSeats()
    {
        for (int i = 0; i < players.Count; i++)
        {
            PlayerSeatController seat = Instantiate(
                playerSeatPrefab,
                playersContainer
            );

            RectTransform rectTransform =
                seat.GetComponent<RectTransform>();

            rectTransform.anchoredPosition =
                seatPositions[i];

            bool isLocalPlayer = i == LocalPlayerIndex;

            seat.Initialize(players[i], isLocalPlayer);

            playerSeats.Add(seat);
        }
    }

    private void RefreshAllSeats()
    {
        for (int i = 0; i < playerSeats.Count; i++)
        {
            PlayerSeatController seat = playerSeats[i];

            seat.RefreshPlayerInfo();

            seat.SetFoldedState();

            bool isCurrentTurn =
                State == RoundState.Betting &&
                ReferenceEquals(
                    players[i],
                    turnManager.CurrentPlayer
                );

            seat.SetCurrentTurn(isCurrentTurn);
        }
    }

    // ==========================================
    // ACTION VALIDATION
    // ==========================================

    public bool CanPerformAction(
        Player player,
        PlayerAction action,
        int raiseAmount = 0
    )
    {
        // Actions are allowed only during betting
        if (State != RoundState.Betting)
        {
            return false;
        }

        // Validate the current player's turn
        if (player == null ||
            !ReferenceEquals(player, turnManager.CurrentPlayer))
        {
            return false;
        }

        // Folded players cannot perform actions
        if (player.IsFolded)
        {
            return false;
        }

        switch (action)
        {
            case PlayerAction.Call:

                return bettingManager.CanCall(player);

            case PlayerAction.Raise:

                return bettingManager.CanRaise(
                    player,
                    raiseAmount
                );

            case PlayerAction.Fold:

                return true;

            default:

                return false;
        }
    }

    // ==========================================
    // ACTION EXECUTION
    // ==========================================

    public bool PerformAction(
        Player player,
        PlayerAction action,
        int raiseAmount = 0
    )
    {
        if (!CanPerformAction(player, action, raiseAmount))
        {
            Debug.LogWarning("Invalid player action.");

            return false;
        }

        switch (action)
        {
            case PlayerAction.Call:

                bettingManager.Call(player);

                turnManager.MarkPlayerActed(player);

                break;

            case PlayerAction.Raise:

                bettingManager.Raise(player, raiseAmount);

                turnManager.ResetAfterRaise(player);

                break;

            case PlayerAction.Fold:

                bettingManager.Fold(player);

                turnManager.MarkPlayerActed(player);

                break;

            default:

                return false;
        }

        Debug.Log(
            $"{player.Name}: {action}, " +
            $"Pot: {bettingManager.Pot}"
        );

        // Check whether the betting phase has ended
        if (turnManager.IsBettingComplete(
            bettingManager.CurrentBet))
        {
            CompleteRound();
        }
        else
        {
            turnManager.MoveToNextPlayer(
                bettingManager.CurrentBet
            );

            LogCurrentTurn();

            RefreshAllSeats();
        }
        OnGameStateChanged?.Invoke();
        return true;
    }

    // ==========================================
    // WINNER DETERMINATION
    // ==========================================

    private List<Player> DetermineWinners()
    {
        List<Player> winners = new List<Player>();

        HandResult bestHand = null;

        foreach (Player player in players)
        {
            if (player.IsFolded)
            {
                continue;
            }

            HandResult currentHand =
                HandEvaluator.Evaluate(player.Hand);

            // First eligible player
            if (bestHand == null)
            {
                bestHand = currentHand;

                winners.Add(player);

                continue;
            }

            int comparison = HandEvaluator.Compare(
                currentHand,
                bestHand
            );

            // Stronger hand found
            if (comparison > 0)
            {
                winners.Clear();

                winners.Add(player);

                bestHand = currentHand;
            }

            // Equally strong hand found
            else if (comparison == 0)
            {
                winners.Add(player);
            }
        }

        return winners;
    }

    // ==========================================
    // ROUND COMPLETION
    // ==========================================

    private void CompleteRound()
    {
        State = RoundState.Showdown;

        List<Player> winners;

        // Only one player remains
        if (turnManager.GetActivePlayerCount() == 1)
        {
            winners = new List<Player>();

            foreach (Player player in players)
            {
                if (!player.IsFolded)
                {
                    winners.Add(player);

                    break;
                }
            }
        }

        // Multiple players remain: evaluate their hands
        else
        {
            winners = DetermineWinners();
        }
        if (turnManager.GetActivePlayerCount() > 1)
        {
            foreach (PlayerSeatController seat in playerSeats)
            {
                seat.RevealHand();
            }
        }
        List<string> winnerNames = new List<string>();
        foreach (Player winner in winners)
        {
            winnerNames.Add(winner.Name);
        }
        WinnerMessage =$"Winner: {string.Join(", ", winnerNames)}" +$" | Pot: {bettingManager.Pot}";

        int totalPot = bettingManager.Pot;

        bettingManager.DistributePot(winners);

        foreach (Player winner in winners)
        {
            Debug.Log($"Winner: {winner.Name}");
        }

        Debug.Log($"Distributed pot: {totalPot}");

        State = RoundState.Completed;

        RefreshAllSeats();

        LogGameState();

        Debug.Log($"Round State: {State}");
    }

    // ==========================================
    // DEBUGGING AND LOGGING
    // ==========================================

    private void LogCurrentTurn()
    {
        Debug.Log(
            $"Current turn: {turnManager.CurrentPlayer.Name}"
        );
    }

    private void LogGameState()
    {
        int totalChips = bettingManager.Pot;

        foreach (Player player in players)
        {
            Debug.Log(
                $"{player.Name}: " +
                $"Cards = {player.Hand.Count}, " +
                $"Chips = {player.Chips}, " +
                $"Bet = {player.CurrentBet}, " +
                $"Folded = {player.IsFolded}"
            );

            totalChips += player.Chips;
        }

        Debug.Log(
            $"Remaining cards: {deckManager.RemainingCards}"
        );

        Debug.Log($"Pot: {bettingManager.Pot}");

        Debug.Log($"Current bet: {bettingManager.CurrentBet}");

        Debug.Log($"Total chips in game: {totalChips}");
    }

    // ==========================================
    // TEMPORARY TESTING
    // ==========================================

    private void TestRound()
    {
        PerformAction(
            players[0],
            PlayerAction.Raise,
            100
        );

        PerformAction(
            players[1],
            PlayerAction.Call
        );

        PerformAction(
            players[2],
            PlayerAction.Raise,
            100
        );

        PerformAction(
            players[3],
            PlayerAction.Fold
        );

        PerformAction(
            players[0],
            PlayerAction.Call
        );

        PerformAction(
            players[1],
            PlayerAction.Call
        );

        Debug.Log($"Final Round State: {State}");

        Debug.Log($"Remaining Pot: {bettingManager.Pot}");
    }
}