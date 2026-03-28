# MyMoneyTrackingBot — Configuration Reference

All configuration follows the standard **ASP.NET Core configuration model**: values are read from `appsettings.json`, overridden by `appsettings.{Environment}.json`, and finally overridden by **environment variables** (using `__` as the section separator). Secrets must never be committed to source control — use `dotnet user-secrets` locally and environment variables / a secrets manager in production.

---

## Table of Contents

1. [Configuration Sources & Precedence](#configuration-sources--precedence)
2. [Bot Service (`MyMoneyTrackingBot.Bot`)](#bot-service-mymoneytrackingbotbot)
   - [BotOptions](#botoptions)
   - [ApiClientOptions](#apiclientoptions)
   - [Serilog (Bot)](#serilog-bot)
3. [API Service (`MyMoneyTrackingBot.Api`)](#api-service-mymoneytrackingbotapi)
   - [DatabaseOptions](#databaseoptions)
   - [ApiOptions](#apioptions)
   - [CategorizationOptions](#categorizationoptions)
   - [ExchangeRateApiOptions](#exchangerateapioptions)
   - [Serilog (API)](#serilog-api)
4. [Full `appsettings.json` Templates](#full-appssettingsjson-templates)
   - [Bot — `appsettings.json`](#bot--appssettingsjson)
   - [API — `appsettings.json`](#api--appssettingsjson)
5. [Environment Variable Reference](#environment-variable-reference)
6. [Docker Compose Configuration](#docker-compose-configuration)
7. [Local Development with `dotnet user-secrets`](#local-development-with-dotnet-user-secrets)
8. [Key Rotation](#key-rotation)

---

## Configuration Sources & Precedence

Values are applied in the following order (later sources win):

1. `appsettings.json` — safe defaults, committed to source control; **must not contain secrets**
2. `appsettings.Development.json` — local developer overrides, committed; **must not contain secrets**
3. `appsettings.Production.json` — production non-secret overrides, committed
4. Environment variables — injected by Docker / CI / hosting provider; **used for all secrets**
5. `dotnet user-secrets` — local machine only; never leaves the developer's machine

The `__` double-underscore is the environment-variable equivalent of `:` in JSON paths.  
Example: `BotOptions__Token` overrides `BotOptions.Token`.

---

## Bot Service (`MyMoneyTrackingBot.Bot`)

### BotOptions

Bound to the `"Bot"` section. Registered via `IOptions<BotOptions>`.

| Key | Type | Required | Default | Description |
|---|---|---|---|---|
| `Bot:Token` | `string` | **Yes** | — | Telegram Bot API token obtained from [@BotFather](https://t.me/BotFather). **Secret — never commit.** |
| `Bot:UseWebhook` | `bool` | No | `false` | `false` = polling mode (development); `true` = webhook mode (Phase 5, production). |
| `Bot:WebhookUrl` | `string` | Only when `UseWebhook=true` | — | Public HTTPS URL the bot registers with Telegram (e.g. `https://mybot.example.com/telegram/webhook`). Must be reachable by Telegram's servers. |
| `Bot:WebhookSecretToken` | `string` | Only when `UseWebhook=true` | — | Optional secret sent by Telegram in the `X-Telegram-Bot-Api-Secret-Token` header to verify webhook requests. **Secret.** |

**Environment variable examples:**
```
Bot__Token=123456789:AABBccDDeeFFggHHiiJJkkLLmmNNoo
Bot__UseWebhook=false
```

---

### ApiClientOptions

Bound to the `"ApiClient"` section. Configures the typed `HttpClient` used by `HttpApiClient` to call the backend API.

| Key | Type | Required | Default | Description |
|---|---|---|---|---|
| `ApiClient:BaseUrl` | `string` | **Yes** | — | Base URL of the API service, including trailing slash (e.g. `http://api:5000/` in Docker, `http://localhost:5000/` locally). |
| `ApiClient:ApiKey` | `string` | **Yes** | — | Pre-shared API key sent in the `X-Api-Key` header on every request. Must match `Api:ApiKey` on the API side. **Secret — never commit.** |
| `ApiClient:TimeoutSeconds` | `int` | No | `30` | HTTP request timeout in seconds. |
| `ApiClient:RetryCount` | `int` | No | `3` | Number of retry attempts on transient failures (implemented via `Microsoft.Extensions.Http.Resilience` / Polly). |
| `ApiClient:RetryBaseDelaySeconds` | `double` | No | `1.0` | Base delay for exponential back-off between retries, in seconds. |

**Environment variable examples:**
```
ApiClient__BaseUrl=http://api:5000/
ApiClient__ApiKey=super-secret-api-key
ApiClient__TimeoutSeconds=30
```

---

### Serilog (Bot)

Bound to the `"Serilog"` section. Configured using `Serilog.Extensions.Hosting`.

| Key | Type | Required | Default | Description |
|---|---|---|---|---|
| `Serilog:MinimumLevel:Default` | `string` | No | `"Information"` | Minimum log level. Values: `Verbose`, `Debug`, `Information`, `Warning`, `Error`, `Fatal`. |
| `Serilog:MinimumLevel:Override:Microsoft` | `string` | No | `"Warning"` | Overrides log level for the `Microsoft.*` namespace. |
| `Serilog:MinimumLevel:Override:System` | `string` | No | `"Warning"` | Overrides log level for the `System.*` namespace. |
| `Serilog:WriteTo` | `array` | No | Console + File sinks | List of Serilog sinks. Console and rolling File sinks are active by default. |
| `Serilog:WriteTo[File]:path` | `string` | No | `"logs/bot-.log"` | Rolling file path. Date is inserted before `.log` (e.g. `bot-20260319.log`). |
| `Serilog:WriteTo[File]:rollingInterval` | `string` | No | `"Day"` | Roll frequency: `Minute`, `Hour`, `Day`, `Month`, `Year`, `Infinite`. |
| `Serilog:WriteTo[File]:retainedFileCountLimit` | `int` | No | `30` | Number of log files to keep; older files are deleted automatically. |
| `Serilog:WriteTo[File]:fileSizeLimitBytes` | `long` | No | `104857600` (100 MB) | Maximum size per file before rolling to a new segment. |
| `Serilog:WriteTo[File]:rollOnFileSizeLimit` | `bool` | No | `true` | Create a new segment when the size limit is reached. |
| `Serilog:Enrich` | `array` | No | `["FromLogContext"]` | Enrichers. `FromLogContext` is required for `TelegramUserId` / `ChatId` enrichment to work. |

---

## API Service (`MyMoneyTrackingBot.Api`)

### DatabaseOptions

Bound to the `"Database"` section (connection string also readable from the standard `ConnectionStrings:Postgres` key for compatibility with ASP.NET Core conventions).

| Key | Type | Required | Default | Description |
|---|---|---|---|---|
| `ConnectionStrings:Postgres` | `string` | **Yes** | — | Full Npgsql connection string. **Secret — never commit.** Example: `Host=localhost;Port=5432;Database=mymoneytrackingbot;Username=app;Password=secret`. |
| `Database:MigrateOnStartup` | `bool` | No | `true` | When `true`, DbUp migrations are applied at application startup before the API begins accepting requests. Set to `false` if migrations are applied externally (e.g., in a CI deploy step). |

**Environment variable examples:**
```
ConnectionStrings__Postgres=Host=postgres;Port=5432;Database=mymoneytrackingbot;Username=app;Password=secret
Database__MigrateOnStartup=true
```

---

### ApiOptions

Bound to the `"Api"` section. Controls API authentication.

| Key | Type | Required | Default | Description |
|---|---|---|---|---|
| `Api:ApiKey` | `string` | **Yes** | — | Pre-shared API key the bot must send in the `X-Api-Key` header. Must match `ApiClient:ApiKey` on the bot side. **Secret — never commit.** |
| `Api:EnableSwaggerAuth` | `bool` | No | `true` | When `true`, the Swagger UI shows the API key input field. Set to `false` in production to disable Swagger entirely. |

**Environment variable examples:**
```
Api__ApiKey=super-secret-api-key
```

---

### CategorizationOptions

Bound to the `"Categorization"` section. Controls which `IPurchaseCategorizationService` implementation is used.

| Key | Type | Required | Default | Description |
|---|---|---|---|---|
| `Categorization:UseAiCategorization` | `bool` | No | `false` | Feature flag. `false` = use `KeywordCategorizationService` (Phase 1, rule-based, no cost). `true` = use `OpenAiPurchaseCategorizationService` (Phase 5, requires `OpenAiApiKey`). |
| `Categorization:OpenAiApiKey` | `string` | Only when `UseAiCategorization=true` | — | OpenAI API key for GPT-based categorization. **Secret — never commit.** |
| `Categorization:OpenAiModel` | `string` | No | `"gpt-4o-mini"` | OpenAI model name to use for categorization. Only relevant when `UseAiCategorization=true`. |
| `Categorization:OpenAiTimeoutSeconds` | `int` | No | `10` | Timeout for OpenAI API calls in seconds. Only relevant when `UseAiCategorization=true`. |

**Environment variable examples:**
```
Categorization__UseAiCategorization=false
```

---

### ExchangeRateApiOptions

Bound to the `"ExchangeRateApi"` section. Configures the external currency exchange rate API used for the currency conversion feature (`/setcurrency` and inline currency tokens in purchase messages).

| Key | Type | Required | Default | Description |
|---|---|---|---|---|
| `ExchangeRateApi:ApiKey` | `string` | **Yes** (when currency conversion is used) | — | API key for the [Exchange Rate API](https://www.exchangerate-api.com/). Required to fetch live exchange rates. **Secret — never commit.** |

**Environment variable examples:**
```
ExchangeRateApi__ApiKey=your-exchange-rate-api-key
```

**Notes:**
- Rates are fetched on demand and cached in the `exchange_rate_cache` database table for 12 hours.
- EUR is used as the internal base currency. Cross-rates between arbitrary pairs are derived without additional API calls.
- If the API key is missing or invalid, calls to `/setcurrency` and purchase messages with a currency token will fail with a 422 error.

---

### Serilog (API)

Same structure as the Bot's Serilog section. The API additionally enriches logs with `BudgetId` from the request scope.

| Key | Type | Required | Default | Description |
|---|---|---|---|---|
| `Serilog:MinimumLevel:Default` | `string` | No | `"Information"` | Minimum log level. |
| `Serilog:MinimumLevel:Override:Microsoft.AspNetCore` | `string` | No | `"Warning"` | Suppresses noisy ASP.NET Core request pipeline logs. |
| `Serilog:WriteTo` | `array` | No | Console + File sinks | List of Serilog sinks. Console (JSON formatted) and rolling File sinks are active by default. |
| `Serilog:WriteTo[File]:path` | `string` | No | `"logs/api-.log"` | Rolling file path. Date is inserted before `.log` (e.g. `api-20260319.log`). |
| `Serilog:WriteTo[File]:rollingInterval` | `string` | No | `"Day"` | Roll frequency: `Minute`, `Hour`, `Day`, `Month`, `Year`, `Infinite`. |
| `Serilog:WriteTo[File]:retainedFileCountLimit` | `int` | No | `30` | Number of log files to keep; older files are deleted automatically. |
| `Serilog:WriteTo[File]:fileSizeLimitBytes` | `long` | No | `104857600` (100 MB) | Maximum size per file before rolling to a new segment. |
| `Serilog:WriteTo[File]:rollOnFileSizeLimit` | `bool` | No | `true` | Create a new segment when the size limit is reached. |
| `Serilog:Enrich` | `array` | No | `["FromLogContext"]` | Must include `FromLogContext` for structured property enrichment. |

---

## Full `appsettings.json` Templates

These files are safe to commit. All secret fields show `""` as a placeholder — fill them via environment variables or `dotnet user-secrets`.

### Bot — `appsettings.json`

```json
{
  "Bot": {
    "Token": "",
    "UseWebhook": false,
    "WebhookUrl": "",
    "WebhookSecretToken": ""
  },
  "ApiClient": {
    "BaseUrl": "http://localhost:5000/",
    "ApiKey": "",
    "TimeoutSeconds": 30,
    "RetryCount": 3,
    "RetryBaseDelaySeconds": 1.0
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}"
        }
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/bot-.log",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 30,
          "fileSizeLimitBytes": 104857600,
          "rollOnFileSizeLimit": true,
          "formatter": "Serilog.Formatting.Json.JsonFormatter, Serilog"
        }
      }
    ],
    "Enrich": [ "FromLogContext" ]
  }
}
```

### Bot — `appsettings.Development.json`

```json
{
  "ApiClient": {
    "BaseUrl": "http://localhost:5000/"
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug"
    }
  }
}
```

---

### API — `appsettings.json`

```json
{
  "ConnectionStrings": {
    "Postgres": ""
  },
  "Database": {
    "MigrateOnStartup": true
  },
  "Api": {
    "ApiKey": "",
    "EnableSwaggerAuth": true
  },
  "Categorization": {
    "UseAiCategorization": false,
    "OpenAiApiKey": "",
    "OpenAiModel": "gpt-4o-mini",
    "OpenAiTimeoutSeconds": 10
  },
  "ExchangeRateApi": {
    "ApiKey": ""
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft.AspNetCore": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      { "Name": "Console" },
      {
        "Name": "File",
        "Args": {
          "path": "logs/api-.log",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 30,
          "fileSizeLimitBytes": 104857600,
          "rollOnFileSizeLimit": true,
          "formatter": "Serilog.Formatting.Json.JsonFormatter, Serilog"
        }
      }
    ],
    "Enrich": [ "FromLogContext" ]
  }
}
```

### API — `appsettings.Development.json`

```json
{
  "ConnectionStrings": {
    "Postgres": "Host=localhost;Port=5432;Database=mymoneytrackingbot;Username=app;Password=dev_password"
  },
  "Api": {
    "EnableSwaggerAuth": true
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug"
    }
  }
}
```

### API — `appsettings.Production.json`

```json
{
  "Api": {
    "EnableSwaggerAuth": false
  },
  "Database": {
    "MigrateOnStartup": true
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information"
    }
  }
}
```

---

## Environment Variable Reference

Complete list of all environment variables that must be set for a production deployment. All secret variables must be injected at runtime and must **never** be stored in source control.

### Bot (`mymoneytrackingbot-bot`)

| Environment Variable | Secret? | Example Value | Description |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | No | `Production` | ASP.NET Core environment name |
| `Bot__Token` | **Yes** | `123456:AABBcc...` | Telegram bot token from BotFather |
| `Bot__UseWebhook` | No | `false` | `false` for polling, `true` for webhook (Phase 5) |
| `Bot__WebhookUrl` | No | `https://mybot.example.com/telegram/webhook` | Webhook URL (only when `UseWebhook=true`) |
| `Bot__WebhookSecretToken` | **Yes** | `random-string` | Webhook verification token (only when `UseWebhook=true`) |
| `ApiClient__BaseUrl` | No | `http://api:5000/` | Backend API base URL (Docker service name) |
| `ApiClient__ApiKey` | **Yes** | `super-secret-api-key` | Pre-shared key matching `Api__ApiKey` on the API |
| `ApiClient__TimeoutSeconds` | No | `30` | HTTP timeout in seconds |
| `ApiClient__RetryCount` | No | `3` | Retry attempts on transient failures |

### API (`mymoneytrackingbot-api`)

| Environment Variable | Secret? | Example Value | Description |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | No | `Production` | ASP.NET Core environment name |
| `ASPNETCORE_URLS` | No | `http://+:5000` | URLs the API listens on inside the container |
| `ConnectionStrings__Postgres` | **Yes** | `Host=postgres;Port=5432;Database=mymoneytrackingbot;Username=app;Password=secret` | PostgreSQL connection string |
| `Api__ApiKey` | **Yes** | `super-secret-api-key` | Pre-shared key the bot must send in `X-Api-Key`; must match `ApiClient__ApiKey` on the bot |
| `Database__MigrateOnStartup` | No | `true` | Apply DbUp migrations at startup |
| `Categorization__UseAiCategorization` | No | `false` | `false` = keyword-based; `true` = OpenAI (Phase 5) |
| `Categorization__OpenAiApiKey` | **Yes** | `sk-...` | OpenAI API key (only when `UseAiCategorization=true`) |
| `ExchangeRateApi__ApiKey` | **Yes** | `your-key` | Exchange Rate API key for currency conversion |

### PostgreSQL (`postgres`)

| Environment Variable | Secret? | Example Value | Description |
|---|---|---|---|
| `POSTGRES_DB` | No | `mymoneytrackingbot` | Database name created on first start |
| `POSTGRES_USER` | No | `app` | Database user |
| `POSTGRES_PASSWORD` | **Yes** | `secret` | Database password; must match `ConnectionStrings__Postgres` |

---

## Docker Compose Configuration

Example `docker-compose.yml` environment blocks. Secrets are injected via a `.env` file (not committed) or the hosting platform's secrets mechanism.

```yaml
services:
  postgres:
    image: postgres:16-alpine
    environment:
      POSTGRES_DB: mymoneytrackingbot
      POSTGRES_USER: app
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    volumes:
      - postgres_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U app -d mymoneytrackingbot"]
      interval: 5s
      timeout: 5s
      retries: 5

  api:
    build:
      context: .
      dockerfile: src/MyMoneyTrackingBot.Api/Dockerfile
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ASPNETCORE_URLS: http://+:5000
      ConnectionStrings__Postgres: Host=postgres;Port=5432;Database=mymoneytrackingbot;Username=app;Password=${POSTGRES_PASSWORD}
      Api__ApiKey: ${API_KEY}
      Database__MigrateOnStartup: "true"
      ExchangeRateApi__ApiKey: ${EXCHANGE_RATE_API_KEY}
    volumes:
      - ./logs/api:/app/logs
    depends_on:
      postgres:
        condition: service_healthy

  bot:
    build:
      context: .
      dockerfile: src/MyMoneyTrackingBot.Bot/Dockerfile
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      Bot__Token: ${BOT_TOKEN}
      Bot__UseWebhook: "false"
      ApiClient__BaseUrl: http://api:5000/
      ApiClient__ApiKey: ${API_KEY}
    volumes:
      - ./logs/bot:/app/logs
    depends_on:
      api:
        condition: service_healthy

volumes:
  postgres_data:
```

**`.env` file (not committed — add to `.gitignore`):**
```dotenv
BOT_TOKEN=123456789:AABBccDDeeFFggHHiiJJkkLLmmNNoo
API_KEY=super-secret-api-key
POSTGRES_PASSWORD=secret
EXCHANGE_RATE_API_KEY=your-exchange-rate-api-key
```

---

## Local Development with `dotnet user-secrets`

User secrets are stored outside the project directory on the local machine and are never committed.

```bash
# API project — set secrets
cd src/MyMoneyTrackingBot.Api
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=mymoneytrackingbot;Username=app;Password=dev_password"
dotnet user-secrets set "Api:ApiKey" "local-dev-api-key"

# Bot project — set secrets
cd src/MyMoneyTrackingBot.Bot
dotnet user-secrets set "Bot:Token" "123456789:AABBccDDeeFFggHHiiJJkkLLmmNNoo"
dotnet user-secrets set "ApiClient:ApiKey" "local-dev-api-key"
```

List secrets currently set:
```bash
dotnet user-secrets list
```

Remove a secret:
```bash
dotnet user-secrets remove "Bot:Token"
```

---

## Key Rotation

| Key | Rotation procedure |
|---|---|
| `Bot:Token` | Revoke in BotFather (`/revoke`), generate a new token, update `Bot__Token` on all deployments and in `dotnet user-secrets` locally. |
| `Api:ApiKey` / `ApiClient:ApiKey` | Generate a new random string (e.g. `openssl rand -hex 32`), update `Api__ApiKey` on the API and `ApiClient__ApiKey` on the bot **simultaneously** (brief downtime or rolling restart required). |
| `ConnectionStrings:Postgres` (password) | Rotate the PostgreSQL user password, update `POSTGRES_PASSWORD` and `ConnectionStrings__Postgres` on the API, restart the API container. |
| `Categorization:OpenAiApiKey` | Revoke in the OpenAI dashboard, generate a new key, update `Categorization__OpenAiApiKey` on the API. |
| `ExchangeRateApi:ApiKey` | Revoke in the Exchange Rate API dashboard, generate a new key, update `ExchangeRateApi__ApiKey` on the API. Cached rates already in the database are unaffected; only new external fetch calls will use the new key. |
