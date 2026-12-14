package websocket

import (
	"log"
	"time"

	"github.com/gorilla/websocket"
)

type Client struct {
	hub  *Hub
	conn *websocket.Conn
	send chan []byte

	ID       string
	Name     string
	RoomCode string
}

type ClientMessage struct {
	Client  *Client
	Message []byte
}

func NewClient(hub *Hub, conn *websocket.Conn) *Client {
	return &Client{
		hub:  hub,
		conn: conn,
		send: make(chan []byte, 256),
	}
}

func (c *Client) ReadPump() {
	defer func() {
		c.hub.unregister <- c
		c.conn.Close()
	}()

	c.conn.SetReadLimit(4096)

	for {
		messageType, message, err := c.conn.ReadMessage()

		if err != nil {
			log.Println("Read error:", err)
			return
		}

		if messageType != websocket.TextMessage {
			continue
		}

		c.hub.incoming <- ClientMessage{
			Client:  c,
			Message: message,
		}
	}
}

func (c *Client) WritePump() {
	defer c.conn.Close()

	for message := range c.send {

		err := c.conn.SetWriteDeadline(
			time.Now().Add(10 * time.Second),
		)

		if err != nil {
			return
		}

		err = c.conn.WriteMessage(
			websocket.TextMessage,
			message,
		)

		if err != nil {
			log.Println("Write error:", err)
			return
		}
	}
}
