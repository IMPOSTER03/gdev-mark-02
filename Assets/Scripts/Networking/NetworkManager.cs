using Unity.Scripting.LifecycleManagement;
using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using NativeWebSocket;
using Newtonsoft.Json;

[AutoStaticsCleanup]
public partial class NetworkManager : MonoBehaviour
{
    public static NetworkManager Instance
    {
        get;
        private set;
    }

    [Header("Server Configuration")]

    [SerializeField]
    private string localServerUrl ="ws://localhost:8080/ws";

    [SerializeField]
    private string productionServerUrl ="wss://YOUR-SERVICE.onrender.com/ws";

    [SerializeField]
    private bool useProductionServer = false;

    private string ServerUrl
    {
        get
        {
    #if UNITY_WEBGL && !UNITY_EDITOR
            return productionServerUrl;
    #else
            return useProductionServer
                ? productionServerUrl
                : localServerUrl;
    #endif
        }
    }

    private WebSocket websocket;

    public string PlayerId { get; private set; }

    public RoomStateData CurrentRoom { get; private set; }

    public GameStateData CurrentGameState { get; private set; }

    public PrivateHandData CurrentHand { get; private set; }

    public RoundCompletedData LastRoundResult { get; private set; }

    public bool IsConnected =>
        websocket != null &&
        websocket.State == WebSocketState.Open;

    // Network events

    public event Action OnConnected;
    public event Action OnDisconnected;

    public event Action<string> OnError;

    public event Action<RoomStateData> OnRoomStateReceived;

    public event Action OnGameStarted;

    public event Action<GameStateData> OnGameStateReceived;

    public event Action<PrivateHandData> OnPrivateHandReceived;

    public event Action<RoundCompletedData> OnRoundCompleted;

    public event Action OnGameEnded;
    public event Action OnRoomLeft;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);
    }

    private async void Start()
    {
        await Connect();
    }

    public async Task Connect()
    {
        if (websocket != null &&
            websocket.State != WebSocketState.Closed)
        {
            return;
        }

        Debug.Log("Connecting to: " + ServerUrl);
        websocket = new WebSocket(ServerUrl);

        websocket.OnOpen += HandleOpen;
        websocket.OnMessage += HandleMessage;
        websocket.OnError += HandleError;
        websocket.OnClose += HandleClose;

        try
        {
            await websocket.Connect();
        }
        catch (Exception exception)
        {
            HandleError(exception.Message);
        }
    }

    private void HandleOpen()
    {
        Debug.Log("Connected to WebSocket server");

        OnConnected?.Invoke();
    }

    private void HandleError(string error)
    {
        Debug.LogError("WebSocket error: " + error);

        OnError?.Invoke(error);
    }

    private void HandleClose(WebSocketCloseCode code)
    {
        Debug.Log("Connection closed: " + code);

        PlayerId = null;
        CurrentRoom = null;

        ClearGameState();

        OnDisconnected?.Invoke();
    }

    private async void OnApplicationQuit()
    {
        if (IsConnected)
        {
            await websocket.Close();
        }
    }

    private void ClearGameState()
    {
        CurrentGameState = null;
        CurrentHand = null;
        LastRoundResult = null;
    }

    private void HandleMessage(byte[] bytes)
    {
        string json = Encoding.UTF8.GetString(bytes);

        Debug.Log("Received event: " + json);

        try
        {
            NetworkMessage message =
                JsonConvert.DeserializeObject<NetworkMessage>(json);

            if (message == null)
                return;

            switch (message.type)
            {
                case NetworkEvents.Connected:

                    ConnectedPayload connected =
                        message.payload.ToObject<ConnectedPayload>();

                    PlayerId = connected.playerId;

                    Debug.Log("Player ID: " + PlayerId);

                    break;

                case NetworkEvents.RoomCreated:
                case NetworkEvents.RoomJoined:

                    Debug.Log("Room operation successful");

                    break;

                case NetworkEvents.RoomState:

                    CurrentRoom =
                        message.payload.ToObject<RoomStateData>();

                    OnRoomStateReceived?.Invoke(CurrentRoom);

                    break;

                case NetworkEvents.GameStarted:

                    ClearGameState();

                    OnGameStarted?.Invoke();

                    break;

                case NetworkEvents.GameState:

                    CurrentGameState =
                        message.payload.ToObject<GameStateData>();

                    if (LastRoundResult != null &&
                        LastRoundResult.roundNumber !=
                        CurrentGameState.roundNumber)
                    {
                        LastRoundResult = null;
                    }

                    OnGameStateReceived?.Invoke(CurrentGameState);

                    break;

                case NetworkEvents.PrivateHand:

                    CurrentHand =
                        message.payload.ToObject<PrivateHandData>();

                    OnPrivateHandReceived?.Invoke(CurrentHand);

                    break;

                case NetworkEvents.RoundCompleted:

                    LastRoundResult =
                        message.payload.ToObject<RoundCompletedData>();

                    OnRoundCompleted?.Invoke(LastRoundResult);

                    break;

                case NetworkEvents.GameEnded:

                    ClearGameState();

                    OnGameEnded?.Invoke();

                    break;
                case NetworkEvents.RoomLeft:

                    CurrentRoom = null;

                    ClearGameState();

                    OnRoomStateReceived?.Invoke(null);

                    OnRoomLeft?.Invoke();

                    break;

                case NetworkEvents.Error:

                    ErrorPayload error =
                        message.payload.ToObject<ErrorPayload>();

                    OnError?.Invoke(error.message);

                    break;

                default:

                    Debug.LogWarning(
                        "Unhandled event: " + message.type
                    );

                    break;
            }
        }
        catch (Exception exception)
        {
            HandleError(
                "Message processing failed: " + exception.Message
            );
        }
    }

    public async Task SendMessageToServer(
        string type,
        object payload
    )
    {
        if (!IsConnected)
        {
            HandleError("Not connected to server");
            return;
        }

        var message = new
        {
            type = type,
            payload = payload
        };

        string json = JsonConvert.SerializeObject(message);

        try
        {
            await websocket.SendText(json);
        }
        catch (Exception exception)
        {
            HandleError(exception.Message);
        }
    }

    public Task CreateRoom(string playerName)
    {
        return SendMessageToServer(
            NetworkEvents.CreateRoom,
            new { name = playerName }
        );
    }

    public Task JoinRoom(string roomCode, string playerName)
    {
        return SendMessageToServer(
            NetworkEvents.JoinRoom,
            new
            {
                roomCode = roomCode,
                name = playerName
            }
        );
    }

    public Task LeaveRoom()
    {
        return SendMessageToServer(
            NetworkEvents.LeaveRoom,
            new { }
        );
    }

    public Task StartGame()
    {
        return SendMessageToServer(
            NetworkEvents.StartGame,
            new { }
        );
    }

    public Task NextRound()
    {
        return SendMessageToServer(
            NetworkEvents.NextRound,
            new { }
        );
    }

    public Task PerformAction(string action, int amount = 0)
    {
        if (CurrentGameState == null)
        {
            HandleError("Game state unavailable");
            return Task.CompletedTask;
        }

        return SendMessageToServer(
            NetworkEvents.PlayerAction,
            new
            {
                action = action,
                amount = amount,
                roundNumber = CurrentGameState.roundNumber,
                turnVersion = CurrentGameState.turnVersion
            }
        );
    }
}
