module Hubs

open System.Collections.Generic
open Fable.Core
open SignalR
open Thoth.Json
open FsToolkit.ErrorHandling

module Serialization =
    let inline private hashSetEncoder<'a> : Encoder<HashSet<'a>> =
        (fun (hashSet: HashSet<'a>) ->
            hashSet
            |> Seq.map (Encode.Auto.generateEncoder<'a> ())
            |> Encode.seq
        )
    let inline private hashSetDecoder<'a> : Decoder<HashSet<'a>> =
        Decode.array (Decode.Auto.generateDecoder<'a> ()) |> Decode.map HashSet

    let inline private stackEncoder<'a> : Encoder<Stack<'a>> =
        (fun (stack: Stack<'a>) ->
            stack
            |> Seq.map (Encode.Auto.generateEncoder<'a> ())
            |> Encode.seq
        )
    let inline private stackDecoder<'a> : Decoder<Stack<'a>> =
        Decode.array (Decode.Auto.generateDecoder<'a> ()) |> Decode.map Stack

    let inline private dictionaryEncoder<'a, 'b> : Encoder<Dictionary<'a, 'b>> =
        (fun (dict: Dictionary<'a, 'b>) ->
            dict
            |> Seq.map ((fun kv -> kv.Key, kv.Value) >> Encode.Auto.generateEncoder<'a * 'b> ())
            |> Encode.seq
        )
    let inline private dictionaryDecoder<'a, 'b when 'a: equality> : Decoder<Dictionary<'a, 'b>> =
        Decode.array (Decode.Auto.generateDecoder<'a * 'b> ())
        |> Decode.map (Seq.map KeyValuePair >> Dictionary<'a, 'b>)

    let extra =
        Extra.empty
        |> Extra.withCustom hashSetEncoder<string> hashSetDecoder<string>
        |> Extra.withCustom stackEncoder<AnswerCard> stackDecoder<AnswerCard>
        |> Extra.withCustom stackEncoder<CardToFill> stackDecoder<CardToFill>
        |> Extra.withCustom dictionaryEncoder<string, int> dictionaryDecoder<string, int>
        |> Extra.withCustom dictionaryEncoder<string, AnswerCard> dictionaryDecoder<string, AnswerCard>
        |> Extra.withCustom dictionaryEncoder<string, AnswerCard list> dictionaryDecoder<string, AnswerCard list>


module private Message =
    let private decoder = Decode.Auto.generateDecoderCached<Message> (extra = Serialization.extra)
    let decode str : Result<Message, _> =
        Decode.fromString decoder str

module private SharedRoom =
    let private decoder =
        Decode.Auto.generateDecoderCached<Room> (extra = Serialization.extra)

    let decode str : Room option =
        str
        |> Decode.fromString decoder
        |> Result.toOption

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

    static member fromServerRoom playerId gameServer (room: Shared.Room) =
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
            .withUrl("http://localhost:5000/hub")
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
            |> Option.bind SharedRoom.decode
            |> Option.map (Room.fromServerRoom playerId this)
        )

    member this.RejoinRoom() : JS.Promise<Room option> =
        connection.invoke "RejoinRoom"
        |> unbox<JS.Promise<string option>>
        |> Promise.map (fun roomStrOpt ->
            roomStrOpt
            |> Option.bind SharedRoom.decode
            |> Option.map (Room.fromServerRoom playerId this)
        )

    member this.StartGame() : JS.Promise<bool> = connection.invoke "StartGame" |> unbox
