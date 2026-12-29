module Views.Game.ReadingAnswers

open Shared
open Hubs
open Sutil
open Sutil.CoreElements

let view
    playerId
    (plateau: Plateau)
    (gameServer: GameServer)
    =
    fragment [
        Html.h1 "Choose the best answer!"

        // Display the card to fill
        Html.divc "card-to-fill" [
            plateau.CardToFill.Parts
            |> Array.map (function
                | Some t -> text t
                | None -> text "_____"
            )
            |> Html.p
        ]

        // Display answers
        // answers.Values
        // |> Seq.map (_.Text >> Html.listItem)
        // |> Html.unorderedList
    ]
