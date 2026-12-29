module Views.Game.ChoosingAnswers

open System.Collections.Generic
open Shared
open Hubs
open Sutil
open Sutil.CoreElements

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
    let selectedSlot = Store.make 0

    let selectSlot idx _ =
        selectedSlot
        |> Store.modify (fun _ -> idx)

    let htmlFullAnswer (cardToFill: CardToFill) (selectedCards: AnswerCard option array) =
        cardToFill.Parts
        |> Array.fold (fun (answerIdx, html) part ->
            match part with
            | Some t ->
                answerIdx, Html.text t :: html

            | None ->
                let idx = answerIdx

                let currentCard =
                    selectedCards
                    |> Array.tryItem idx
                    |> Option.bind id

                let buttonText =
                    currentCard
                    |> Option.map (fun card -> card.Text)
                    |> Option.defaultValue "_____"

                answerIdx + 1,
                Bind.el (
                    selectedSlot,
                    fun selected ->
                        Html.button [
                            Attr.className (
                                if selected = idx then
                                    "answerButtonSelected"
                                else
                                    "answerButton"
                            )
                            text buttonText
                            onClick (selectSlot idx) [ PreventDefault ]
                        ]
                ) :: html
        ) (0, [])
        |> snd
        |> List.rev
        |> Html.divc "answer"

    let selectCard card _ =
        if holeCount > 0 then
            let idx = selectedSlot.Value

            selectedCards
            |> Store.modify (fun cards ->
                let updated = Array.copy cards
                updated[idx] <- Some card
                updated
            )

            // Searches next available slot
            let nextEmpty =
                selectedCards.Value
                |> Array.tryFindIndex Option.isNone
                |> Option.defaultValue ((idx + 1) % holeCount)

            selectedSlot
            |> Store.modify (fun _ -> nextEmpty)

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
        disposeOnUnmount [ selectedCards; selectedSlot ]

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

            Bind.el (selectedCards, htmlFullAnswer cardToFill)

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
                        ]))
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
