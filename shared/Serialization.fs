[<AutoOpen>]
module Shared.Serialization

open System.Collections.Generic
open Thoth.Json.Core
open Thoth.Json.Core.Auto

module private Codec =
    let inline generateCodecCached<'a> () =
        Codec.create
            (Encode.Auto.generateEncoderCached<'a> ())
            (Decode.Auto.generateDecoderCached<'a> ())

module private Extra =
    let inline withCodec codec extra = extra |> Extra.withCustom codec.Encoder codec.Decoder

let inline private hashSetCodec<'a> =
    Codec.generateCodecCached<'a> ()
    |> Codec.seq
    |> Codec.map HashSet (fun h -> h)

let inline private stackCodec<'a> =
    Codec.generateCodecCached<'a> ()
    |> Codec.seq
    |> Codec.map Stack (fun s -> s)

let inline private dictionaryCodec<'a, 'b when 'a: equality> =
    Codec.tuple2
        (Codec.generateCodecCached<'a> ())
        (Codec.generateCodecCached<'b> ())
    |> Codec.seq
    |> Codec.map
           (Seq.map KeyValuePair >> Dictionary)
           (Seq.map (fun kv -> kv.Key, kv.Value))

let private plateauCodec =
    objectCodec {
        let! questionMaster = Codec.field "questionMaster" _.QuestionMaster Codec.string
        and! points = Codec.field "points" _.Points dictionaryCodec
        and! cards = Codec.field "cards" _.Cards dictionaryCodec
        and! answerStack = Codec.field "answerCardsStack" _.AnswerCardsStack stackCodec
        and! cardsToFillStack = Codec.field "cardsToFillStack" _.CardsToFillStack stackCodec

        return
            { QuestionMaster = questionMaster
              Points = points
              Cards = cards
              AnswerCardsStack = answerStack
              CardsToFillStack = cardsToFillStack }
    }

let extra =
    Extra.empty
    |> Extra.withCodec hashSetCodec<string>
    |> Extra.withCodec stackCodec<AnswerCard>
    |> Extra.withCodec stackCodec<CardToFill>
    |> Extra.withCodec plateauCodec
    |> Extra.withCodec dictionaryCodec<string, AnswerCard array>

type Message with
    static member encoder = Encode.Auto.generateEncoderCached<Message> (extra = extra)
    static member decoder = Decode.Auto.generateDecoderCached<Message> (extra = extra)

type Room with
    static member encoder = Encode.Auto.generateEncoderCached<Room> (extra = extra)
    static member decoder = Decode.Auto.generateDecoderCached<Room> (extra = extra)
