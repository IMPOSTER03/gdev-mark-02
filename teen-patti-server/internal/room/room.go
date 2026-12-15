package room

import (
	"errors"

	"teen-patti-server/internal/game"
)

const MaxPlayers = 4
const MinPlayers = 2

type Member struct {
	ID   string `json:"id"`
	Name string `json:"name"`
}

type Room struct {
	Code    string   `json:"roomCode"`
	HostID  string   `json:"hostId"`
	Members []Member `json:"players"`

	Engine      *game.Engine `json:"-"`
	TurnVersion uint64       `json:"-"`
}

func NewRoom(code string, host Member) *Room {
	return &Room{
		Code:    code,
		HostID:  host.ID,
		Members: []Member{host},
	}
}

func (r *Room) IsFull() bool {
	return len(r.Members) >= MaxPlayers
}

func (r *Room) IsEmpty() bool {
	return len(r.Members) == 0
}

func (r *Room) HasMember(playerID string) bool {
	for _, member := range r.Members {
		if member.ID == playerID {
			return true
		}
	}

	return false
}

func (r *Room) AddMember(member Member) error {
	if r.HasMember(member.ID) {
		return errors.New("player already in room")
	}

	if r.IsFull() {
		return errors.New("room is full")
	}

	r.Members = append(r.Members, member)

	return nil
}

func (r *Room) RemoveMember(playerID string) bool {
	for i, member := range r.Members {

		if member.ID != playerID {
			continue
		}

		r.Members = append(
			r.Members[:i],
			r.Members[i+1:]...,
		)

		// Assign a new host if the existing host leaves.
		if r.HostID == playerID {
			r.HostID = ""

			if len(r.Members) > 0 {
				r.HostID = r.Members[0].ID
			}
		}

		return true
	}

	return false
}

func (r *Room) HasGame() bool {
	return r.Engine != nil
}

func (r *Room) IsHost(playerID string) bool {
	return r.HostID == playerID
}
