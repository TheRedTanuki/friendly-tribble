module Views.Game.Ranking

open Shared
open Hubs
open Sutil
open Sutil.CoreElements

let view
    playerId
    (plateau: Plateau)
    (room: Room)
    (gameServer: GameServer)
    isFinalRanking
    =

    let rankingEnd _ =
        gameServer.RankingEnd()
        |> Promise.start

    fragment [
        Html.h1 "Ranking"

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
            Attr.className "rankingPanel"

            room.Players.Value
            |> Map.toSeq
            |> Seq.sortByDescending (fun (player, name) -> Map.find player plateau.Points)
            |> Seq.mapi (fun i (player, name) ->
                Html.div [
                    Attr.className "rankCard"
                    Html.div [
                        if player = plateau.QuestionMaster then Attr.className "winner"
                        else Attr.className "notWinner"
                    ]
                    Html.div [
                        Attr.className "rankPlayerCard"
                        if player = playerId then Attr.className "mine"
                        Attr.className ("rank"+(string i))
                        Html.label [ text name ]
                    ]
                    Html.div [
                        if player = playerId then Attr.className "mine"
                        Attr.className "pointsRank"
                        text (plateau.Points
                            |> Map.find player
                            |> string
                        )
                    ]
                ]
            )
            |> Html.divc "rankingContainer"


            if playerId = plateau.QuestionMaster && not isFinalRanking then
                Html.hr []
                Html.button [
                    Html.text "Next round"
                    onClick (rankingEnd) []
                ]
        ]
    ]