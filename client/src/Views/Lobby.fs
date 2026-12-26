module Views.Lobby

open Hubs
open Sutil
open Sutil.CoreElements

open Browser.Navigator

let view (playerId: string) (room: Room) (gameServer: GameServer) =
    let copyRoomCode _ =
        navigator.clipboard |> Option.iter (fun c ->
            room.Code
            |> c.writeText
            |> ignore
        )

    let startGame _ =
        gameServer.StartGame()
        |> Promise.map (printfn "Started game: %b")
        |> Promise.start

    fragment [
        Html.h1 "In a room"
        // Player ID
        Html.div $"You are {playerId}"

        // Code
        Html.div [
            Html.label [ text $"Room code: {room.Code}" ]
            Html.button [
                text "copy"
                onClick copyRoomCode []
            ]
        ]

        // Players
        Bind.el(
            room.Players,
            (Seq.map Html.listItem
             >> Html.unorderedList)
        )

        // Start game
        if room.IsManager then
            Html.button [
                text "Start game"
                onClick startGame []
            ]
    ]
