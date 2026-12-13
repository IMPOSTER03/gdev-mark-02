using System;
using System.Collections.Generic;

public class TurnManager
{
    private IReadOnlyList<Player> players;

    private int currentPlayerIndex;

    private readonly HashSet<string> actedPlayers =new HashSet<string>();

    public Player CurrentPlayer =>players[currentPlayerIndex];

    public void Initialize(IReadOnlyList<Player> players)
    {
        if (players == null || players.Count < 2)
        {
            throw new ArgumentException("At least two players are required.");
        }

        this.players = players;

        currentPlayerIndex = 0;

        actedPlayers.Clear();
    }

    public bool IsPlayerTurn(Player player)
    {
        return CurrentPlayer.Id == player.Id;
    }

    public void MarkPlayerActed(Player player)
    {
        actedPlayers.Add(player.Id);
    }

    public void ResetAfterRaise(Player player)
    {
        actedPlayers.Clear();

        actedPlayers.Add(player.Id);
    }

    public int GetActivePlayerCount()
    {
        int count = 0;

        foreach (Player player in players)
        {
            if (!player.IsFolded)
            {
                count++;
            }
        }

        return count;
    }

    public bool IsBettingComplete(int currentBet)
    {
        if (GetActivePlayerCount() <= 1)
        {
            return true;
        }

        foreach (Player player in players)
        {
            if (player.IsFolded)
            {
                continue;
            }

            if (!actedPlayers.Contains(player.Id))
            {
                return false;
            }

            if (player.CurrentBet != currentBet)
            {
                return false;
            }
        }

        return true;
    }

    public void MoveToNextPlayer(int currentBet)
    {
        for (int i = 0; i < players.Count; i++)
        {
            currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;

            Player player = CurrentPlayer;

            if (player.IsFolded)
            {
                continue;
            }

            bool needsToAct =
                !actedPlayers.Contains(player.Id) ||
                player.CurrentBet != currentBet;

            if (needsToAct)
            {
                return;
            }
        }

        throw new InvalidOperationException("No player requires another turn.");
    }
}