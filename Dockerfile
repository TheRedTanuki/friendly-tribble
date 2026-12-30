FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build-env
WORKDIR /build

COPY ./server ./server
COPY ./shared ./shared
RUN dotnet restore server
RUN dotnet publish server -c Release -o /publish

# --- Runtime ---
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /publish
COPY --from=build-env /publish .
EXPOSE 8080

ENTRYPOINT ["dotnet", "Server.dll"]
