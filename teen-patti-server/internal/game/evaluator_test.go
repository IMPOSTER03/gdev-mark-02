package game

import (
	"testing"

	"teen-patti-server/internal/models"
)

func card(rank models.Rank, suit models.Suit) models.Card {
	return models.Card{
		Rank: rank,
		Suit: suit,
	}
}

func TestEvaluate(t *testing.T) {

	tests := []struct {
		name     string
		hand     []models.Card
		expected models.HandRank
	}{
		{
			name: "Trail",
			hand: []models.Card{
				card(models.Ace, models.Hearts),
				card(models.Ace, models.Spades),
				card(models.Ace, models.Clubs),
			},
			expected: models.Trail,
		},
		{
			name: "Pure Sequence",
			hand: []models.Card{
				card(models.Ace, models.Hearts),
				card(models.King, models.Hearts),
				card(models.Queen, models.Hearts),
			},
			expected: models.PureSequence,
		},
		{
			name: "Sequence",
			hand: []models.Card{
				card(models.Nine, models.Hearts),
				card(models.Eight, models.Spades),
				card(models.Seven, models.Clubs),
			},
			expected: models.Sequence,
		},
		{
			name: "Color",
			hand: []models.Card{
				card(models.Ace, models.Clubs),
				card(models.Jack, models.Clubs),
				card(models.Five, models.Clubs),
			},
			expected: models.Color,
		},
		{
			name: "Pair",
			hand: []models.Card{
				card(models.King, models.Hearts),
				card(models.King, models.Spades),
				card(models.Five, models.Clubs),
			},
			expected: models.Pair,
		},
		{
			name: "High Card",
			hand: []models.Card{
				card(models.Ace, models.Hearts),
				card(models.Jack, models.Spades),
				card(models.Seven, models.Clubs),
			},
			expected: models.HighCard,
		},
		{
			name: "Ace Two Three",
			hand: []models.Card{
				card(models.Ace, models.Hearts),
				card(models.Two, models.Spades),
				card(models.Three, models.Clubs),
			},
			expected: models.Sequence,
		},
		{
			name: "King Ace Two is not sequence",
			hand: []models.Card{
				card(models.King, models.Hearts),
				card(models.Ace, models.Spades),
				card(models.Two, models.Clubs),
			},
			expected: models.HighCard,
		},
	}

	for _, tt := range tests {

		t.Run(tt.name, func(t *testing.T) {

			result, err := Evaluate(tt.hand)

			if err != nil {
				t.Fatal(err)
			}

			if result.Rank != tt.expected {
				t.Errorf(
					"expected %v, got %v",
					tt.expected,
					result.Rank,
				)
			}
		})
	}
}

func TestCompare(t *testing.T) {

	tests := []struct {
		name     string
		first    models.HandResult
		second   models.HandResult
		expected int
	}{
		{
			name: "Trail beats sequence",
			first: models.HandResult{
				Rank:        models.Trail,
				TieBreakers: []int{2},
			},
			second: models.HandResult{
				Rank:        models.Sequence,
				TieBreakers: []int{14},
			},
			expected: 1,
		},
		{
			name: "Higher kicker wins",
			first: models.HandResult{
				Rank:        models.Pair,
				TieBreakers: []int{13, 9},
			},
			second: models.HandResult{
				Rank:        models.Pair,
				TieBreakers: []int{13, 5},
			},
			expected: 1,
		},
		{
			name: "Equal hands",
			first: models.HandResult{
				Rank:        models.Pair,
				TieBreakers: []int{13, 5},
			},
			second: models.HandResult{
				Rank:        models.Pair,
				TieBreakers: []int{13, 5},
			},
			expected: 0,
		},
		{
			name: "A23 beats KQJ",
			first: models.HandResult{
				Rank:        models.Sequence,
				TieBreakers: []int{13},
			},
			second: models.HandResult{
				Rank:        models.Sequence,
				TieBreakers: []int{12},
			},
			expected: 1,
		},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {

			result := Compare(tt.first, tt.second)

			if result != tt.expected {
				t.Errorf(
					"expected %d, got %d",
					tt.expected,
					result,
				)
			}
		})
	}
}
