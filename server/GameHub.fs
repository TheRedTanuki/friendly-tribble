namespace Server.Hubs

open System
open System.Collections.Generic
open System.Threading.Tasks
open FsToolkit.ErrorHandling
open Microsoft.AspNetCore.SignalR
open Thoth.Json.Net

// --- Shared ---
type Room =
    { Code: string
      Players: HashSet<string> }

type Message =
    | NewPlayerConnected of string

    static member private encoder = Encode.Auto.generateEncoderCached ()
    static member encode msg =
        msg
        |> Message.encoder
        |> Encode.toString 4
// --- Shared ---


module Code =
    let private characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray()
    let create () = String.Join("", Random().GetItems(characters, 4))

type RoomStore = Dictionary<string, Room>
type PlayerStore =
    { ConnectionId: Dictionary<string, string>
      PlayerId: Dictionary<string, string> }

    static member create () =
        { ConnectionId = Dictionary()
          PlayerId = Dictionary() }

    member this.AddPlayer(connectionId, playerId) =
        if this.PlayerId.ContainsKey connectionId ||
           this.ConnectionId.ContainsKey playerId then
            false
        else
            this.PlayerId.Add(connectionId, playerId)
            this.ConnectionId.Add(playerId, connectionId)
            true

    member this.RemoveUser(connectionId) =
        match this.PlayerId.TryGetValue connectionId with
        | false, _ -> ()
        | true, playerId ->
            this.PlayerId.Remove connectionId |> ignore
            this.ConnectionId.Remove playerId |> ignore


type GameHub(roomStore: RoomStore, playerStore: PlayerStore) =
    inherit Hub()

    member private this.SendMessage playerId message =
        playerId
        |> playerStore.ConnectionId.TryGetValue
        |> ValueOption.ofPair
        |> ValueOption.iter (fun connId ->
            this.Clients
                .Client(connId)
                .SendAsync("ReceiveMessage", Message.encode message)
            |> ignore
        )

    member private this.NotifyRoom roomId (message: Message) =
        roomStore[roomId].Players
        |> Seq.iter (fun playerId -> this.SendMessage playerId message)

    override this.OnDisconnectedAsync _ =
        playerStore.RemoveUser(this.Context.ConnectionId)
        Task.CompletedTask

    member this.Register(playerId: string) =
        playerStore.AddPlayer(
            this.Context.ConnectionId,
            playerId
        )

    member this.CreateRoom() =
        let playerId = playerStore.PlayerId[this.Context.ConnectionId]
        let code = Code.create ()
        let room =
            { Code = code
              Players = HashSet<_>() }

        room.Players.Add playerId |> ignore
        roomStore.Add(code, room)
        code

    member this.JoinRoom(code: string) =
        let playerId = playerStore.PlayerId[this.Context.ConnectionId]

        match roomStore.TryGetValue code with
        | false, _ -> false
        | true, room ->
            // Add player to the room
            if not <| room.Players.Add playerId then
                false
            else

            // Notify room
            playerId
            |> Message.NewPlayerConnected
            |> this.NotifyRoom room.Code

            true

    member this.RejoinRoom() =
        let playerId = playerStore.PlayerId[this.Context.ConnectionId]

        roomStore.Values
        |> Seq.tryFind _.Players.Contains(playerId)
        |> Option.map _.Code

    member this.GetPlayers(code: string) =
        match roomStore.TryGetValue code with
        | false, _ -> None
        | true, room -> room.Players |> Seq.toArray |> Some
