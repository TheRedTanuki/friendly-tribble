open System
open Browser
open Fable.Core
open Sutil
open Sutil.CoreElements
open Hubs

[<RequireQualifiedAccess>]
type State =
    | LookingForARoom
    | InRoom of room: Room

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

let app playerId gameServer state =
    let state = Store.make state

    fragment [
        Bind.el(
            state,
            function
            | State.LookingForARoom ->
                Views.JoinRoom.view
                    (State.InRoom >> Store.set state)
                    gameServer
            | State.InRoom room ->
                Views.Lobby.view playerId room gameServer
        )
    ]


// Entry point
promise {
    let gameServer = GameServer()
    let playerId = getPlayerId ()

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
