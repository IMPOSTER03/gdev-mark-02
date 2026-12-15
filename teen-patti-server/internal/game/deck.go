package game

import (
	"crypto/rand"
	"errors"
	"math/big"

	"teen-patti-server/internal/models"
)

type Deck struct {
	cards []models.Card
}

func NewDeck() *Deck {
	deck := &Deck{}

	deck.Generate()

	return deck
}

func (d *Deck) Generate() {
	d.cards = make([]models.Card, 0, 52)

	suits := []models.Suit{
		models.Hearts,
		models.Diamonds,
		models.Clubs,
		models.Spades,
	}

	for _, suit := range suits {
		for rank := models.Two; rank <= models.Ace; rank++ {

			card := models.Card{
				Rank: rank,
				Suit: suit,
			}

			d.cards = append(d.cards, card)
		}
	}
}

func (d *Deck) Shuffle() error {
	for i := len(d.cards) - 1; i > 0; i-- {

		index, err := rand.Int(
			rand.Reader,
			big.NewInt(int64(i+1)),
		)

		if err != nil {
			return err
		}

		j := int(index.Int64())

		d.cards[i], d.cards[j] =
			d.cards[j], d.cards[i]
	}

	return nil
}

func (d *Deck) Draw() (models.Card, error) {
	if len(d.cards) == 0 {
		return models.Card{}, errors.New("deck is empty")
	}

	lastIndex := len(d.cards) - 1

	card := d.cards[lastIndex]

	d.cards = d.cards[:lastIndex]

	return card, nil
}

func (d *Deck) RemainingCards() int {
	return len(d.cards)
}
