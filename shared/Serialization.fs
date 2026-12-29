[<AutoOpen>]
module Shared.Serialization

open System.Collections.Generic
open Thoth.Json.Core
open Thoth.Json.Core.Auto

module private Codec =
    let inline auto<'a> =
        Codec.create
            (Encode.Auto.generateEncoderCached<'a> ())
            (Decode.Auto.generateDecoderCached<'a> ())

module private Extra =
    let inline withCodec codec extra = extra |> Extra.withCustom codec.Encoder codec.Decoder

let inline private hashSetCodec valueCodec =
    valueCodec
    |> Codec.seq
    |> Codec.map HashSet (fun h -> h)

let inline private stackCodec valueCodec =
    valueCodec
    |> Codec.seq
    |> Codec.map Stack (fun s -> s)

let inline private dictionaryCodec keyCodec valueCodec =
    Codec.tuple2 keyCodec valueCodec
    |> Codec.seq
    |> Codec.map
           (Seq.map KeyValuePair >> Dictionary)
           (Seq.map (fun kv -> kv.Key, kv.Value))

let plateauCodec =
    objectCodec {
        let answerCardCodec = Codec.auto<AnswerCard>
        let cardToFillCodec = Codec.auto<CardToFill>

        let! questionMaster = Codec.field "questionMaster" _.QuestionMaster Codec.string
        and! cardToFill = Codec.field "cardToFill" _.CardToFill cardToFillCodec
        and! answers = Codec.field "answers" _.Answers (Codec.map' Codec.string (Codec.array answerCardCodec))
        and! points = Codec.field "points" _.Points (Codec.map' Codec.string Codec.int)
        and! cards = Codec.field "cards" _.Cards (Codec.map' Codec.string (Codec.list answerCardCodec))
        and! answerStack = Codec.field "answerCardsStack" _.AnswerCardsStack (stackCodec answerCardCodec)
        and! cardsToFillStack = Codec.field "cardsToFillStack" _.CardsToFillStack (stackCodec cardToFillCodec)

        return
            { QuestionMaster = questionMaster
              CardToFill = cardToFill
              Answers = answers
              Points = points
              Cards = cards
              AnswerCardsStack = answerStack
              CardsToFillStack = cardsToFillStack }
    }

let extra =
    Extra.empty
    |> Extra.withCodec (hashSetCodec Codec.string)
    |> Extra.withCodec plateauCodec

type Message with
    static member encoder = Encode.Auto.generateEncoderCached<Message> (extra = extra)
    static member decoder = Decode.Auto.generateDecoderCached<Message> (extra = extra)

type Room with
    static member encoder = Encode.Auto.generateEncoderCached<Room> (extra = extra)
    static member decoder = Decode.Auto.generateDecoderCached<Room> (extra = extra)
