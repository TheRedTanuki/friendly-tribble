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
        |> Promise.start

    fragment [
        Html.article [
            Html.h1 [ text "ROOM CODE" ]
            Html.button [
                Attr.className "code"
                text $"{room.Code}"
                onClick copyRoomCode []
            ]
        ]
        // Player ID
        Html.div [
            Attr.className "you"
            Html.text "You are "
            Html.div [
                Attr.className "idCard"
                Html.text (room.Players.Value |> Map.find playerId)
            ]
        ]

        Html.section [
            Attr.className "roomDisplay"

            // Players
            Bind.each(room.Players |> Store.map Map.toList, (fun (player, name) ->
                Html.div [
                    Attr.className (
                        if player = playerId then
                            "playerCard mine"
                        else
                            "playerCard"
                    )
                    Html.text name
                ]
            ))
            |> List.singleton
            |> Html.main

            // Start game
            if room.IsManager then
                Html.hr []
                Html.button [
                    Attr.className "start"
                    text "Start game"
                    onClick startGame []
                ]
        ]
    ]
