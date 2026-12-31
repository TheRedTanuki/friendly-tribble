open Types
open System
open Browser
open Fable.Core
open Sutil
open Sutil.CoreElements
open Hubs

let getPlayerId () =
    let storage =
        #if DEBUG
        sessionStorage
        #else
        localStorage
        #endif

    let playerId =
        storage.getItem "player-id"
        |> Option.ofObj
        |> Option.defaultWith (fun () -> Guid.NewGuid().ToString())

    storage.setItem("player-id", playerId)
    playerId

let app playerId (gameServer: GameServer) (state: State) =
    let state = Store.make state

    let quitRoom _ =
        if window.confirm "Are you sure you want to quit ?" then
            gameServer.QuitRoom() |> Promise.iter (fun () ->
                State.LookingForARoom |> Store.set state
            )

    fragment [
        Bind.el(state, function
            | State.LookingForARoom ->
                Views.JoinRoom.view
                    (State.InRoom >> Store.set state)
                    gameServer

            | State.InRoom room ->
                fragment [
                    disposeOnUnmount [
                        // Reset state when kicked
                        room.JustQuit.Subscribe(fun () ->
                            State.LookingForARoom |> Store.set state
                        )
                    ]

                    Html.button [
                        Attr.style [
                            Css.positionAbsolute
                            Css.top 10
                            Css.right 10
                            Css.backgroundColor "var(--danger)"
                            Css.boxShadow "var(--danger) 0 10px 20px -10px"
                            "width", "revert"
                        ]

                        text "QUIT"
                        onClick quitRoom []
                    ]

                    Views.Room.view playerId gameServer room
                ]
        )
    ]


// Entry point
promise {
    let playerId = getPlayerId ()
    let gameServer = GameServer playerId

    let! succeed = gameServer.Register playerId
    if not succeed then
        JS.console.error "Failed to register with server"
    else

    let! state =
        gameServer.RejoinRoom()
        |> Promise.map (function
            | None -> State.LookingForARoom
            | Some room -> room |> State.InRoom
        )

    state
    |> app playerId gameServer
    |> Program.mount
}
|> Promise.start
