open SignalR

let connection =
    HubConnectionBuilder()
        .withUrl("http://localhost:5000/hub")
        .build()

connection.start()
    .``then``(fun () -> printfn "Connected")
    .catch(fun e -> printfn "Failed: %A" e)
|> ignore
