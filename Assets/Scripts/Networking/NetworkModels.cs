using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

[Serializable]
public class NetworkMessage
{
    public string type;
    public JToken payload;
}

[Serializable]
public class ConnectedPayload
{
    public string playerId;
}

[Serializable]
public class ErrorPayload
{
    public string message;
}

[Serializable]
public class RoomMemberData
{
    public string id;
    public string name;
}

[Serializable]
public class RoomStateData
{
    public string roomCode;
    public string hostId;
    public List<RoomMemberData> players;
}

[Serializable]
public class NetworkCard
{
    public int rank;
    public string suit;
}

[Serializable]
public class PublicPlayerData
{
    public string id;
    public string name;

    public int chips;
    public int currentBet;

    public bool isFolded;
    public bool isConnected;
    public int cardCount;
}

[Serializable]
public class GameStateData
{
    public string roomCode;
    public string hostId;

    public string state;

    public int roundNumber;
    public ulong turnVersion;

    public int pot;
    public int currentBet;
    public string currentTurn;

    public List<PublicPlayerData> players;

    public List<string> winnerIds;
    public int winningPot;

    public bool canStartNewRound;
}

[Serializable]
public class PrivateHandData
{
    public string playerId;
    public int roundNumber;

    public List<NetworkCard> cards;
}

[Serializable]
public class HandResultData
{
    public int rank;
    public List<int> tieBreakers;
}

[Serializable]
public class RevealedHandData
{
    public string playerId;
    public List<NetworkCard> cards;

    public HandResultData result;
}

[Serializable]
public class RoundCompletedData
{
    public int roundNumber;

    public List<string> winnerIds;
    public int winningPot;

    public List<RevealedHandData> revealedHands;
}
