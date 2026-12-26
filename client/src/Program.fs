open System
open Browser
open Sutil
open Sutil.CoreElements
open Hubs

type State =
    | LookingForARoom
    | InRoom of room: Room

let lookingForARoom enteredRoom (gameServer: GameServer) =
    let roomCode = Store.make ""

    fragment [
        disposeOnUnmount [ roomCode ]

        Html.h1 "Looking for a room"

        Html.input [
            Attr.typeText
            Bind.attr("value", roomCode)
        ]

        Html.button [
            text "Join room"
            onClick
                (fun _ ->
                    roomCode.Value
                    |> gameServer.JoinRoom
                    |> Promise.iter (function
                        | Some room -> enteredRoom room
                        | None -> ()
                    )
                )
                []
        ]

        Html.button [
            text "Create room"
            onClick
                (fun _ ->
                    gameServer.CreateRoom()
                    |> Promise.iter enteredRoom
                )
                []
        ]
    ]

let inARoom (playerId: string) (room: Room) =
    fragment [
        Html.h1 "In a room"

        // Code
        Html.div [
            text $"Room code: {room.Code}"
            Html.button [
                text "copy"
                onClick
                    (fun _ ->
                        navigator.clipboard |> Option.iter (fun c ->
                            room.Code
                            |> c.writeText
                            |> ignore
                        )
                    )
                    []
            ]
        ]

        // Player ID
        Html.div $"You are {playerId}"

        // Players
        Bind.el(
            room.Players,
            (Seq.map Html.listItem
             >> Html.unorderedList)
        )
    ]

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

let app playerId gameServer =
    let state = Store.make LookingForARoom

    fragment [
        Bind.el(
            state,
            function
            | LookingForARoom ->
                lookingForARoom
                    (InRoom >> Store.set state)
                    gameServer
            | InRoom room -> inARoom playerId room
        )
    ]


// Entry point
let gameServer = GameServer()
let playerId = getPlayerId ()

playerId
|> gameServer.Register
|> Promise.iter (fun _ ->
    app playerId gameServer
    |> Program.mount
)
