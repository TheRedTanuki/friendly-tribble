namespace Types

[<RequireQualifiedAccess>]
type State =
    | LookingForARoom
    | InRoom of room: Hubs.Room
