public static class NetworkEvents
{
    // Client -> Server

    public const string CreateRoom = "create_room";
    public const string JoinRoom = "join_room";
    public const string LeaveRoom = "leave_room";

    public const string StartGame = "start_game";
    public const string PlayerAction = "player_action";
    public const string NextRound = "next_round";

    // Server -> Client

    public const string Connected = "connected";

    public const string RoomCreated = "room_created";
    public const string RoomJoined = "room_joined";
    public const string RoomState = "room_state";
    public const string RoomLeft = "room_left";
    public const string GameStarted = "game_started";
    public const string GameState = "game_state";
    public const string PrivateHand = "private_hand";

    public const string RoundCompleted = "round_completed";
    public const string GameEnded = "game_ended";

    public const string Error = "error";
}
