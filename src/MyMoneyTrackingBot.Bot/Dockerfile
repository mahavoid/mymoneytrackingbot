FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json .
COPY Directory.Build.props .

COPY src/MyMoneyTrackingBot.Bot/MyMoneyTrackingBot.Bot.csproj src/MyMoneyTrackingBot.Bot/

RUN dotnet restore src/MyMoneyTrackingBot.Bot/MyMoneyTrackingBot.Bot.csproj

COPY src/MyMoneyTrackingBot.Bot/ src/MyMoneyTrackingBot.Bot/

RUN dotnet publish src/MyMoneyTrackingBot.Bot/MyMoneyTrackingBot.Bot.csproj \
    -c Release \
    -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends libfontconfig1 && rm -rf /var/lib/apt/lists/*
RUN mkdir -p /app/logs
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MyMoneyTrackingBot.Bot.dll"]
