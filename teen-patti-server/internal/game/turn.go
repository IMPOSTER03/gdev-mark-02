package game

import (
	"errors"

	"teen-patti-server/internal/models"
)

type TurnManager struct {
	players            []*models.Player
	currentPlayerIndex int
	actedPlayers       map[string]bool
}

func NewTurnManager() *TurnManager {
	return &TurnManager{
		actedPlayers: make(map[string]bool),
	}
}

func (t *TurnManager) Initialize(
	players []*models.Player,
) error {

	if len(players) < 2 {
		return errors.New("at least two players required")
	}

	t.players = players
	t.currentPlayerIndex = 0
	t.actedPlayers = make(map[string]bool)

	for i, player := range players {
		if !player.IsFolded {
			t.currentPlayerIndex = i
			return nil
		}
	}

	return errors.New("no active players")
}

func (t *TurnManager) CurrentPlayer() *models.Player {

	if len(t.players) == 0 {
		return nil
	}

	return t.players[t.currentPlayerIndex]
}

func (t *TurnManager) IsPlayerTurn(
	playerID string,
) bool {

	current := t.CurrentPlayer()

	return current != nil && current.ID == playerID
}

func (t *TurnManager) MarkPlayerActed(
	playerID string,
) {
	t.actedPlayers[playerID] = true
}

func (t *TurnManager) ResetAfterRaise(
	playerID string,
) {

	t.actedPlayers = make(map[string]bool)

	t.actedPlayers[playerID] = true
}

func (t *TurnManager) GetActivePlayerCount() int {

	count := 0

	for _, player := range t.players {
		if !player.IsFolded {
			count++
		}
	}

	return count
}

func (t *TurnManager) IsBettingComplete(
	currentBet int,
) bool {

	if t.GetActivePlayerCount() <= 1 {
		return true
	}

	for _, player := range t.players {

		if player.IsFolded {
			continue
		}

		if !t.actedPlayers[player.ID] {
			return false
		}

		if player.CurrentBet != currentBet {
			return false
		}
	}

	return true
}

func (t *TurnManager) MoveToNextPlayer(
	currentBet int,
) error {

	for i := 0; i < len(t.players); i++ {

		t.currentPlayerIndex =
			(t.currentPlayerIndex + 1) % len(t.players)

		player := t.CurrentPlayer()

		if player.IsFolded {
			continue
		}

		needsToAct := !t.actedPlayers[player.ID] ||
			player.CurrentBet != currentBet

		if needsToAct {
			return nil
		}
	}

	return errors.New("no player requires another turn")
}
