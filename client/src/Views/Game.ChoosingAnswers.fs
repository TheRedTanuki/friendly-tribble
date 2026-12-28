module Views.Game.ChoosingAnswers

open Shared
open Hubs
open Sutil
open Sutil.CoreElements

let view
    playerId
    (plateau: Plateau)
    (cardToFill: CardToFill)
    (room: Room)
    (gameServer: GameServer)
    =
    fragment [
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
        else
            Html.h1 "Fill the blanks!"

            plateau.Cards[playerId]
            |> List.map (_.Text >> Html.listItem)
            |> Html.unorderedList
    ]
