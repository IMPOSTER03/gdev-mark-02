using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class LobbyController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject roomPanel;

    [Header("Main Menu")]
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private TMP_InputField roomCodeInput;
    [SerializeField] private Button createRoomButton;
    [SerializeField] private Button joinRoomButton;

    [Header("Room Panel")]
    [SerializeField] private TMP_Text roomCodeText;
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private TMP_Text[] playerSlots;
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button leaveRoomButton;

    [Header("Status")]
    [SerializeField] private TMP_Text connectionStatusText;
    [SerializeField] private TMP_Text errorText;

    private NetworkManager networkManager;

    private void Start()
    {
        networkManager = NetworkManager.Instance;

        if (networkManager == null)
        {
            Debug.LogError("NetworkManager not found!");
            return;
        }

        RegisterButtonListeners();
        RegisterNetworkEvents();

        ShowMainMenu();
        ClearError();
        UpdateConnectionStatus(networkManager.IsConnected);

        if (networkManager.CurrentRoom != null)
        {
            HandleRoomState(networkManager.CurrentRoom);
        }
    }

    private void RegisterButtonListeners()
    {
        createRoomButton.onClick.AddListener(HandleCreateRoom);
        joinRoomButton.onClick.AddListener(HandleJoinRoom);
        startGameButton.onClick.AddListener(HandleStartGame);
        leaveRoomButton.onClick.AddListener(HandleLeaveRoom);
    }

    private void RegisterNetworkEvents()
    {
        networkManager.OnConnected += HandleConnected;
        networkManager.OnDisconnected += HandleDisconnected;
        networkManager.OnError += HandleError;
        networkManager.OnRoomStateReceived += HandleRoomState;
        networkManager.OnGameStarted += HandleGameStarted;
    }

    private void HandleCreateRoom()
    {
        ClearError();

        string playerName = playerNameInput.text.Trim();

        if (!networkManager.IsConnected)
        {
            HandleError("Not connected to server.");
            return;
        }

        if (string.IsNullOrWhiteSpace(playerName))
        {
            HandleError("Please enter your name.");
            return;
        }

        networkManager.CreateRoom(playerName);
    }

    private void HandleJoinRoom()
    {
        ClearError();

        string playerName = playerNameInput.text.Trim();
        string roomCode = roomCodeInput.text.Trim().ToUpperInvariant();

        if (!networkManager.IsConnected)
        {
            HandleError("Not connected to server.");
            return;
        }

        if (string.IsNullOrWhiteSpace(playerName))
        {
            HandleError("Please enter your name.");
            return;
        }

        if (roomCode.Length != 6)
        {
            HandleError("Please enter a valid room code.");
            return;
        }

        networkManager.JoinRoom(roomCode, playerName);
    }

    private void HandleRoomState(RoomStateData room)
    {
        if (room == null)
        {
            ShowMainMenu();
            return;
        }

        ClearError();
        ShowRoomPanel();

        roomCodeText.text = room.roomCode;

        int playerCount = room.players.Count;

        playerCountText.text = $"{playerCount} / 4 players";

        for (int i = 0; i < playerSlots.Length; i++)
        {
            if (i < playerCount)
            {
                var player = room.players[i];

                string displayName = player.name;

                if (player.id == room.hostId)
                {
                    displayName += " (Host)";
                }

                if (player.id == networkManager.PlayerId)
                {
                    displayName += " (You)";
                }

                playerSlots[i].text = displayName;
            }
            else
            {
                playerSlots[i].text = "Waiting for player...";
            }
        }

        bool isHost = room.hostId == networkManager.PlayerId;

        Debug.Log($"Host ID: {room.hostId}");
        Debug.Log($"My Player ID: '{networkManager.PlayerId}'");
        Debug.Log($"Player Count: {playerCount}");
        Debug.Log($"Is Host: {isHost}");

        startGameButton.interactable = isHost && playerCount >= 2 && playerCount <= 4;

        Debug.Log($"Start Button Enabled: {startGameButton.interactable}");
    }

    private void HandleStartGame()
    {
        ClearError();
        networkManager.StartGame();
    }

    private async void HandleLeaveRoom()
    {
        await networkManager.LeaveRoom();
    }

    private void HandleConnected()
    {
        UpdateConnectionStatus(true);
        ClearError();
    }

    private void HandleDisconnected()
    {
        UpdateConnectionStatus(false);
        ShowMainMenu();
        HandleError("Disconnected from server.");
    }

    private void UpdateConnectionStatus(bool connected)
    {
        connectionStatusText.text =
            connected ? "Connected" : "Disconnected";

        connectionStatusText.color =
            connected ? Color.green : Color.red;

        createRoomButton.interactable = connected;
        joinRoomButton.interactable = connected;
    }

    private void HandleError(string message)
    {
        errorText.text = message;
        Debug.LogWarning(message);
    }

    private void ClearError()
    {
        errorText.text = "";
    }

    private void ShowMainMenu()
    {
        mainMenuPanel.SetActive(true);
        roomPanel.SetActive(false);
    }

    private void ShowRoomPanel()
    {
        mainMenuPanel.SetActive(false);
        roomPanel.SetActive(true);
    }

    private void HandleGameStarted()
    {
        Debug.Log("Game started. Loading gameplay scene...");
        SceneManager.LoadScene("MultiplayerGameplay");
    }

    private void OnDestroy()
    {
        if (networkManager == null)
            return;

        networkManager.OnConnected -= HandleConnected;
        networkManager.OnDisconnected -= HandleDisconnected;
        networkManager.OnError -= HandleError;
        networkManager.OnRoomStateReceived -= HandleRoomState;
        networkManager.OnGameStarted -= HandleGameStarted;

        createRoomButton.onClick.RemoveListener(HandleCreateRoom);
        joinRoomButton.onClick.RemoveListener(HandleJoinRoom);
        startGameButton.onClick.RemoveListener(HandleStartGame);
        leaveRoomButton.onClick.RemoveListener(HandleLeaveRoom);
    }
}