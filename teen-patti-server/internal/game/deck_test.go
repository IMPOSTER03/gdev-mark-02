package game

import (
	"testing"

	"teen-patti-server/internal/models"
)

func TestDeckGeneration(t *testing.T) {
	deck := NewDeck()

	if deck.RemainingCards() != 52 {
		t.Fatalf(
			"expected 52 cards, got %d",
			deck.RemainingCards(),
		)
	}
}

func TestDeckShuffleAndUniqueCards(t *testing.T) {
	deck := NewDeck()

	if err := deck.Shuffle(); err != nil {
		t.Fatal(err)
	}

	seen := make(map[models.Card]bool)

	for i := 0; i < 52; i++ {

		card, err := deck.Draw()

		if err != nil {
			t.Fatal(err)
		}

		if seen[card] {
			t.Fatalf("duplicate card: %+v", card)
		}

		seen[card] = true
	}

	if deck.RemainingCards() != 0 {
		t.Fatal("expected empty deck")
	}
}

func TestDrawFromEmptyDeck(t *testing.T) {
	deck := NewDeck()

	for i := 0; i < 52; i++ {
		if _, err := deck.Draw(); err != nil {
			t.Fatal(err)
		}
	}

	_, err := deck.Draw()

	if err == nil {
		t.Fatal("expected an empty deck error")
	}
}

func TestDealFourPlayers(t *testing.T) {
	deck := NewDeck()

	if err := deck.Shuffle(); err != nil {
		t.Fatal(err)
	}

	players := []*models.Player{
		models.NewPlayer("p1", "Player 1"),
		models.NewPlayer("p2", "Player 2"),
		models.NewPlayer("p3", "Player 3"),
		models.NewPlayer("p4", "Player 4"),
	}

	for i := 0; i < 3; i++ {
		for _, player := range players {

			card, err := deck.Draw()

			if err != nil {
				t.Fatal(err)
			}

			if err := player.AddCard(card); err != nil {
				t.Fatal(err)
			}
		}
	}

	for _, player := range players {
		if len(player.Hand) != 3 {
			t.Fatalf(
				"%s should have 3 cards",
				player.Name,
			)
		}
	}

	if deck.RemainingCards() != 40 {
		t.Fatal("expected 40 remaining cards")
	}
}
