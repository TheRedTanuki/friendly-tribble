module Views.SoundBox

open Browser.Dom
open Browser.Types
open Sutil
open Sutil.CoreElements

let view =
    let menuOpen = Store.make false

    let makeAudio path =
        let audio = document.createElement "audio" :?> HTMLAudioElement
        audio.src <- path
        audio

    let pluhSound = makeAudio "/pluh.mp3"
    let metalPipeSound = makeAudio "/metal-pipe.mp3"
    let rahSound = makeAudio "/rah-raah.mp3"

    let toggleMenu _ =
        menuOpen
        |> Store.modify not

    fragment [
        disposeOnUnmount [ menuOpen ]
        Bind.el (
            menuOpen,
            fun opened ->
                Html.div [
                    Attr.className "soundbox"
                    if opened then
                        Html.div [
                            Attr.className "soundboxMenu"
                            Html.button [
                                Attr.className "soundbuzzer"
                                Html.img [
                                    Attr.src "/pluh.png"
                                    Attr.style [
                                        Css.width 30
                                        Css.height 30
                                    ]
                                ]
                                onClick (fun _ ->
                                    pluhSound.currentTime <- 0.15
                                    pluhSound.play()
                                ) []
                            ]
                            Html.hr [
                                Attr.className "soundboxSeparation"
                            ]
                            Html.button [
                                Attr.className "soundbuzzer sound2"
                                Html.img [
                                    Attr.src "/metal-pipe.png"
                                ]
                                onClick (fun _ ->
                                    metalPipeSound.currentTime <- 0.1
                                    metalPipeSound.play()
                                ) []
                            ]
                            Html.hr [
                                Attr.className "soundboxSeparation"
                            ]
                            Html.button [
                                Attr.className "soundbuzzer sound3"
                                Html.img [
                                    Attr.src "/arthu.jpg"
                                ]
                                onClick (fun _ ->
                                    rahSound.currentTime <- 0.55
                                    rahSound.play()
                                ) []
                            ]
                        ]

                    Html.button [
                        Attr.className "soundboxToggle"
                        Html.div [
                            Attr.className (
                                if opened then "soundboxIconClose"
                                else "soundboxIconOpen"
                            )
                        ]
                        onClick toggleMenu []
                    ]
                ]
        )
    ]
