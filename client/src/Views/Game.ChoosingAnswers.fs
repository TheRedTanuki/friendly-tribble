module Views.Game.ChoosingAnswers

open System.Collections.Generic
open Shared
open Hubs
open Sutil
open Sutil.CoreElements

let fullAnswer (cardToFill: CardToFill) (selectedCards: AnswerCard option array) =
    cardToFill.Parts
    |> Array.fold
        (fun (answerIdx, html) part ->
            match part with
            | Some text ->
                answerIdx, Html.text text::html

            | None ->
                let newElement =
                    selectedCards
                    |> Array.tryItem answerIdx
                    |> Option.bind id
                    |> function
                        | Some card -> Html.u card.Text
                        | None -> Html.text "_____"

                answerIdx+1, newElement::html
        )
        (0, [])
    |> snd
    |> List.rev
    |> Html.p

let view
    playerId
    (plateau: Plateau)
    (cardToFill: CardToFill)
    (chosenCards: Dictionary<string, AnswerCard array>)
    (room: Room)
    (gameServer: GameServer)
    =
    let holeCount =
        cardToFill.Parts
        |> Array.filter Option.isNone
        |> Array.length

    // Card selection management
    let selectedCards = Store.make (Array.create holeCount None)
    let mutable i = 0
    let selectCard card _ =
        let idx =
            selectedCards.Value
            |> Array.tryFindIndex Option.isNone
            |> Option.defaultWith (fun () ->
                let idx = i
                i <- (i+1) % holeCount
                idx
            )

        selectedCards.Value[idx] <- Some card

        Store.modify Array.copy selectedCards // Copy array otherwise it does not update

    let validateAnswer _ =
        let rec getAnswers i acc =
            match Array.tryItem i selectedCards.Value with
            | None -> acc |> List.rev |> List.toArray |> Some
            | Some None -> None
            | Some (Some answer) -> getAnswers (i+1) (answer::acc)

        match getAnswers 0 [] with
        | None -> Promise.lift false // Not all holes have been filled
        | Some answers -> gameServer.SelectAnswer answers
        |> ignore

    fragment [
        disposeOnUnmount [ selectedCards ]

        if playerId = plateau.QuestionMaster then
            Html.h1 "You are the question master!"

            // Display the card to fill
            Html.divc "card-to-fill" [
                cardToFill.Parts
                |> Array.map (function
                    | Some t -> text t
                    | None -> text "_____"
                )
                |> Html.p
            ]

            // Display the player states
            Html.section [
                room.Players.Value
                |> List.map (fun player ->
                    Html.div [
                        Attr.className "playerReadyCard"
                        Html.div [
                            Attr.className "playerCard"
                            text player
                        ]
                        if chosenCards.ContainsKey player then
                            text "Chose"
                        else
                            text "Not ready"
                    ]
                )
                |> Html.main
            ]
        else
            Html.h1 "Fill the blanks!"

            Bind.el (selectedCards, fullAnswer cardToFill)
            |> List.singleton
            |> Html.divc "card-to-fill"

            Html.div [
                Attr.className "handContainer"
                Html.div [
                    Attr.className "hand"
                    yield! (plateau.Cards[playerId]
                    |> List.map (fun card ->
                        Html.button [
                            Attr.className "card"
                            text card.Text
                            onClick (selectCard card) [ PreventDefault ]
                        ]
                        |> Html.listItem))
                ]
            ]
            Html.section [
                Html.div [
                    Html.hr []
                    Html.button [
                        text "Validate answer"
                        onClick validateAnswer []
                    ]
                ]
                |> Bind.visibility
                    (selectedCards |> Store.map (fun selectedCards ->
                        selectedCards
                        |> Array.contains None
                        |> not
                    ))
            ]        
    ]
