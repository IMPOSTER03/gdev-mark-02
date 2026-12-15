package game

import (
	"errors"

	"teen-patti-server/internal/models"
)

type Engine struct {
	Players []*models.Player
	State   models.RoundState

	Deck           *Deck
	BettingManager *BettingManager
	TurnManager    *TurnManager

	WinnerIDs   []string
	WinningPot  int
	RoundNumber int
}

func NewEngine(players []*models.Player) *Engine {

	return &Engine{
		Players:        players,
		State:          models.Waiting,
		Deck:           NewDeck(),
		BettingManager: NewBettingManager(),
		TurnManager:    NewTurnManager(),
		WinnerIDs:      make([]string, 0),
	}
}

// ==========================================
// START NEW ROUND
// ==========================================

func (e *Engine) StartRound() error {

	if e.State != models.Waiting &&
		e.State != models.Completed {
		return errors.New("round already in progress")
	}

	if len(e.Players) < 2 || len(e.Players) > 4 {
		return errors.New("game requires 2 to 4 players")
	}

	eligiblePlayers := 0

	for _, player := range e.Players {
		if player.IsConnected && player.Chips > 0 {
			eligiblePlayers++
		}
	}

	if eligiblePlayers < 2 {
		return errors.New("not enough players with chips")
	}

	if err := e.BettingManager.Reset(); err != nil {
		return err
	}

	// Prepare a shuffled deck before changing round state.
	deck := NewDeck()

	if err := deck.Shuffle(); err != nil {
		return err
	}

	e.Deck = deck

	e.WinnerIDs = make([]string, 0)
	e.WinningPot = 0

	for _, player := range e.Players {

		player.ResetForNewRound()
	}

	e.State = models.Dealing

	if err := e.dealCards(); err != nil {
		return err
	}

	if err := e.TurnManager.Initialize(e.Players); err != nil {
		return err
	}

	e.RoundNumber++

	e.State = models.Betting

	return nil
}

// ==========================================
// DEAL CARDS
// ==========================================

func (e *Engine) dealCards() error {

	for i := 0; i < models.MaxHandSize; i++ {

		for _, player := range e.Players {

			if player.IsFolded {
				continue
			}

			card, err := e.Deck.Draw()

			if err != nil {
				return err
			}

			if err := player.AddCard(card); err != nil {
				return err
			}
		}
	}

	return nil
}

// ==========================================
// FIND PLAYER
// ==========================================

func (e *Engine) GetPlayer(
	playerID string,
) *models.Player {

	for _, player := range e.Players {
		if player.ID == playerID {
			return player
		}
	}

	return nil
}

func (e *Engine) CurrentPlayer() *models.Player {

	if e.State != models.Betting {
		return nil
	}

	return e.TurnManager.CurrentPlayer()
}

// ==========================================
// VALIDATE PLAYER ACTION
// ==========================================

func (e *Engine) CanPerformAction(
	playerID string,
	action models.PlayerAction,
	amount int,
) error {

	if e.State != models.Betting {
		return errors.New("game is not in betting state")
	}

	player := e.GetPlayer(playerID)

	if player == nil {
		return errors.New("player not found")
	}

	if !player.IsConnected {
		return errors.New("player is disconnected")
	}

	if player.IsFolded {
		return errors.New("player has folded")
	}

	if !e.TurnManager.IsPlayerTurn(playerID) {
		return errors.New("not your turn")
	}

	switch action {

	case models.Call:

		if !e.BettingManager.CanCall(player) {
			return errors.New("cannot call")
		}

	case models.Raise:

		if !e.BettingManager.CanRaise(player, amount) {
			return errors.New("invalid raise amount")
		}

	case models.Fold:
		return nil

	default:
		return errors.New("unknown player action")
	}

	return nil
}

// ==========================================
// EXECUTE PLAYER ACTION
// ==========================================

func (e *Engine) PerformAction(
	playerID string,
	action models.PlayerAction,
	amount int,
) error {

	if err := e.CanPerformAction(
		playerID,
		action,
		amount,
	); err != nil {
		return err
	}

	player := e.GetPlayer(playerID)

	switch action {

	case models.Call:

		if err := e.BettingManager.Call(player); err != nil {
			return err
		}

		e.TurnManager.MarkPlayerActed(playerID)

	case models.Raise:

		if err := e.BettingManager.Raise(
			player,
			amount,
		); err != nil {
			return err
		}

		e.TurnManager.ResetAfterRaise(playerID)

	case models.Fold:

		if err := e.BettingManager.Fold(player); err != nil {
			return err
		}

		e.TurnManager.MarkPlayerActed(playerID)
	}

	if e.TurnManager.IsBettingComplete(
		e.BettingManager.CurrentBet,
	) {
		return e.completeRound()
	}

	return e.TurnManager.MoveToNextPlayer(
		e.BettingManager.CurrentBet,
	)
}

// ==========================================
// COMPLETE ROUND
// ==========================================

func (e *Engine) completeRound() error {

	activePlayers :=
		e.TurnManager.GetActivePlayerCount()

	// Defensive fallback: no eligible winner.
	if activePlayers == 0 {

		if err := e.BettingManager.RefundPot(
			e.Players,
		); err != nil {
			return err
		}

		e.WinnerIDs = make([]string, 0)
		e.WinningPot = 0
		e.State = models.Completed

		return nil
	}

	var winners []*models.Player

	if e.TurnManager.GetActivePlayerCount() == 1 {

		for _, player := range e.Players {

			if !player.IsFolded {
				winners = append(winners, player)
				break
			}
		}

	} else {

		var err error

		winners, err = DetermineWinners(e.Players)

		if err != nil {
			return err
		}
	}

	e.State = models.Showdown

	winningPot := e.BettingManager.Pot

	if err := e.BettingManager.DistributePot(
		winners,
	); err != nil {
		return err
	}

	e.WinningPot = winningPot

	e.WinnerIDs = make([]string, 0, len(winners))

	for _, winner := range winners {
		e.WinnerIDs = append(e.WinnerIDs, winner.ID)
	}

	e.State = models.Completed

	return nil
}

// ==========================================
// GAME INFORMATION
// ==========================================

func (e *Engine) TotalChips() int {

	total := e.BettingManager.Pot

	for _, player := range e.Players {
		total += player.Chips
	}

	return total
}

func (e *Engine) CanStartNewRound() bool {

	if e.State != models.Completed {
		return false
	}

	eligiblePlayers := 0

	for _, player := range e.Players {
		if player.IsConnected && player.Chips > 0 {
			eligiblePlayers++
		}
	}

	return eligiblePlayers >= 2
}

func (e *Engine) GetConnectedPlayerCount() int {

	count := 0

	for _, player := range e.Players {
		if player.IsConnected {
			count++
		}
	}

	return count
}

func (e *Engine) HandlePlayerDisconnected(
	playerID string,
) error {

	player := e.GetPlayer(playerID)

	if player == nil {
		return errors.New("player not found")
	}

	if !player.IsConnected {
		return nil
	}

	// Preserve the completed round's results.
	if e.State != models.Betting {
		player.IsConnected = false
		return nil
	}

	wasCurrentPlayer :=
		e.TurnManager.IsPlayerTurn(playerID)

	player.Disconnect()

	e.TurnManager.MarkPlayerActed(playerID)

	// Check if the round should now finish.
	if e.TurnManager.IsBettingComplete(
		e.BettingManager.CurrentBet,
	) {
		return e.completeRound()
	}

	// Advance only if the disconnected player
	// was responsible for the current turn.
	if wasCurrentPlayer {
		return e.TurnManager.MoveToNextPlayer(
			e.BettingManager.CurrentBet,
		)
	}

	return nil
}
