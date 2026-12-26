module Hubs

open Fable.Core
open SignalR
open Thoth.Json

type Message with
    static member private decoder = Decode.Auto.generateDecoderCached ()
    static member decode msg = Decode.fromString Message.decoder msg

type Room(code: string, isManager: bool, gameServer: GameServer) =
    let players = Sutil.Store.make []

    do
        gameServer.MessageReceived.Add (function
            | Message.NewPlayerConnected name ->
                name::players.Value
                |> Sutil.Store.set players
            | _ -> ()
        )

        gameServer.GetPlayers(code) |> Promise.map (function
            | None -> JS.console.error "Failed to get room players"
            | Some p ->
                p
                |> Array.fold (fun l p -> p::l) players.Value
                |> Sutil.Store.set players
        ) |> ignore

    member this.Code = code
    member this.IsManager = isManager
    member this.Players = players


and GameServer() =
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
        |> Promise.map (fun code -> Room(code, true, this))

    member this.JoinRoom(code: string) : JS.Promise<Room option> =
        connection.invokeWithArgs "JoinRoom" code
        |> unbox<JS.Promise<bool>>
        |> Promise.map (function
            | false -> None
            | true -> Some <| Room(code, false, this)
        )

    member this.RejoinRoom() : JS.Promise<Room option> =
        promise {
            let! codeOpt =
                connection.invoke "RejoinRoom"
                |> unbox<JS.Promise<string option>>

            match codeOpt with
            | None -> return None
            | Some code ->
                let! isManager = this.IsManager(code)
                return Some (Room(code, isManager, this))
        }

    member this.GetPlayers(code: string) : JS.Promise<string array option> =
        connection.invokeWithArgs "GetPlayers" code
        |> unbox

    member this.IsManager(code: string) : JS.Promise<bool> =
        connection.invokeWithArgs "IsManager" code
        |> unbox

    member this.StartGame() : JS.Promise<bool> = connection.invoke "StartGame" |> unbox
