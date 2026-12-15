package models

import "errors"

const MaxHandSize = 3
const StartingChips = 1000

type Player struct {
	ID          string `json:"id"`
	Name        string `json:"name"`
	Chips       int    `json:"chips"`
	CurrentBet  int    `json:"currentBet"`
	IsFolded    bool   `json:"isFolded"`
	IsConnected bool   `json:"isConnected"`
	Hand        []Card `json:"-"`
}

func NewPlayer(id string, name string) *Player {
	return &Player{
		ID:          id,
		Name:        name,
		Chips:       StartingChips,
		CurrentBet:  0,
		IsFolded:    false,
		IsConnected: true,
		Hand:        make([]Card, 0, MaxHandSize),
	}
}

func (p *Player) AddCard(card Card) error {
	if len(p.Hand) >= MaxHandSize {
		return errors.New("player hand is full")
	}

	p.Hand = append(p.Hand, card)

	return nil
}

func (p *Player) PlaceBet(amount int) error {
	if p.IsFolded {
		return errors.New("player has folded")
	}

	if amount < 0 {
		return errors.New("invalid bet amount")
	}

	if amount > p.Chips {
		return errors.New("insufficient chips")
	}

	p.Chips -= amount
	p.CurrentBet += amount

	return nil
}

func (p *Player) AddChips(amount int) error {
	if amount < 0 {
		return errors.New("invalid chip amount")
	}

	p.Chips += amount

	return nil
}

func (p *Player) Fold() {
	p.IsFolded = true
}

func (p *Player) ResetForNewRound() {
	p.CurrentBet = 0
	p.IsFolded = !p.IsConnected || p.Chips == 0
	p.Hand = p.Hand[:0]
}

func (p *Player) Disconnect() {
	p.IsConnected = false
	p.Fold()
}
