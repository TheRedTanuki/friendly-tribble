module Views.Room

open Shared
open Hubs
open Sutil

let view playerId gameServer (room: Room) =
    Bind.el(room.State, function
        | RoomState.BeforeGame -> Lobby.view playerId room gameServer

        | RoomState.ChoosingAnswers plateau ->
            Game.ChoosingAnswers.view playerId plateau room gameServer

        | RoomState.ReadingAnswers plateau ->
            Game.ReadingAnswers.view playerId plateau gameServer
    )
