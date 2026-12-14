package models

import "encoding/json"

const (
	CreateRoom  = "create_room"
	JoinRoom    = "join_room"
	LeaveRoom   = "leave_room"
	RoomMessage = "room_message"

	RoomCreated = "room_created"
	RoomJoined  = "room_joined"
	RoomLeft    = "room_left"
	RoomState   = "room_state"
	Error       = "error"
)

type IncomingMessage struct {
	Type    string          `json:"type"`
	Payload json.RawMessage `json:"payload"`
}

type OutgoingMessage struct {
	Type    string `json:"type"`
	Payload any    `json:"payload"`
}

type CreateRoomPayload struct {
	Name string `json:"name"`
}

type JoinRoomPayload struct {
	RoomCode string `json:"roomCode"`
	Name     string `json:"name"`
}

type RoomMessagePayload struct {
	Message string `json:"message"`
}
