package websocket

import (
	"encoding/json"
	"fmt"
	"log"
	"strings"

	"teen-patti-server/internal/models"
	"teen-patti-server/internal/room"
)

type Hub struct {
	clients     map[*Client]bool
	register    chan *Client
	unregister  chan *Client
	incoming    chan ClientMessage
	roomManager *room.Manager

	nextPlayerID uint64
}

func NewHub() *Hub {
	return &Hub{
		clients:     make(map[*Client]bool),
		register:    make(chan *Client),
		unregister:  make(chan *Client),
		incoming:    make(chan ClientMessage),
		roomManager: room.NewManager(),
	}
}

func (h *Hub) Run() {
	for {
		select {

		case client := <-h.register:

			h.nextPlayerID++

			client.ID = fmt.Sprintf(
				"player-%d",
				h.nextPlayerID,
			)

			h.clients[client] = true

			log.Printf(
				"Client connected: %s",
				client.ID,
			)

			// Send player identity to the connected client
			h.sendToClient(
				client,
				"connected",
				map[string]any{
					"playerId": client.ID,
				},
			)

		case client := <-h.unregister:

			h.removeClient(client)

		case incoming := <-h.incoming:

			if h.clients[incoming.Client] {
				h.handleMessage(incoming)
			}
		}
	}
}

// ==========================================
// MESSAGE ROUTING
// ==========================================

func (h *Hub) handleMessage(incoming ClientMessage) {
	client := incoming.Client

	var message models.IncomingMessage

	err := json.Unmarshal(
		incoming.Message,
		&message,
	)

	if err != nil {
		h.sendError(client, "invalid JSON message")
		return
	}

	switch message.Type {

	case models.CreateRoom:
		h.handleCreateRoom(client, message.Payload)

	case models.JoinRoom:
		h.handleJoinRoom(client, message.Payload)

	case models.LeaveRoom:
		h.handleLeaveRoom(client)

	case models.RoomMessage:
		h.handleRoomMessage(client, message.Payload)

	case models.StartGame:
		h.handleStartGame(client)

	case models.Action:
		h.handlePlayerAction(client, message.Payload)

	case models.NextRound:
		h.handleNextRound(client)

	default:
		h.sendError(client, "unknown message type")
	}
}

// ==========================================
// CREATE ROOM
// ==========================================

func (h *Hub) handleCreateRoom(
	client *Client,
	payload json.RawMessage,
) {
	if client.RoomCode != "" {
		h.sendError(client, "already in a room")
		return
	}

	var data models.CreateRoomPayload

	if err := json.Unmarshal(payload, &data); err != nil {
		h.sendError(client, "invalid create room payload")
		return
	}

	name := strings.TrimSpace(data.Name)

	if name == "" || len(name) > 32 {
		h.sendError(client, "invalid player name")
		return
	}

	newRoom, err := h.roomManager.CreateRoom(
		room.Member{
			ID:   client.ID,
			Name: name,
		},
	)

	if err != nil {
		h.sendError(client, "could not create room")
		return
	}

	client.Name = name
	client.RoomCode = newRoom.Code

	h.sendToClient(
		client,
		models.RoomCreated,
		map[string]any{
			"roomCode": newRoom.Code,
			"playerId": client.ID,
		},
	)

	h.broadcastRoomState(newRoom)

	log.Printf(
		"Room %s created by %s",
		newRoom.Code,
		client.ID,
	)
}

// ==========================================
// JOIN ROOM
// ==========================================

func (h *Hub) handleJoinRoom(
	client *Client,
	payload json.RawMessage,
) {
	if client.RoomCode != "" {
		h.sendError(client, "already in a room")
		return
	}

	var data models.JoinRoomPayload

	if err := json.Unmarshal(payload, &data); err != nil {
		h.sendError(client, "invalid join room payload")
		return
	}

	name := strings.TrimSpace(data.Name)

	if name == "" || len(name) > 32 {
		h.sendError(client, "invalid player name")
		return
	}

	existingRoom, err := h.roomManager.JoinRoom(
		data.RoomCode,
		room.Member{
			ID:   client.ID,
			Name: name,
		},
	)

	if err != nil {
		h.sendError(client, err.Error())
		return
	}

	client.Name = name
	client.RoomCode = existingRoom.Code

	h.sendToClient(
		client,
		models.RoomJoined,
		map[string]any{
			"roomCode": existingRoom.Code,
			"playerId": client.ID,
		},
	)

	h.broadcastRoomState(existingRoom)
}

// ==========================================
// LEAVE ROOM
// ==========================================

func (h *Hub) handleLeaveRoom(client *Client) {
	if client.RoomCode == "" {
		h.sendError(client, "not in a room")
		return
	}

	h.leaveRoom(client)

	h.sendToClient(
		client,
		models.RoomLeft,
		map[string]any{
			"message": "left room successfully",
		},
	)
}

func (h *Hub) leaveRoom(client *Client) {

	if client.RoomCode == "" {
		return
	}

	code := client.RoomCode

	existingRoom, err := h.roomManager.LeaveRoom(
		code,
		client.ID,
	)

	client.RoomCode = ""

	if err != nil {
		log.Println("Leave room error:", err)
		return
	}

	// No connected players remain.
	if existingRoom == nil {
		log.Printf("Empty room %s deleted", code)
		return
	}

	// Handle disconnection during an ongoing game.
	if existingRoom.HasGame() {
		h.handleGameDisconnection(
			existingRoom,
			client.ID,
		)
	}

	// Broadcast updated room membership and host.
	h.broadcastRoomState(existingRoom)
}

// ==========================================
// ROOM-SPECIFIC MESSAGING
// ==========================================

func (h *Hub) handleRoomMessage(
	client *Client,
	payload json.RawMessage,
) {
	if client.RoomCode == "" {
		h.sendError(client, "not in a room")
		return
	}

	var data models.RoomMessagePayload

	if err := json.Unmarshal(payload, &data); err != nil {
		h.sendError(client, "invalid room message")
		return
	}

	h.broadcastToRoom(
		client.RoomCode,
		models.RoomMessage,
		map[string]any{
			"playerId": client.ID,
			"name":     client.Name,
			"message":  data.Message,
		},
	)
}

// ==========================================
// BROADCASTING
// ==========================================

func (h *Hub) broadcastRoomState(r *room.Room) {
	h.broadcastToRoom(
		r.Code,
		models.RoomState,
		r,
	)
}

func (h *Hub) broadcastToRoom(
	roomCode string,
	messageType string,
	payload any,
) {
	message, err := json.Marshal(
		models.OutgoingMessage{
			Type:    messageType,
			Payload: payload,
		},
	)

	if err != nil {
		log.Println("Marshal error:", err)
		return
	}

	for client := range h.clients {

		if client.RoomCode != roomCode {
			continue
		}

		h.enqueue(client, message)
	}
}

func (h *Hub) sendToClient(
	client *Client,
	messageType string,
	payload any,
) {
	message, err := json.Marshal(
		models.OutgoingMessage{
			Type:    messageType,
			Payload: payload,
		},
	)

	if err != nil {
		log.Println("Marshal error:", err)
		return
	}

	h.enqueue(client, message)
}

func (h *Hub) sendError(
	client *Client,
	message string,
) {
	h.sendToClient(
		client,
		models.Error,
		map[string]string{
			"message": message,
		},
	)
}

func (h *Hub) enqueue(
	client *Client,
	message []byte,
) {
	if !h.clients[client] {
		return
	}

	select {

	case client.send <- message:

	default:
		// Closing the connection causes ReadPump
		// to notify the Hub for cleanup.
		client.conn.Close()
	}
}

// ==========================================
// CLIENT CLEANUP
// ==========================================

func (h *Hub) removeClient(client *Client) {
	if !h.clients[client] {
		return
	}

	delete(h.clients, client)

	close(client.send)

	client.conn.Close()

	h.leaveRoom(client)

	log.Printf(
		"Client disconnected: %s",
		client.ID,
	)
}
