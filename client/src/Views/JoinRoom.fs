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

        Html.h1 "LOOKING FOR A ROOM"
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
                onClick
                    (fun _ ->
                        gameServer.CreateRoom()
                        |> Promise.iter enteredRoom
                    )
                    []
            ]
        ]
    ]
