namespace Server.Hubs

open System
open System.Collections.Generic
open System.Threading.Tasks
open FsToolkit.ErrorHandling
open Microsoft.AspNetCore.SignalR
open Shared
open Thoth.Json.System.Text.Json

module private Message =
    let encode = Message.encoder >> Encode.toString 4

module private Room =
    let encode = Room.encoder >> Encode.toString 4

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

    member this.JoinRoom(code: string) : string option =
        let playerId = playerStore.PlayerId[this.Context.ConnectionId]

        roomStore.TryGetValue code
        |> Option.ofPair
        |> Option.filter _.State.IsBeforeGame
        |> Option.filter _.Players.Add(playerId) // Add player to the room
        |> Option.teeSome (fun room -> // Notify room
            playerId
            |> Message.NewPlayerConnected
            |> this.NotifyRoom room.Code
        )
        |> Option.map Room.encode

    member this.RejoinRoom() : string option =
        let playerId = playerStore.PlayerId[this.Context.ConnectionId]

        roomStore.Values
        |> Seq.tryFind _.Players.Contains(playerId)
        |> Option.map Room.encode

    member this.StartGame() =
        let playerId = playerStore.PlayerId[this.Context.ConnectionId]

        roomStore.Values |> Seq.exists (fun room ->
            if room.Manager <> playerId then false else
            if not room.State.IsBeforeGame then false else

            let answerCards =
                Seq.init 100 (fun i -> { Text = string i })
                |> Seq.randomShuffle
                |> Stack

            let cardsToFill =
                Seq.init 100 (fun _ -> { Parts = [| Some "I prefer "; None; Some " over "; None |] })
                |> Seq.randomShuffle
                |> Stack

            let pickCards count =
                let rec aux c acc =
                    if c <= 0 then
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
                  QuestionMaster = playerId
                  AnswerCardsStack = answerCards
                  CardsToFillStack = cardsToFill }

            room.State <- RoomState.ChoosingAnswers (plateau, cardsToFill.Pop(), Dictionary())

            room.State
            |> Message.RoomStateChanged
            |> this.NotifyRoom room.Code
            true
        )

    member this.SelectAnswer(cards: AnswerCard array) =
        let playerId = playerStore.PlayerId[this.Context.ConnectionId]

        option {
            let! room =
                roomStore.Values
                |> Seq.tryFind _.Players.Contains(playerId)

            let! plateau, cardToFill, chosenCards =
                match room.State with
                | RoomState.ChoosingAnswers (plateau, cardToFill, chosenCards) ->
                    Some (plateau, cardToFill, chosenCards)
                | _ -> None

            chosenCards.Remove playerId |> ignore // Allow the user to change answer
            chosenCards.Add(playerId, cards)

            if chosenCards.Count = room.Players.Count - 1 then // If everyone answered
                let newState =
                    (plateau, cardToFill, chosenCards)
                    |> RoomState.ReadingAnswers

                room.State <- newState

                newState
                |> Message.RoomStateChanged
                |> this.NotifyRoom room.Code
            else
                (plateau, cardToFill, chosenCards)
                |> RoomState.ChoosingAnswers
                |> Message.RoomStateChanged
                |> this.SendMessage room.Manager
        }
        |> Option.isSome
