module Views.Room

open Shared
open Hubs
open Sutil

let view playerId gameServer (room: Room) =
    Bind.el(room.State, function
        | RoomState.BeforeGame -> Lobby.view playerId room gameServer

        | RoomState.ChoosingAnswers (plateau, cardToFill, choseCards) ->
            Game.ChoosingAnswers.view playerId plateau cardToFill choseCards room gameServer

        | RoomState.ReadingAnswers (plateau, cardToFill, answers) ->
            Game.ReadingAnswers.view playerId plateau cardToFill answers gameServer
    )
