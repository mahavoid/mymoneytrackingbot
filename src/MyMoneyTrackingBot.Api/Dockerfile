FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json .
COPY Directory.Build.props .

COPY src/MyMoneyTrackingBot.Domain/MyMoneyTrackingBot.Domain.csproj src/MyMoneyTrackingBot.Domain/
COPY src/MyMoneyTrackingBot.Application/MyMoneyTrackingBot.Application.csproj src/MyMoneyTrackingBot.Application/
COPY src/MyMoneyTrackingBot.Infrastructure/MyMoneyTrackingBot.Infrastructure.csproj src/MyMoneyTrackingBot.Infrastructure/
COPY src/MyMoneyTrackingBot.Api/MyMoneyTrackingBot.Api.csproj src/MyMoneyTrackingBot.Api/

RUN dotnet restore src/MyMoneyTrackingBot.Api/MyMoneyTrackingBot.Api.csproj

COPY src/MyMoneyTrackingBot.Domain/ src/MyMoneyTrackingBot.Domain/
COPY src/MyMoneyTrackingBot.Application/ src/MyMoneyTrackingBot.Application/
COPY src/MyMoneyTrackingBot.Infrastructure/ src/MyMoneyTrackingBot.Infrastructure/
COPY src/MyMoneyTrackingBot.Api/ src/MyMoneyTrackingBot.Api/

RUN dotnet publish src/MyMoneyTrackingBot.Api/MyMoneyTrackingBot.Api.csproj \
    -c Release \
    -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
RUN mkdir -p /app/logs
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MyMoneyTrackingBot.Api.dll"]
