package models

type PlayerAction string

const (
	Call  PlayerAction = "call"
	Raise PlayerAction = "raise"
	Fold  PlayerAction = "fold"
)
