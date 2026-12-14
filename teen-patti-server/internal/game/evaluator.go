package game

import (
	"errors"
	"sort"

	"teen-patti-server/internal/models"
)

func Evaluate(
	hand []models.Card,
) (models.HandResult, error) {

	if len(hand) != 3 {
		return models.HandResult{},
			errors.New("hand must contain exactly 3 cards")
	}

	ranks := make([]int, 3)

	for i, card := range hand {
		ranks[i] = int(card.Rank)
	}

	sort.Sort(sort.Reverse(sort.IntSlice(ranks)))

	sameSuit := hand[0].Suit == hand[1].Suit &&
		hand[1].Suit == hand[2].Suit

	isTrail := ranks[0] == ranks[1] &&
		ranks[1] == ranks[2]

	sequenceStrength := getSequenceStrength(ranks)

	isSequence := sequenceStrength > 0

	if isTrail {
		return models.HandResult{
			Rank:        models.Trail,
			TieBreakers: []int{ranks[0]},
		}, nil
	}

	if isSequence && sameSuit {
		return models.HandResult{
			Rank:        models.PureSequence,
			TieBreakers: []int{sequenceStrength},
		}, nil
	}

	if isSequence {
		return models.HandResult{
			Rank:        models.Sequence,
			TieBreakers: []int{sequenceStrength},
		}, nil
	}

	if sameSuit {
		return models.HandResult{
			Rank:        models.Color,
			TieBreakers: ranks,
		}, nil
	}

	if ranks[0] == ranks[1] {
		return models.HandResult{
			Rank: models.Pair,
			TieBreakers: []int{
				ranks[0],
				ranks[2],
			},
		}, nil
	}

	if ranks[1] == ranks[2] {
		return models.HandResult{
			Rank: models.Pair,
			TieBreakers: []int{
				ranks[1],
				ranks[0],
			},
		}, nil
	}

	return models.HandResult{
		Rank:        models.HighCard,
		TieBreakers: ranks,
	}, nil
}

func getSequenceStrength(ranks []int) int {

	// A-K-Q: highest sequence.
	if ranks[0] == 14 &&
		ranks[1] == 13 &&
		ranks[2] == 12 {
		return 14
	}

	// A-2-3: second-highest sequence.
	if ranks[0] == 14 &&
		ranks[1] == 3 &&
		ranks[2] == 2 {
		return 13
	}

	// Regular consecutive sequence.
	if ranks[0]-ranks[1] == 1 &&
		ranks[1]-ranks[2] == 1 {
		return ranks[0] - 1
	}

	return 0
}

func Compare(
	first models.HandResult,
	second models.HandResult,
) int {

	if first.Rank > second.Rank {
		return 1
	}

	if first.Rank < second.Rank {
		return -1
	}

	for i := range first.TieBreakers {

		if first.TieBreakers[i] >
			second.TieBreakers[i] {
			return 1
		}

		if first.TieBreakers[i] <
			second.TieBreakers[i] {
			return -1
		}
	}

	return 0
}

func DetermineWinners(
	players []*models.Player,
) ([]*models.Player, error) {

	winners := make([]*models.Player, 0)

	var bestHand models.HandResult

	for _, player := range players {

		if player.IsFolded {
			continue
		}

		currentHand, err := Evaluate(player.Hand)

		if err != nil {
			return nil, err
		}

		if len(winners) == 0 {
			bestHand = currentHand
			winners = append(winners, player)
			continue
		}

		comparison := Compare(currentHand, bestHand)

		if comparison > 0 {

			winners = winners[:0]

			winners = append(winners, player)

			bestHand = currentHand

		} else if comparison == 0 {

			winners = append(winners, player)
		}
	}

	if len(winners) == 0 {
		return nil, errors.New("no eligible winners")
	}

	return winners, nil
}
