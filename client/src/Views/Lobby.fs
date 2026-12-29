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
        Html.div[
            Attr.className "you"
            Html.text "You are "
            Html.div [
                Attr.className "idCard"
                Html.text playerId
            ]
        ]

        Html.section [
            Attr.className "roomDisplay"
            // Players
            Bind.el(
                room.Players,
                (Seq.map (fun player ->
                    if player = playerId then
                        Html.div [
                            Attr.className "myPlayerCard"
                            Html.text player
                        ]
                    else
                        Html.div [
                            Attr.className "playerCard"
                            Html.text player
                        ]
                    )
                >> Html.main)
            )
            // Start game
            if room.IsManager then
                Html.hr []
                Html.button [
                    text "Start game"
                    onClick startGame []
                ]
        ]
    ]
