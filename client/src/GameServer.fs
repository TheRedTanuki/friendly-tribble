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
        players: string array,
        state: RoomState,
        gameServer: GameServer
    )
    =
    let players =
        players
        |> List.ofArray
        |> Sutil.Store.make

    let state = Sutil.Store.make state

    do
        gameServer.MessageReceived.Add (function
            | Message.NewPlayerConnected name ->
                name::players.Value
                |> Sutil.Store.set players
            | Message.RoomStateChanged newState ->
                newState
                |> Sutil.Store.set state
        )

    member this.Code = code
    member this.IsManager = isManager
    member this.Players = players
    member this.State = state

    static member fromServerRoom playerId gameServer (room: Types.Room) =
        Room(
            room.Code,
            room.Manager = playerId,
            room.Players |> Seq.toArray,
            room.State,
            gameServer
        )


and GameServer(playerId: string) =
    let connection =
        HubConnectionBuilder()
            .withUrl("http://127.0.0.1:5000/hub")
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
            connection.invokeWithArgs "Register" playerId
            |> unbox<JS.Promise<bool>>
        )

    member this.CreateRoom() : JS.Promise<Room> =
        connection.invoke "CreateRoom"
        |> unbox<JS.Promise<string>>
        |> Promise.map (fun code ->
            Room(
                code,
                true,
                [| playerId |],
                RoomState.BeforeGame,
                this
            )
        )

    member this.JoinRoom(code: string) : JS.Promise<Room option> =
        connection.invokeWithArgs "JoinRoom" code
        |> unbox<JS.Promise<string option>>
        |> Promise.map (fun roomStrOpt ->
            roomStrOpt
            |> Option.bind Room.decode
            |> Option.map (Room.fromServerRoom playerId this)
        )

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
        connection.invokeWithArgs "SelectAnswer" cards |> unbox

    member this.ElectBestAnswer(playerId: string) : JS.Promise<bool> =
        connection.invokeWithArgs "ElectBestAnswer" playerId |> unbox
