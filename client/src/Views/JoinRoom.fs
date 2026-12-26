module Views.JoinRoom

open Hubs
open Sutil
open Sutil.CoreElements

let view enteredRoom (gameServer: GameServer) =
    let roomCode = Store.make ""

    let onSubmit _ =
        roomCode.Value
        |> gameServer.JoinRoom
        |> Promise.iter (function
            | Some room -> enteredRoom room
            | None -> ()
        )

    Html.form [
        disposeOnUnmount [ roomCode ]
        on "submit" onSubmit [ PreventDefault ]

        Html.h1 "Looking for a room"

        Html.section [
            Html.label [ text "Room code:" ]
            Html.input [
                Attr.typeText
                Bind.attr("value", roomCode)
            ]
        ]

        Html.input [
            Attr.typeSubmit
            Attr.value "Join room"
        ]

        Html.button [
            text "Create room"
            onClick
                (fun _ ->
                    gameServer.CreateRoom()
                    |> Promise.iter enteredRoom
                )
                []
        ]
    ]
