module Server.Program

open Microsoft.AspNetCore.Builder
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.DependencyInjection
open Microsoft.Extensions.Hosting

[<EntryPoint>]
let main args =
    let builder = WebApplication.CreateBuilder(args)

    // Add services to the container.
    builder.Services.AddCors(fun options ->
        options.AddPolicy("policy", fun builder ->
            builder
                .SetIsOriginAllowed(fun _ -> true)
                .AllowAnyHeader()
                .WithMethods("GET", "POST", "DELETE")
                .AllowCredentials() |> ignore
        )
    ) |> ignore
    builder.Services.AddSignalR() |> ignore

    // DI
    builder.Services.AddSingleton(Hubs.RoomStore()) |> ignore
    builder.Services.AddSingleton(Hubs.PlayerStore.create ()) |> ignore

    let app = builder.Build()

    // Configure the HTTP request pipeline.
    if not <| app.Environment.IsDevelopment() then
        app.UseExceptionHandler("/Error") |> ignore
        // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
        app.UseHsts() |> ignore

    app.UseHttpsRedirection() |> ignore
    app.UseRouting() |> ignore
    app.UseAuthorization() |> ignore
    app.UseCors() |> ignore

    app.MapGet("/", RequestDelegate(fun args ->
        args.Response.WriteAsync("Hello from albedo0-boire-sorbet.titaye.dev")
    )) |> ignore
    app.MapHub<Hubs.GameHub>("/hub").RequireCors("policy") |> ignore

    app.Run()

    0
