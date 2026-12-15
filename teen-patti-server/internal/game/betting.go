package game

import (
	"errors"

	"teen-patti-server/internal/models"
)

type BettingManager struct {
	Pot        int
	CurrentBet int
}

func NewBettingManager() *BettingManager {
	return &BettingManager{}
}

func (b *BettingManager) GetAmountToCall(
	player *models.Player,
) int {
	return b.CurrentBet - player.CurrentBet
}

func (b *BettingManager) CanCall(
	player *models.Player,
) bool {

	if player == nil || player.IsFolded || !player.IsConnected {
		return false
	}

	amount := b.GetAmountToCall(player)

	return amount >= 0 && player.Chips >= amount
}

func (b *BettingManager) CanRaise(
	player *models.Player,
	raiseAmount int,
) bool {

	if player == nil || player.IsFolded || !player.IsConnected {
		return false
	}

	if raiseAmount <= 0 {
		return false
	}

	amountToCall := b.GetAmountToCall(player)

	if amountToCall < 0 ||
		amountToCall > player.Chips {
		return false
	}

	return raiseAmount <= player.Chips-amountToCall
}

func (b *BettingManager) Call(
	player *models.Player,
) error {

	if !b.CanCall(player) {
		return errors.New("cannot call")
	}

	amount := b.GetAmountToCall(player)

	if err := player.PlaceBet(amount); err != nil {
		return err
	}

	b.Pot += amount

	return nil
}

func (b *BettingManager) Raise(
	player *models.Player,
	raiseAmount int,
) error {

	if !b.CanRaise(player, raiseAmount) {
		return errors.New("cannot raise")
	}

	newBet := b.CurrentBet + raiseAmount

	amountToPay := newBet - player.CurrentBet

	if err := player.PlaceBet(amountToPay); err != nil {
		return err
	}

	b.CurrentBet = newBet
	b.Pot += amountToPay

	return nil
}

func (b *BettingManager) Fold(
	player *models.Player,
) error {

	if player == nil || player.IsFolded {
		return errors.New("cannot fold")
	}

	player.Fold()

	return nil
}

func (b *BettingManager) DistributePot(
	winners []*models.Player,
) error {

	if len(winners) == 0 {
		return errors.New("no winners available")
	}

	seen := make(map[string]bool)

	for _, winner := range winners {
		if winner == nil || winner.IsFolded || !winner.IsConnected {
			return errors.New("invalid winner")
		}

		if seen[winner.ID] {
			return errors.New("duplicate winner")
		}

		seen[winner.ID] = true
	}

	share := b.Pot / len(winners)
	remainder := b.Pot % len(winners)

	for i, winner := range winners {

		winnings := share

		if i < remainder {
			winnings++
		}

		if err := winner.AddChips(winnings); err != nil {
			return err
		}
	}

	b.Pot = 0

	return nil
}

func (b *BettingManager) Reset() error {

	if b.Pot != 0 {
		return errors.New("distribute pot before resetting")
	}

	b.CurrentBet = 0

	return nil
}

func (b *BettingManager) RefundPot(
	players []*models.Player,
) error {

	totalContribution := 0

	// Validate all contributions before modifying balances.
	for _, player := range players {

		if player == nil {
			return errors.New("invalid player")
		}

		if player.CurrentBet < 0 {
			return errors.New("invalid player contribution")
		}

		totalContribution += player.CurrentBet
	}

	if totalContribution != b.Pot {
		return errors.New("pot and contributions mismatch")
	}

	// Refund each player's original contribution.
	for _, player := range players {

		if err := player.AddChips(
			player.CurrentBet,
		); err != nil {
			return err
		}

		player.CurrentBet = 0
	}

	b.Pot = 0
	b.CurrentBet = 0

	return nil
}
