package game

import (
	"testing"

	"teen-patti-server/internal/models"
)

func setupEngine(t *testing.T) *Engine {

	t.Helper()

	players := []*models.Player{
		models.NewPlayer("p1", "Player 1"),
		models.NewPlayer("p2", "Player 2"),
		models.NewPlayer("p3", "Player 3"),
		models.NewPlayer("p4", "Player 4"),
	}

	engine := NewEngine(players)

	if err := engine.StartRound(); err != nil {
		t.Fatal(err)
	}

	return engine
}

func TestStartRound(t *testing.T) {

	engine := setupEngine(t)

	if engine.State != models.Betting {
		t.Fatal("expected betting state")
	}

	for _, player := range engine.Players {

		if len(player.Hand) != 3 {
			t.Fatal("expected three cards per player")
		}
	}

	if engine.Deck.RemainingCards() != 40 {
		t.Fatal("expected 40 remaining cards")
	}

	if engine.CurrentPlayer().ID != "p1" {
		t.Fatal("expected player 1 to start")
	}
}

func TestCompleteRound(t *testing.T) {

	engine := setupEngine(t)

	actions := []struct {
		playerID string
		action   models.PlayerAction
		amount   int
		pot      int
	}{
		{"p1", models.Raise, 100, 100},
		{"p2", models.Call, 0, 200},
		{"p3", models.Raise, 100, 400},
		{"p4", models.Fold, 0, 400},
		{"p1", models.Call, 0, 500},
		{"p2", models.Call, 0, 0},
	}

	for _, action := range actions {

		err := engine.PerformAction(
			action.playerID,
			action.action,
			action.amount,
		)

		if err != nil {
			t.Fatal(err)
		}

		if engine.BettingManager.Pot != action.pot {
			t.Fatalf(
				"expected pot %d, got %d",
				action.pot,
				engine.BettingManager.Pot,
			)
		}

		if engine.TotalChips() != 4000 {
			t.Fatal("chip conservation violated")
		}
	}

	if engine.State != models.Completed {
		t.Fatal("expected completed round")
	}

	if engine.WinningPot != 600 {
		t.Fatal("expected winning pot of 600")
	}

	if len(engine.WinnerIDs) == 0 {
		t.Fatal("expected at least one winner")
	}

	for _, id := range engine.WinnerIDs {
		if id == "p4" {
			t.Fatal("folded player cannot win")
		}
	}
}

func TestInvalidTurn(t *testing.T) {

	engine := setupEngine(t)

	err := engine.PerformAction(
		"p2",
		models.Raise,
		100,
	)

	if err == nil {
		t.Fatal("expected invalid turn error")
	}

	if engine.BettingManager.Pot != 0 {
		t.Fatal("invalid action modified pot")
	}
}

func TestInsufficientChips(t *testing.T) {

	engine := setupEngine(t)

	err := engine.PerformAction(
		"p1",
		models.Raise,
		2000,
	)

	if err == nil {
		t.Fatal("expected insufficient chips error")
	}

	if engine.Players[0].Chips != 1000 {
		t.Fatal("invalid raise modified chips")
	}

	if engine.BettingManager.Pot != 0 {
		t.Fatal("invalid raise modified pot")
	}
}

func TestLastPlayerWins(t *testing.T) {

	engine := setupEngine(t)

	actions := []struct {
		id     string
		action models.PlayerAction
		amount int
	}{
		{"p1", models.Raise, 100},
		{"p2", models.Fold, 0},
		{"p3", models.Fold, 0},
		{"p4", models.Fold, 0},
	}

	for _, a := range actions {

		if err := engine.PerformAction(
			a.id,
			a.action,
			a.amount,
		); err != nil {
			t.Fatal(err)
		}
	}

	if engine.State != models.Completed {
		t.Fatal("expected completed round")
	}

	if len(engine.WinnerIDs) != 1 ||
		engine.WinnerIDs[0] != "p1" {
		t.Fatal("expected player 1 to win")
	}

	if engine.Players[0].Chips != 1000 {
		t.Fatal("winner should receive the pot")
	}
}

func TestNextRound(t *testing.T) {

	engine := setupEngine(t)

	for _, id := range []string{"p1", "p2", "p3", "p4"} {

		if err := engine.PerformAction(
			id,
			models.Call,
			0,
		); err != nil {
			t.Fatal(err)
		}
	}

	if !engine.CanStartNewRound() {
		t.Fatal("expected next round to be available")
	}

	if err := engine.StartRound(); err != nil {
		t.Fatal(err)
	}

	if engine.RoundNumber != 2 {
		t.Fatal("expected round number 2")
	}

	if engine.State != models.Betting {
		t.Fatal("expected betting state")
	}

	if engine.BettingManager.CurrentBet != 0 {
		t.Fatal("current bet should be reset")
	}

	if len(engine.WinnerIDs) != 0 {
		t.Fatal("previous winners should be cleared")
	}

	for _, player := range engine.Players {

		if len(player.Hand) != 3 {
			t.Fatal("expected new hand")
		}

		if player.CurrentBet != 0 || player.IsFolded {
			t.Fatal("player round state not reset")
		}
	}
}
