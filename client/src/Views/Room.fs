module Views.Room

open Shared
open Hubs
open Sutil
open Sutil.CoreElements

let view playerId gameServer (room: Room) =
    let points =
        room.State |> Store.mapDistinct (function
            | RoomState.BeforeGame -> None
            | RoomState.ChoosingAnswers plateau
            | RoomState.ReadingAnswers plateau
            | RoomState.Ranking plateau
            | RoomState.FinalRanking plateau ->
                plateau.Points
                |> Map.tryFind playerId
                |> Option.defaultValue -67
                |> Some
        )

    fragment [
        // Points
        Bind.el(points, function
            | None -> Html.none
            | Some points ->
                Html.div [
                    Attr.className "points"
                    Attr.style [
                        Css.positionAbsolute
                        Css.top 10
                        Css.left 10
                    ]

                    points
                    |> sprintf "You have %i points"
                    |> text
                ]
        )

        // Main view
        Bind.el(room.State, function
            | RoomState.BeforeGame -> Lobby.view playerId room gameServer

            | RoomState.ChoosingAnswers plateau ->
                Game.ChoosingAnswers.view playerId plateau room gameServer

            | RoomState.ReadingAnswers plateau ->
                Game.ReadingAnswers.view playerId plateau gameServer
            | RoomState.Ranking plateau ->
                Game.Ranking.view playerId plateau room gameServer false
            | RoomState.FinalRanking plateau ->
                Game.Ranking.view playerId plateau room gameServer true
        )

        SoundBox.view
    ]
