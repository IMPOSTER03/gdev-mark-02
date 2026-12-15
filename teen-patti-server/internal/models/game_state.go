package models

type PublicPlayerState struct {
	ID          string `json:"id"`
	Name        string `json:"name"`
	Chips       int    `json:"chips"`
	CurrentBet  int    `json:"currentBet"`
	IsFolded    bool   `json:"isFolded"`
	IsConnected bool   `json:"isConnected"`
	CardCount   int    `json:"cardCount"`
}

type GameStatePayload struct {
	RoomCode    string     `json:"roomCode"`
	HostID      string     `json:"hostId"`
	State       RoundState `json:"state"`
	RoundNumber int        `json:"roundNumber"`
	TurnVersion uint64     `json:"turnVersion"`

	Pot         int    `json:"pot"`
	CurrentBet  int    `json:"currentBet"`
	CurrentTurn string `json:"currentTurn"`

	Players []PublicPlayerState `json:"players"`

	WinnerIDs        []string `json:"winnerIds"`
	WinningPot       int      `json:"winningPot"`
	CanStartNewRound bool     `json:"canStartNewRound"`
}

type PrivateHandPayload struct {
	PlayerID    string `json:"playerId"`
	RoundNumber int    `json:"roundNumber"`
	Cards       []Card `json:"cards"`
}

type RevealedHand struct {
	PlayerID string     `json:"playerId"`
	Cards    []Card     `json:"cards"`
	Result   HandResult `json:"result"`
}

type RoundCompletedPayload struct {
	RoundNumber   int            `json:"roundNumber"`
	WinnerIDs     []string       `json:"winnerIds"`
	WinningPot    int            `json:"winningPot"`
	RevealedHands []RevealedHand `json:"revealedHands"`
}
