package websocket

import (
	"log"
	"net/http"
	"os"
	"strings"

	"github.com/gorilla/websocket"
)

func isAllowedOrigin(r *http.Request) bool {

	origin := r.Header.Get("Origin")

	// Allow native clients such as Unity Editor
	// and Postman when no Origin header is provided.
	if origin == "" {
		return true
	}

	allowedOrigins := strings.Split(
		os.Getenv("ALLOWED_ORIGINS"),
		",",
	)

	for _, allowedOrigin := range allowedOrigins {

		if strings.TrimSpace(allowedOrigin) == origin {
			return true
		}
	}

	log.Printf("Rejected WebSocket origin: %s", origin)

	return false
}

var upgrader = websocket.Upgrader{
	ReadBufferSize:  1024,
	WriteBufferSize: 1024,
	CheckOrigin:     isAllowedOrigin,
}

func ServeWS(
	hub *Hub,
	w http.ResponseWriter,
	r *http.Request,
) {

	conn, err := upgrader.Upgrade(w, r, nil)

	if err != nil {
		log.Println("WebSocket upgrade failed:", err)
		return
	}

	client := NewClient(hub, conn)

	hub.register <- client

	go client.WritePump()

	go client.ReadPump()
}
