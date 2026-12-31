module Views.JoinRoom

open Hubs
open Sutil
open Sutil.CoreElements

let view enteredRoom (gameServer: GameServer) =
    let roomCode = Store.make ""
    let name = Store.make ""

    // Stress / Make invalid field more visible
    let stressName = Store.make false
    let stressRoomCode = Store.make false

    // Unstress when field value changed
    roomCode
    |> Store.iter (fun _ -> false |> Store.set stressRoomCode)
    |> ignore
    name
    |> Store.iter (fun _ -> false |> Store.set stressName)
    |> ignore

    // Event handlers
    let isNameValid () =
        if name.Value.Length < 3 then
            true |> Store.set stressName
            false
        else
            true

    let onSubmitJoin _ =
        if isNameValid () then
            let roomCode = roomCode.Value.Trim().ToUpperInvariant()

            (roomCode, name.Value)
            |> gameServer.JoinRoom
            |> Promise.iter (function
                | Some room -> enteredRoom room
                | None -> true |> Store.set stressRoomCode
            )

    let onCreate _ =
        if isNameValid () then
            name.Value
            |> gameServer.CreateRoom
            |> Promise.iter enteredRoom

    // View
    Html.form [
        disposeOnUnmount [ roomCode; name; stressRoomCode; stressName ]
        on "submit" onSubmitJoin [ PreventDefault ]
        Attr.className "roomSelection"

        Html.h1 "LOOKING FOR A ROOM"

        Html.input [
            Attr.typeText
            Attr.placeholder "NAME"
            Bind.attr("value", name)
            Bind.toggleClass (stressName, "stressed")
        ]

        Html.section [
            Attr.className "roomSelector"
            Html.article [
                Attr.className "joinRoom"
                Html.input [
                    Attr.typeText
                    Attr.placeholder "ROOM CODE"
                    Attr.maxLength 4
                    Bind.attr("value", roomCode)
                    Bind.toggleClass (stressRoomCode, "stressed")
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
