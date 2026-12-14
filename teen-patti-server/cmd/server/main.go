package main

import (
	"log"
	"net/http"

	"teen-patti-server/internal/websocket"
)

func main() {

	hub := websocket.NewHub()

	go hub.Run()

	http.HandleFunc("/ws", func(
		w http.ResponseWriter,
		r *http.Request,
	) {
		websocket.ServeWS(hub, w, r)
	})

	http.HandleFunc("/health", func(
		w http.ResponseWriter,
		r *http.Request,
	) {
		w.Write([]byte("Server is running"))
	})

	log.Println("Server started on port 8080")

	err := http.ListenAndServe(":8080", nil)

	if err != nil {
		log.Fatal(err)
	}
}
