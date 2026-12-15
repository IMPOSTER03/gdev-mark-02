package main

import (
	"log"
	"net/http"
	"os"

	"teen-patti-server/internal/websocket"
)

func main() {

	hub := websocket.NewHub()

	go hub.Run()

	port := os.Getenv("PORT")

	if port == "" {
		port = "8080"
	}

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
		w.WriteHeader(http.StatusOK)
		w.Write([]byte("Server is running"))
	})

	log.Printf("Server started on port %s", port)

	err := http.ListenAndServe(":"+port, nil)

	if err != nil {
		log.Fatal(err)
	}
}
