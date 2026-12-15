package models

type RoundState string

const (
	Waiting   RoundState = "waiting"
	Dealing   RoundState = "dealing"
	Betting   RoundState = "betting"
	Showdown  RoundState = "showdown"
	Completed RoundState = "completed"
)
