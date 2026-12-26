namespace Server.Hubs

open System
open System.Collections.Generic
open System.Threading.Tasks
open FsToolkit.ErrorHandling
open Microsoft.AspNetCore.SignalR
open Thoth.Json.Net

module Message =
    let private encoder = Encode.Auto.generateEncoderCached ()
    let encode msg =
        msg
        |> encoder
        |> Encode.toString 4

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
              Manager = playerId
              Players = HashSet<_>()
              State = RoomState.BeforeGame }

        room.Players.Add playerId |> ignore
        roomStore.Add(code, room)
        code

    member this.JoinRoom(code: string) =
        let playerId = playerStore.PlayerId[this.Context.ConnectionId]

        match roomStore.TryGetValue code with
        | false, _ -> false
        | true, room when not room.State.IsBeforeGame -> false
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

    member this.IsManager(code: string) =
        let playerId = playerStore.PlayerId[this.Context.ConnectionId]

        match roomStore.TryGetValue code with
        | false, _ -> false
        | true, room -> room.Manager = playerId

    member this.StartGame() =
        let playerId = playerStore.PlayerId[this.Context.ConnectionId]

        roomStore.Values |> Seq.exists (fun room ->
            if room.Manager <> playerId then false else
            if not room.State.IsBeforeGame then false else

            let answerCards =
                Seq.init 100 (fun i -> { Text = $"{i} answer" })
                |> Stack

            let cardsToFill =
                Seq.init 100 (fun i -> { Parts = [| None; Some $"{i} answer" |] })
                |> Stack

            let pickCards count =
                let rec aux c acc =
                    if count <= 0 then
                        acc
                    else
                        aux (c-1) (answerCards.Pop()::acc)

                aux count []

            let plateau =
                { Points =
                    room.Players
                    |> Seq.map (fun p -> KeyValuePair(p, 0))
                    |> Dictionary
                  Cards =
                    room.Players
                    |> Seq.map (fun p -> KeyValuePair(p, pickCards 11))
                    |> Dictionary
                  AnswerCardsStack = answerCards
                  CardsToFillStack = cardsToFill }

            room.State <- RoomState.ChoosingAnswers (plateau, cardsToFill.Pop())
            true
        )
