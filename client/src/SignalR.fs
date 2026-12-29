module SignalR

open System
open Fable.Core
open Fable.Core.JS

[<Import("HubConnection", "@microsoft/signalr")>]
type HubConnection() =
    member _.start: unit -> Promise<unit> = jsNative
    member _.on (_methodName: string) (_cb: _ -> unit) : unit = jsNative
    member _.onclose (_cb: string -> unit) : unit = jsNative
    member _.invoke (_methodName: string) : Promise<obj> = jsNative

    [<EmitMethod "invoke">]
    member _.invokeWithArgs(_methodName: string, [<ParamArray>] _args: _ array) : Promise<obj> = jsNative

[<Import("HubConnectionBuilder", "@microsoft/signalr")>]
type HubConnectionBuilder() =
    member _.withUrl (_url: string) : HubConnectionBuilder = jsNative
    member _.build() : HubConnection = jsNative
