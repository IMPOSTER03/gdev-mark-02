package room

import (
	"crypto/rand"
	"errors"
	"math/big"
	"strings"
)

const roomCodeLength = 6

const alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"

type Manager struct {
	rooms map[string]*Room
}

func NewManager() *Manager {
	return &Manager{
		rooms: make(map[string]*Room),
	}
}

func generateRoomCode() (string, error) {
	code := make([]byte, roomCodeLength)

	for i := range code {
		index, err := rand.Int(
			rand.Reader,
			big.NewInt(int64(len(alphabet))),
		)

		if err != nil {
			return "", err
		}

		code[i] = alphabet[index.Int64()]
	}

	return string(code), nil
}

func (m *Manager) CreateRoom(host Member) (*Room, error) {
	for {
		code, err := generateRoomCode()

		if err != nil {
			return nil, err
		}

		// Check for room code collision.
		if _, exists := m.rooms[code]; exists {
			continue
		}

		newRoom := NewRoom(code, host)

		m.rooms[code] = newRoom

		return newRoom, nil
	}
}

func (m *Manager) GetRoom(code string) (*Room, bool) {
	code = strings.ToUpper(strings.TrimSpace(code))

	existingRoom, exists := m.rooms[code]

	return existingRoom, exists
}

func (m *Manager) JoinRoom(
	code string,
	member Member,
) (*Room, error) {

	existingRoom, exists := m.GetRoom(code)

	if !exists {
		return nil, errors.New("room not found")
	}

	if existingRoom.HasGame() {
		return nil, errors.New("game has already started")
	}

	if err := existingRoom.AddMember(member); err != nil {
		return nil, err
	}

	return existingRoom, nil
}

func (m *Manager) LeaveRoom(
	code string,
	playerID string,
) (*Room, error) {

	existingRoom, exists := m.GetRoom(code)

	if !exists {
		return nil, errors.New("room not found")
	}

	if !existingRoom.RemoveMember(playerID) {
		return nil, errors.New("player not found in room")
	}

	if existingRoom.IsEmpty() {
		delete(m.rooms, existingRoom.Code)

		return nil, nil
	}

	return existingRoom, nil
}
