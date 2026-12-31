module Views.Lobby

open Browser
open Hubs
open Sutil
open Sutil.CoreElements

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
                Html.text (
                    room.Players.Value
                    |> Map.tryFind playerId
                    |> Option.defaultValue "You are not in the room. Impostor."
                )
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

                    text name
                    onClick (fun _ ->
                        if not room.IsManager || player = playerId then () else
                        if window.confirm($"Êtes-vous sûr de vouloir éjecter {name} ?") then
                            gameServer.KickPlayer(player)
                            |> Promise.start
                    ) []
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
