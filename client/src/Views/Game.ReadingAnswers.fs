module Views.Game.ReadingAnswers

open System.Text
open Shared
open Hubs
open Sutil
open Sutil.CoreElements

let answerView (cardToFill: CardToFill) (answer: AnswerCard array) =
    cardToFill.Parts |> Array.fold
        (fun (answerIdx, sb: StringBuilder) part ->
            match part, Array.tryItem answerIdx answer with
            | Some text, _ -> answerIdx, sb.Append text
            | None, Some answer -> answerIdx+1, sb.Append answer.Text
            | None, None -> answerIdx, sb.Append "____"
        )
        (0, StringBuilder())
    |> snd
    |> _.ToString()
    |> Html.text

let view
    playerId
    (plateau: Plateau)
    (gameServer: GameServer)
    =
    let answerClicked player _ =
        player
        |> gameServer.ElectBestAnswer
        |> Promise.start

    if plateau.QuestionMaster <> playerId then
        Html.h1 "Listen to the question master..."
    else

    fragment [
        Html.h1 "Choose the best answer!"

        // Display answers
        plateau.Answers
        |> Map.toSeq
        |> Seq.map (fun (player, answer) ->
            Html.a [
                answerView plateau.CardToFill answer

                Attr.href "#"
                onClick (answerClicked player) [PreventDefault]
            ]
            |> Html.listItem
        )
        |> Html.unorderedList
    ]
