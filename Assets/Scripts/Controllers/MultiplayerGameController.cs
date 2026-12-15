using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MultiplayerGameController : MonoBehaviour
{
    [Header("Player Rendering")]
    [SerializeField] private Transform playersContainer;
    [SerializeField] private PlayerSeatController playerSeatPrefab;

    [Header("Game Information")]
    [SerializeField] private TMP_Text potText;
    [SerializeField] private TMP_Text currentBetText;
    [SerializeField] private TMP_Text turnText;
    [SerializeField] private TMP_Text winnerText;
    [Header("Player Actions")]
    [SerializeField] private Button callButton;
    [SerializeField] private Button raiseButton;
    [SerializeField] private Button foldButton;
    [SerializeField] private Button nextRoundButton;

    [SerializeField] private TMP_InputField raiseAmountInput;
    [SerializeField] private TMP_Text callButtonText;

    [Header("Leave Game UI")]
    [SerializeField] private Button leaveGameButton;
    [SerializeField] private GameObject leaveConfirmationPanel;
    [SerializeField] private Button confirmLeaveButton;
    [SerializeField] private Button cancelLeaveButton;
    private bool isLeavingGame;

    private NetworkManager networkManager;

    private Dictionary<string, PlayerSeatController> playerSeats =
        new Dictionary<string, PlayerSeatController>();

    private Dictionary<string, int> renderedCardCounts =
        new Dictionary<string, int>();

    private GameStateData currentState;

    private int renderedRound = -1;

    private Vector2[] GetSeatPositions(int playerCount)
    {
        switch (playerCount)
        {
            case 2:
                return new Vector2[]
                {
                    new Vector2(0, -220),
                    new Vector2(0, 300)
                };

            case 3:
                return new Vector2[]
                {
                    new Vector2(0, -220),
                    new Vector2(-650, 150),
                    new Vector2(650, 150)
                };

            default:
                return new Vector2[]
                {
                    new Vector2(0, -220),
                    new Vector2(-650, 0),
                    new Vector2(0, 300),
                    new Vector2(650, 0)
                };
        }
    }

    private void Start()
    {
        networkManager = NetworkManager.Instance;

        if (networkManager == null)
        {
            Debug.LogError("NetworkManager not found!");
            return;
        }

        networkManager.OnGameStateReceived += HandleGameState;
        networkManager.OnPrivateHandReceived += HandlePrivateHand;
        networkManager.OnRoundCompleted += HandleRoundCompleted;

        networkManager.OnDisconnected += HandleConnectionLost;
        networkManager.OnGameEnded += HandleConnectionLost;

        networkManager.OnGameEnded += HandleGameEnded;
        networkManager.OnDisconnected += HandleDisconnected;

        leaveConfirmationPanel.SetActive(false);
        leaveGameButton.onClick.AddListener(
            ShowLeaveConfirmation
        );

        confirmLeaveButton.onClick.AddListener(
            ConfirmLeaveGame
        );

        cancelLeaveButton.onClick.AddListener(
            HideLeaveConfirmation
        );

        networkManager.OnRoomLeft += HandleRoomLeft;

        networkManager.OnError += HandleLeaveError;

        RegisterButtonListeners();

        winnerText.text = "";

        UpdateActionButtons();

        Debug.Log("Multiplayer gameplay initialized");

        LoadCachedState();
    }
    private bool isReturningToLobby = false;

    private void ShowLeaveConfirmation()
    {
        if (isLeavingGame)
            return;

        leaveConfirmationPanel.SetActive(true);
    }

    private void HideLeaveConfirmation()
    {
        if (isLeavingGame)
            return;

        leaveConfirmationPanel.SetActive(false);
    }

    private async void ConfirmLeaveGame()
    {
        if (isLeavingGame)
            return;

        isLeavingGame = true;

        confirmLeaveButton.interactable = false;
        cancelLeaveButton.interactable = false;

        await networkManager.LeaveRoom();
    }

    private void HandleRoomLeft()
    {
        ReturnToLobby();
    }

    private void HandleLeaveError(string error)
    {
        if (!isLeavingGame)
            return;

        isLeavingGame = false;

        confirmLeaveButton.interactable = true;
        cancelLeaveButton.interactable = true;

        Debug.LogError("Unable to leave game: " + error);
    }

    private void HandleGameEnded()
    {
        Debug.Log("Game ended because a player left.");

        ReturnToLobby();
    }

    private void HandleDisconnected()
    {
        Debug.LogWarning("Disconnected from server.");

        ReturnToLobby();
    }

    private void ReturnToLobby()
    {
        if (isReturningToLobby)
            return;

        isReturningToLobby = true;

        SceneManager.LoadScene("MultiplayerLobby");
    }

    private void LoadCachedState()
    {
        if (networkManager.CurrentGameState != null)
        {
            HandleGameState(
                networkManager.CurrentGameState
            );
        }

        if (networkManager.CurrentHand != null)
        {
            HandlePrivateHand(
                networkManager.CurrentHand
            );
        }

        if (networkManager.LastRoundResult != null)
        {
            HandleRoundCompleted(
                networkManager.LastRoundResult
            );
        }
    }

    private void HandleGameState(GameStateData state)
    {
        if (state == null || state.players == null)
            return;

        currentState = state;

        bool isNewRound =
            renderedRound != state.roundNumber;

        if (isNewRound)
        {
            renderedRound = state.roundNumber;
            renderedCardCounts.Clear();
            winnerText.text = "";
        }

        if (playerSeats.Count == 0)
        {
            CreatePlayerSeats(state);
        }

        foreach (PublicPlayerData player in state.players)
        {
            if (!playerSeats.TryGetValue(
                player.id,
                out PlayerSeatController seat))
            {
                continue;
            }

            bool isLocalPlayer =
                player.id == networkManager.PlayerId;

            seat.UpdateNetworkPlayer(
                player,
                isLocalPlayer
            );

            seat.SetCurrentTurn(
                player.id == state.currentTurn
                && state.state == "betting"
            );

            if (isLocalPlayer)
                continue;

            if (!renderedCardCounts.TryGetValue(
                    player.id, out int count)
                || count != player.cardCount)
            {
                seat.RenderHiddenHand(player.cardCount);

                renderedCardCounts[player.id] =
                    player.cardCount;
            }
        }

        if (isNewRound)
        {
            RefreshLocalHand();
        }

        UpdateGameInformation(state);
        UpdateActionButtons();

        if (networkManager.LastRoundResult != null &&
            networkManager.LastRoundResult.roundNumber ==
            state.roundNumber)
        {
            HandleRoundCompleted(
                networkManager.LastRoundResult
            );
        }
    }

    private void HandleConnectionLost()
    {
        currentState = null;

        UpdateActionButtons();

        turnText.text = "Game session ended";
    }

    private void CreatePlayerSeats(GameStateData state)
    {
        int localIndex = state.players.FindIndex(
            player => player.id == networkManager.PlayerId
        );

        if (localIndex == -1)
        {
            Debug.LogError("Local player not found");
            return;
        }

        Vector2[] seatPositions = GetSeatPositions(state.players.Count);

        for (int i = 0;
             i < state.players.Count &&
             i < seatPositions.Length;
             i++)
        {
            int playerIndex =
                (localIndex + i) % state.players.Count;

            PublicPlayerData player =
                state.players[playerIndex];

            PlayerSeatController seat = Instantiate(
                playerSeatPrefab,
                playersContainer
            );

            seat.gameObject.name =
                $"PlayerSeat_{player.name}";

            RectTransform rect =
                seat.GetComponent<RectTransform>();

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            rect.anchoredPosition = seatPositions[i];
            rect.localScale = Vector3.one;

            playerSeats.Add(player.id, seat);

            seat.UpdateNetworkPlayer(
                player,
                player.id == networkManager.PlayerId
            );
        }
    }

    private void HandlePrivateHand(PrivateHandData hand)
    {
        if (hand == null || currentState == null)
            return;

        if (hand.playerId != networkManager.PlayerId)
            return;

        if (hand.roundNumber != currentState.roundNumber)
            return;

        if (playerSeats.TryGetValue(
            hand.playerId,
            out PlayerSeatController seat))
        {
            seat.RenderNetworkHand(hand.cards);
        }
    }

    private void RefreshLocalHand()
    {
        if (playerSeats.TryGetValue(
            networkManager.PlayerId,
            out PlayerSeatController seat))
        {
            seat.RenderHiddenHand(0);
        }

        HandlePrivateHand(networkManager.CurrentHand);
    }

    private void UpdateGameInformation(GameStateData state)
    {
        potText.text = $"Pot: {state.pot}";

        currentBetText.text =
            $"Current Bet: {state.currentBet}";

        if (state.state != "betting")
        {
            turnText.text = state.state == "completed"
                ? "Round Completed"
                : state.state;

            return;
        }

        if (state.currentTurn == networkManager.PlayerId)
        {
            turnText.text = "Your Turn";
            return;
        }

        PublicPlayerData currentPlayer =
            state.players.Find(
                player => player.id == state.currentTurn
            );

        turnText.text = currentPlayer != null
            ? $"{currentPlayer.name}'s Turn"
            : "Waiting...";
    }

    private void HandleRoundCompleted(
        RoundCompletedData result)
    {
        if (result == null || currentState == null)
            return;

        if (result.roundNumber != currentState.roundNumber)
            return;

        if (result.revealedHands != null)
        {
            foreach (RevealedHandData hand
                     in result.revealedHands)
            {
                if (playerSeats.TryGetValue(
                    hand.playerId,
                    out PlayerSeatController seat))
                {
                    seat.RenderNetworkHand(hand.cards);
                }
            }
        }

        List<string> winnerNames = new List<string>();

        if (result.winnerIds != null)
        {
            foreach (string winnerId in result.winnerIds)
            {
                PublicPlayerData winner =
                    currentState.players.Find(
                        player => player.id == winnerId
                    );

                if (winner != null)
                {
                    winnerNames.Add(winner.name);
                }
            }
        }

        winnerText.text =
            $"{string.Join(", ", winnerNames)} won " +
            $"{result.winningPot} Chips!";
    }

    private void OnDestroy()
    {
        if (networkManager == null)
            return;

        networkManager.OnGameStateReceived -= HandleGameState;
        networkManager.OnPrivateHandReceived -= HandlePrivateHand;
        networkManager.OnRoundCompleted -= HandleRoundCompleted;

        networkManager.OnDisconnected -= HandleConnectionLost;
        networkManager.OnGameEnded -= HandleConnectionLost;

        networkManager.OnGameEnded -= HandleGameEnded;
        networkManager.OnDisconnected -= HandleDisconnected;
        networkManager.OnRoomLeft -= HandleRoomLeft;

        networkManager.OnError -= HandleLeaveError;

        leaveGameButton.onClick.RemoveListener(
            ShowLeaveConfirmation
        );

        confirmLeaveButton.onClick.RemoveListener(
            ConfirmLeaveGame
        );

        cancelLeaveButton.onClick.RemoveListener(
            HideLeaveConfirmation
        );

        UnregisterButtonListeners();
    }

    private void RegisterButtonListeners()
    {
        callButton.onClick.AddListener(HandleCall);
        raiseButton.onClick.AddListener(HandleRaise);
        foldButton.onClick.AddListener(HandleFold);
        nextRoundButton.onClick.AddListener(HandleNextRound);

        raiseAmountInput.onValueChanged.AddListener(
            HandleRaiseAmountChanged
        );
    }

    private void UnregisterButtonListeners()
    {
        callButton.onClick.RemoveListener(HandleCall);
        raiseButton.onClick.RemoveListener(HandleRaise);
        foldButton.onClick.RemoveListener(HandleFold);
        nextRoundButton.onClick.RemoveListener(HandleNextRound);

        raiseAmountInput.onValueChanged.RemoveListener(
            HandleRaiseAmountChanged
        );
    }
    private PublicPlayerData GetLocalPlayer()
    {
        if (currentState == null ||
            currentState.players == null ||
            networkManager == null)
        {
            return null;
        }

        return currentState.players.Find(
            player => player.id == networkManager.PlayerId
        );
    }

    private bool CanPerformAction()
    {
        if (networkManager == null ||
            !networkManager.IsConnected ||
            currentState == null)
        {
            return false;
        }

        if (currentState.state != "betting")
            return false;

        if (currentState.currentTurn != networkManager.PlayerId)
            return false;

        PublicPlayerData localPlayer = GetLocalPlayer();

        return localPlayer != null && !localPlayer.isFolded;
    }

    private int GetAmountToCall()
    {
        PublicPlayerData localPlayer = GetLocalPlayer();

        if (localPlayer == null)
            return 0;

        return Mathf.Max(
            0,
            currentState.currentBet - localPlayer.currentBet
        );
    }

    private async void HandleCall()
    {
        if (!CanPerformAction())
            return;

        PublicPlayerData localPlayer = GetLocalPlayer();

        int amountToCall = GetAmountToCall();

        if (localPlayer.chips < amountToCall)
        {
            Debug.LogWarning("Insufficient chips");
            return;
        }

        await networkManager.PerformAction("call");
    }
    private async void HandleRaise()
    {
        if (!CanPerformAction())
            return;

        if (!int.TryParse(
            raiseAmountInput.text,
            out int raiseAmount))
        {
            Debug.LogWarning("Invalid raise amount");
            return;
        }

        if (raiseAmount <= 0)
        {
            Debug.LogWarning("Raise must be greater than zero");
            return;
        }

        PublicPlayerData localPlayer = GetLocalPlayer();

        long totalRequired =
            (long)GetAmountToCall() + raiseAmount;

        if (localPlayer.chips < totalRequired)
        {
            Debug.LogWarning("Insufficient chips to raise");
            return;
        }

        await networkManager.PerformAction(
            "raise",
            raiseAmount
        );
    }

    private async void HandleFold()
    {
        if (!CanPerformAction())
            return;

        await networkManager.PerformAction("fold");
    }
    private async void HandleNextRound()
    {
        if (networkManager == null ||
            !networkManager.IsConnected ||
            currentState == null)
        {
            return;
        }

        bool isHost =
            currentState.hostId == networkManager.PlayerId;

        if (!isHost ||
            currentState.state != "completed" ||
            !currentState.canStartNewRound)
        {
            return;
        }

        await networkManager.NextRound();
    }
    private void UpdateActionButtons()
    {
        PublicPlayerData localPlayer = GetLocalPlayer();

        bool canAct = CanPerformAction();

        int amountToCall = GetAmountToCall();

        callButtonText.text = amountToCall == 0
            ? "CHECK"
            : $"CALL {amountToCall}";

        callButton.interactable =
            canAct &&
            localPlayer != null &&
            localPlayer.chips >= amountToCall;

        bool validRaise =
            int.TryParse(
                raiseAmountInput.text,
                out int raiseAmount
            ) && raiseAmount > 0;

        raiseButton.interactable =
            canAct &&
            localPlayer != null &&
            validRaise &&
            localPlayer.chips >=
                (long)amountToCall + raiseAmount;

        foldButton.interactable = canAct;

        raiseAmountInput.interactable = canAct;

        nextRoundButton.interactable =
            networkManager != null &&
            networkManager.IsConnected &&
            currentState != null &&
            currentState.state == "completed" &&
            currentState.hostId == networkManager.PlayerId &&
            currentState.canStartNewRound;
    }

    private void HandleRaiseAmountChanged(string value)
    {
        UpdateActionButtons();
    }
}