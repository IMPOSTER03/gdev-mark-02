package websocket

import (
	"encoding/json"
	"log"

	"teen-patti-server/internal/game"
	"teen-patti-server/internal/models"
	"teen-patti-server/internal/room"
)

func (h *Hub) handleStartGame(client *Client) {

	r, exists := h.roomManager.GetRoom(client.RoomCode)

	if !exists {
		h.sendError(client, "room not found")
		return
	}

	if !r.IsHost(client.ID) {
		h.sendError(client, "only host can start game")
		return
	}

	if r.HasGame() {
		h.sendError(client, "game already started")
		return
	}

	if len(r.Members) < room.MinPlayers ||
		len(r.Members) > room.MaxPlayers {

		h.sendError(client, "2 to 4 players required")
		return
	}

	players := make([]*models.Player, 0, len(r.Members))

	for _, member := range r.Members {

		player := models.NewPlayer(
			member.ID,
			member.Name,
		)

		players = append(players, player)
	}

	engine := game.NewEngine(players)

	if err := engine.StartRound(); err != nil {
		h.sendError(client, err.Error())
		return
	}

	r.Engine = engine
	r.TurnVersion++

	h.broadcastToRoom(
		r.Code,
		models.GameStarted,
		map[string]any{
			"roomCode": r.Code,
		},
	)

	h.sendPrivateHands(r)

	h.broadcastGameState(r)

	log.Printf("Game started in room %s", r.Code)
}

func (h *Hub) handlePlayerAction(
	client *Client,
	payload json.RawMessage,
) {

	r, exists := h.roomManager.GetRoom(client.RoomCode)

	if !exists || !r.HasGame() {
		h.sendError(client, "game not found")
		return
	}

	var data models.PlayerActionPayload

	if err := json.Unmarshal(payload, &data); err != nil {
		h.sendError(client, "invalid action payload")
		return
	}

	if data.RoundNumber != r.Engine.RoundNumber ||
		data.TurnVersion != r.TurnVersion {

		h.sendError(client, "outdated action request")
		return
	}

	err := r.Engine.PerformAction(
		client.ID,
		data.Action,
		data.Amount,
	)

	if err != nil {
		h.sendError(client, err.Error())
		return
	}

	r.TurnVersion++

	h.broadcastGameState(r)

	if r.Engine.State == models.Completed {
		h.broadcastRoundCompleted(r)
	}
}

func (h *Hub) handleNextRound(client *Client) {

	r, exists := h.roomManager.GetRoom(client.RoomCode)

	if !exists || !r.HasGame() {
		h.sendError(client, "game not found")
		return
	}

	if !r.IsHost(client.ID) {
		h.sendError(client, "only host can start next round")
		return
	}

	if !r.Engine.CanStartNewRound() {
		h.sendError(client, "cannot start next round")
		return
	}

	if err := r.Engine.StartRound(); err != nil {
		h.sendError(client, err.Error())
		return
	}

	r.TurnVersion++

	h.sendPrivateHands(r)

	h.broadcastGameState(r)
}

func (h *Hub) broadcastGameState(r *room.Room) {

	engine := r.Engine

	if engine == nil {
		return
	}

	players := make(
		[]models.PublicPlayerState,
		0,
		len(engine.Players),
	)

	for _, player := range engine.Players {

		players = append(
			players,
			models.PublicPlayerState{
				ID:          player.ID,
				Name:        player.Name,
				Chips:       player.Chips,
				CurrentBet:  player.CurrentBet,
				IsFolded:    player.IsFolded,
				IsConnected: player.IsConnected,
				CardCount:   len(player.Hand),
			},
		)
	}

	currentTurn := ""

	if player := engine.CurrentPlayer(); player != nil {
		currentTurn = player.ID
	}

	state := models.GameStatePayload{
		RoomCode:    r.Code,
		HostID:      r.HostID,
		State:       engine.State,
		RoundNumber: engine.RoundNumber,
		TurnVersion: r.TurnVersion,

		Pot:         engine.BettingManager.Pot,
		CurrentBet:  engine.BettingManager.CurrentBet,
		CurrentTurn: currentTurn,

		Players: players,

		WinnerIDs:        engine.WinnerIDs,
		WinningPot:       engine.WinningPot,
		CanStartNewRound: engine.CanStartNewRound(),
	}

	h.broadcastToRoom(
		r.Code,
		models.GameState,
		state,
	)
}

func (h *Hub) sendPrivateHands(r *room.Room) {

	if r.Engine == nil {
		return
	}

	for client := range h.clients {

		if client.RoomCode != r.Code {
			continue
		}

		player := r.Engine.GetPlayer(client.ID)

		if player == nil {
			continue
		}

		cards := append([]models.Card{}, player.Hand...)

		payload := models.PrivateHandPayload{
			PlayerID:    player.ID,
			RoundNumber: r.Engine.RoundNumber,
			Cards:       cards,
		}

		h.sendToClient(
			client,
			models.PrivateHand,
			payload,
		)
	}
}

func (h *Hub) broadcastRoundCompleted(r *room.Room) {

	engine := r.Engine

	revealedHands := make([]models.RevealedHand, 0)

	activeCount := engine.TurnManager.GetActivePlayerCount()

	if activeCount > 1 {

		for _, player := range engine.Players {

			if player.IsFolded {
				continue
			}

			result, err := game.Evaluate(player.Hand)

			if err != nil {
				log.Println("Hand evaluation error:", err)
				continue
			}

			revealedHands = append(
				revealedHands,
				models.RevealedHand{
					PlayerID: player.ID,
					Cards:    player.Hand,
					Result:   result,
				},
			)
		}
	}

	payload := models.RoundCompletedPayload{
		RoundNumber:   engine.RoundNumber,
		WinnerIDs:     engine.WinnerIDs,
		WinningPot:    engine.WinningPot,
		RevealedHands: revealedHands,
	}

	h.broadcastToRoom(
		r.Code,
		models.RoundCompleted,
		payload,
	)
}

func (h *Hub) endGameSession(r *room.Room) {

	if r.Engine == nil {
		return
	}

	r.Engine = nil

	h.broadcastToRoom(
		r.Code,
		models.GameEnded,
		map[string]string{
			"reason": "a player left the room",
		},
	)
}

func (h *Hub) handleGameDisconnection(
	r *room.Room,
	playerID string,
) {

	if r.Engine == nil {
		return
	}

	engine := r.Engine

	previousState := engine.State

	err := engine.HandlePlayerDisconnected(playerID)

	if err != nil {
		log.Printf(
			"Game disconnection error: %v",
			err,
		)

		h.endGameSession(r)
		return
	}

	r.TurnVersion++

	connectedPlayers :=
		engine.GetConnectedPlayerCount()

	log.Printf(
		"Player %s disconnected from game %s. Remaining: %d",
		playerID,
		r.Code,
		connectedPlayers,
	)

	// Broadcast updated player status and turn.
	h.broadcastGameState(r)

	// Disconnection may have completed the round.
	if previousState != models.Completed &&
		engine.State == models.Completed {

		h.broadcastRoundCompleted(r)
	}

	// End session only when insufficient players remain.
	if connectedPlayers < room.MinPlayers {

		log.Printf(
			"Ending game %s: insufficient players",
			r.Code,
		)

		h.endGameSession(r)
		return
	}

	log.Printf(
		"Game %s continues with %d players",
		r.Code,
		connectedPlayers,
	)
}
