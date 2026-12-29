[<AutoOpen>]
module Shared.Types

open System.Collections.Generic

type CardToFill =
    { Parts: string option array }

type AnswerCard =
    { Text: string }

type Plateau =
    { QuestionMaster: string
      Points: Dictionary<string, int>
      Cards: Dictionary<string, AnswerCard list>
      AnswerCardsStack: Stack<AnswerCard>
      CardsToFillStack: Stack<CardToFill> }

type RoomState =
    | BeforeGame
    | ChoosingAnswers of Plateau * CardToFill * Dictionary<string, AnswerCard array> // Each player have to choose cards to fill the blanks
    | ReadingAnswers of Plateau * CardToFill * Dictionary<string, AnswerCard array> // The Question Master has to read the answers and choose the best one

type Room =
    { Code: string
      Manager: string
      Players: HashSet<string>
      mutable State: RoomState }

type Message =
    | NewPlayerConnected of string
    | RoomStateChanged of RoomState
