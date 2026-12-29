module Views.JoinRoom

open Hubs
open Sutil
open Sutil.CoreElements

let view enteredRoom (gameServer: GameServer) =
    let roomCode = Store.make ""
    let name = Store.make ""

    let onSubmitJoin _ =
        (roomCode.Value, name.Value)
        |> gameServer.JoinRoom
        |> Promise.iter (function
            | Some room -> enteredRoom room
            | None -> ()
        )

    let onCreate _ =
        name.Value
        |> gameServer.CreateRoom
        |> Promise.iter enteredRoom

    Html.form [
        disposeOnUnmount [ roomCode ]
        on "submit" onSubmitJoin [ PreventDefault ]

        Html.h1 "LOOKING FOR A ROOM"

        Html.input [
            Attr.typeText
            Attr.placeholder "NAME"
            Bind.attr("value", name)
        ]

        Html.section [
            Attr.className "roomSelector"
            Html.article [
                Attr.className "joinRoom"
                Html.input [
                    Attr.typeText
                    Attr.placeholder "ROOM CODE"
                    Bind.attr("value", roomCode)
                ]
                Html.input [
                    Attr.typeSubmit
                    Attr.value "JOIN"
                ]
            ]

            Html.hr []

            Html.button [
                Attr.className "CreateRoom"
                text "CREATE"
                onClick onCreate []
            ]
        ]
    ]
