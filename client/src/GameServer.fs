module Hubs

open Fable.Core
open FsToolkit.ErrorHandling
open Thoth.Json.JavaScript

open SignalR
open Shared

module private Message =
    let decode = Decode.fromString Message.decoder

module private Room =
    let decode =
        Decode.fromString Room.decoder
        >> Result.toOption

type Room(
        code: string,
        isManager: bool,
        players: Map<string, string>,
        state: RoomState,
        gameServer: GameServer
    )
    =
    let players = Sutil.Store.make players
    let state = Sutil.Store.make state
    let quitEvent = Event<unit>()

    do
        gameServer.MessageReceived.Add (function
            | Message.RoomPlayersChanged newPlayers ->
                newPlayers |> Sutil.Store.set players

            | Message.RoomStateChanged newState ->
                newState |> Sutil.Store.set state

            | Message.Quit -> quitEvent.Trigger()
        )

    member this.Code = code
    member this.IsManager = isManager
    member this.Players = players
    member this.State = state
    member this.JustQuit = quitEvent.Publish

    static member fromServerRoom playerId gameServer (room: Types.Room) =
        Room(
            room.Code,
            room.Manager = playerId,
            room.Players,
            room.State,
            gameServer
        )


and GameServer(playerId: string) =
    let connection =
        HubConnectionBuilder()
            #if DEBUG
            .withUrl("http://localhost:5000/hub")
            #else
            .withUrl("https://albedo0-boire-sorbet.titaye.dev/hub")
            #endif
            .build()

    let messageReceivedEvent = Event<Message>()

    do
        connection.on "ReceiveMessage" (
            Message.decode
            >> Result.iter messageReceivedEvent.Trigger
        )

    member this.MessageReceived: IEvent<Message> = messageReceivedEvent.Publish

    member _.Register(playerId: string) =
        connection.start() |> Promise.bind (fun () ->
            connection.invokeWithArgs("Register", playerId)
            |> unbox<JS.Promise<bool>>
        )

    member this.CreateRoom(name: string) : JS.Promise<Room> =
        connection.invokeWithArgs("CreateRoom", name)
        |> unbox<JS.Promise<string>>
        |> Promise.map (fun code ->
            Room(
                code,
                true,
                Map.empty |> Map.add playerId name,
                RoomState.BeforeGame,
                this
            )
        )

    member this.JoinRoom(code: string, name: string) : JS.Promise<Room option> =
        connection.invokeWithArgs("JoinRoom", code, name)
        |> unbox<JS.Promise<string option>>
        |> Promise.map (fun roomStrOpt ->
            roomStrOpt
            |> Option.bind Room.decode
            |> Option.map (Room.fromServerRoom playerId this)
        )

    member this.QuitRoom() : JS.Promise<unit> = connection.invoke "QuitRoom" |> unbox

    member this.KickPlayer(playerToKick: string) : JS.Promise<unit> =
        connection.invokeWithArgs("KickPlayer", playerToKick) |> unbox

    member this.RejoinRoom() : JS.Promise<Room option> =
        connection.invoke "RejoinRoom"
        |> unbox<JS.Promise<string option>>
        |> Promise.map (fun roomStrOpt ->
            roomStrOpt
            |> Option.bind Room.decode
            |> Option.map (Room.fromServerRoom playerId this)
        )

    member this.StartGame() : JS.Promise<bool> = connection.invoke "StartGame" |> unbox

    member this.SelectAnswer(cards: AnswerCard array) : JS.Promise<bool> =
        connection.invokeWithArgs<AnswerCard array>("SelectAnswer", cards) |> unbox

    member this.ElectBestAnswer(playerId: string) : JS.Promise<bool> =
        connection.invokeWithArgs("ElectBestAnswer", playerId) |> unbox

    member this.RankingEnd() : JS.Promise<unit> =
        connection.invoke "RankingEnd" |> unbox

    member this.EnforceRoundEnd() : JS.Promise<unit> =
        connection.invoke "EnforceRoundEnd" |> unbox
