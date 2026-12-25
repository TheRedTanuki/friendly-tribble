module SignalR

open Fable.Core
open Fable.Core.JS

[<Import("HubConnection", "@microsoft/signalr")>]
type HubConnection() =
    member _.start: unit -> Promise<unit> = jsNative

[<Import("HubConnectionBuilder", "@microsoft/signalr")>]
type HubConnectionBuilder() =
    member _.withUrl: string -> HubConnectionBuilder = jsNative
    member _.build: unit -> HubConnection = jsNative
