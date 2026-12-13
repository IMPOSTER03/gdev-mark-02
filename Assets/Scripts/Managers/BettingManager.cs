using System;
using System.Collections.Generic;

public class BettingManager
{
    public int Pot { get; private set; }

    public int CurrentBet { get; private set; }

    public int GetAmountToCall(Player player)
    {
        return CurrentBet - player.CurrentBet;
    }

    public void Call(Player player)
    {
        int amount = GetAmountToCall(player);

        player.PlaceBet(amount);
        Pot += amount;
    }

    public void Raise(Player player, int raiseAmount)
    {
        if (raiseAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(raiseAmount));
        }

        int newBet = CurrentBet + raiseAmount;

        int amountToPay = newBet - player.CurrentBet;

        player.PlaceBet(amountToPay);

        CurrentBet = newBet;

        Pot += amountToPay;
    }

    public void Fold(Player player)
    {
        player.Fold();
    }
    public void DistributePot(IReadOnlyList<Player> winners)
    {
        if (winners == null || winners.Count == 0)
        {
            throw new InvalidOperationException("No winners available.");
        }

        int share = Pot / winners.Count;
        int remainder = Pot % winners.Count;

        for (int i = 0; i < winners.Count; i++)
        {
            int winnings = share;

            if (i < remainder)
            {
                winnings++;
            }

            winners[i].AddChips(winnings);
        }

        Pot = 0;
    }

    public void Reset()
    {
        if (Pot != 0)
        {
            throw new InvalidOperationException("Distribute the pot before resetting.");
        }

        CurrentBet = 0;
    }

    public bool CanCall(Player player)
    {
        // Your implementation
        if(player.IsFolded) return false;
        int amountToCall = GetAmountToCall(player);
        return amountToCall >= 0 && player.Chips >= amountToCall;
    }
    public bool CanRaise(Player player, int raiseAmount)
    {
        // Your implementation
        if(player.IsFolded || raiseAmount < 0) return false;
        int amountToPay = GetAmountToCall(player) + raiseAmount;
        return amountToPay >= 0 && player.Chips >= amountToPay;
    }
}