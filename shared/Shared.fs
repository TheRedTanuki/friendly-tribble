[<AutoOpen>]
module Shared.Types

open System.Collections.Generic

type CardToFill =
    { Parts: string option array }

    member this.HoleCount =
        this.Parts
        |> Array.filter Option.isNone
        |> Array.length

type AnswerCard =
    { Text: string }

type Plateau =
    { QuestionMaster: string
      CardToFill: CardToFill
      Answers: Map<string, AnswerCard array>
      Points: Map<string, int>
      Cards: Map<string, AnswerCard list>
      AnswerCardsStack: Stack<AnswerCard>
      CardsToFillStack: Stack<CardToFill> }

type RoomState =
    | BeforeGame
    | ChoosingAnswers of Plateau // Each player have to choose cards to fill the blanks
    | ReadingAnswers of Plateau  // The Question Master has to read the answers and choose the best one
    | Ranking of Plateau // View current ranking
    | FinalRanking of Plateau

type Room =
    { Code: string
      Manager: string
      mutable Players: Map<string, string>
      mutable State: RoomState }

type Message =
    | RoomPlayersChanged of Map<string, string>
    | RoomStateChanged of RoomState
    | Quit
