# MyMoneyTrackingBot — Telegram Command & Message Reference

This document describes every command and message pattern the bot understands, the expected inputs, and the replies it produces. Commands are grouped by MVP status.

---

## Table of Contents

1. [Message Format for Recording Purchases](#message-format-for-recording-purchases)
2. [MVP Commands](#mvp-commands)
   - [/start](#start)
   - [/createbudget](#createbudget)
   - [/delete](#delete)
   - [/setbudget](#setbudget)
   - [/setcurrency](#setcurrency)
   - [/chart](#chart)
   - [/summary](#summary)
3. [Non-MVP Commands (Phase 5)](#non-mvp-commands-phase-5)
   - [/export](#export)
4. [Update Types Handled](#update-types-handled)
5. [Error Replies](#error-replies)
6. [Bot Registration (BotFather)](#bot-registration-botfather)

---

## Message Format for Recording Purchases

Purchases are recorded by sending a **plain text message** — no command prefix needed.

### Accepted Patterns

```
<amount> <label>
<amount> <label> # <comment>
<amount> <CURRENCY> <label>
<amount> <CURRENCY> <label> # <comment>
# <anything>                   ← comment-only line, never saved

<amount> <label>
<amount> <label> # <comment>   ← multiple purchases in one message
<amount> <label>
```

An optional **currency token** — exactly three letters, case-insensitive (e.g. `RUB`, `rub`, `Usd`) — may appear immediately after the amount. When present it overrides both the user's default currency and the budget's currency for that line only.

Each line in a message is processed independently. The optional `# <comment>` suffix attaches a free-text note to a purchase — **stored as-is but never used for categorization**. A line that begins with `#` (with no amount before it) is a **comment-only line** and is entirely ignored by the bot — nothing is saved and no reply is sent for that line.

#### Single-purchase patterns

| Pattern | Example input | Parsed amount | Parsed currency | Parsed label | Parsed comment |
|---|---|---|---|---|---|
| Integer amount | `500 groceries` | `500.00` | _(none)_ | `groceries` | _(none)_ |
| Decimal amount (dot) | `12.50 coffee` | `12.50` | _(none)_ | `coffee` | _(none)_ |
| Decimal amount (comma) | `12,50 coffee` | `12.50` | _(none)_ | `coffee` | _(none)_ |
| Thousands separator | `1,000 taxi` | `1000.00` | _(none)_ | `taxi` | _(none)_ |
| With currency token | `500 RUB groceries` | `500.00` | `RUB` | `groceries` | _(none)_ |
| With lowercase currency token | `500 rub groceries` | `500.00` | `RUB` | `groceries` | _(none)_ |
| Currency + comment | `500 RUB groceries # lidl` | `500.00` | `RUB` | `groceries` | `lidl` |
| Multi-word label | `85 phone bill` | `85.00` | _(none)_ | `phone bill` | _(none)_ |
| Cyrillic label | `300 продукты` | `300.00` | _(none)_ | `продукты` | _(none)_ |
| With comment | `500 groceries # weekly shop at lidl` | `500.00` | _(none)_ | `groceries` | `weekly shop at lidl` |
| Multi-word label + comment | `85 phone bill # march invoice` | `85.00` | _(none)_ | `phone bill` | `march invoice` |
| Cyrillic + comment | `300 продукты # пятёрочка` | `300.00` | _(none)_ | `продукты` | `пятёрочка` |

#### Multi-purchase message

Sending multiple lines in a single Telegram message records each valid line as a separate purchase in one go:

```
500 groceries # lidl
12.50 coffee
85 phone bill # march invoice
```

Lines that do not match the amount+label pattern (including comment-only lines) are skipped; valid lines are all recorded.

#### Inline calculator expressions

An amount can be a **math expression** by prefixing it with `=`. The bot evaluates the expression and uses the result as the amount. Supported operators: `+`, `-`, `*`, `/` with standard operator precedence (`*` and `/` before `+` and `-`). Operands may use dot or comma as decimal separator.

| Example input | Evaluated amount |
|---|---|
| `=500-150 RUB еда` | `350.00` |
| `=698/2 такси` | `349.00` |
| `=128+300+150+150 продукты` | `728.00` |
| `=100*2 test` | `200.00` |
| `=2+3*4 test` | `14.00` (precedence: `3*4` first) |

Parentheses are not supported. Division by zero or an expression that evaluates to zero or less causes the line to be skipped.

#### Comment-only message

A line (or an entire message) that **starts with `#`** is treated as a formatting annotation — it is silently ignored and produces no database record and no bot reply.

```
# paid expenses from today's lunch
```

This is useful for leaving context notes in a group chat without triggering the bot.

> **Rules:**
> - The amount must come **first** on its line, followed by at least one space, then optionally a currency token, then the label.
> - **Currency token:** the word immediately after the amount is treated as a currency code if it matches three ASCII letters, case-insensitively. It is normalized to uppercase when saved and displayed. If it matches, it is consumed as the currency and the remainder of the line (before any `#`) becomes the label. If it does not match, the full post-amount text (before `#`) is the label and no currency is parsed.
> - **Comma disambiguation:** a comma is treated as a **thousands separator** if it is followed by exactly three digits (e.g. `1,000` → `1000.00`, `12,500` → `12500.00`). Otherwise it is treated as a **decimal separator** (e.g. `12,50` → `12.50`). Both rules cannot match simultaneously, so there is no ambiguity.
> - The comment separator is ` # ` (space, hash, space). Everything after it to the end of the line is the comment.
> - A line that **starts with `#`** (no amount before it) is a comment-only line and is fully ignored.
> - The label is trimmed of trailing whitespace before the `#` is stripped.
> - A bare `#` with nothing after it is treated as no comment (empty comment is discarded).
> - Lines in a multi-line message that do not match the amount+label pattern are silently skipped.
> - An entire message where **no** line matches the amount+label pattern produces no reply.

### Confirmation Reply

Single purchase, no comment, no conversion:
```
✅ 500.00 — groceries (Food)
```

Single purchase, with comment:
```
✅ 500.00 — groceries (Food) · weekly shop at lidl
```

Single purchase, with currency conversion (original amount shown in brackets):
```
✅ 500.00 RUB (5.50 EUR) — groceries (Food)
```

Single purchase, with currency conversion and comment:
```
✅ 500.00 RUB (5.50 EUR) — groceries (Food) · weekly shop at lidl
```

Multiple purchases (one line per recorded item):
```
✅ 500.00 RUB (5.50 EUR) — groceries (Food) · lidl
✅ 12.50 — coffee (Food)
✅ 85.00 — phone bill (Utilities) · march invoice
```

Format per line: `✅ {originalAmount} {originalCurrency} ({convertedAmount} {budgetCurrency}) — {label} ({categoryName})[ · {comment}]`

When no conversion occurred: `✅ {amount} — {label} ({categoryName})[ · {comment}]`

- `originalAmount` — the amount as the user entered it; shown only when conversion occurred
- `originalCurrency` — the user's input currency; shown only when conversion occurred
- `convertedAmount` — the amount stored in the budget's currency; shown in brackets when conversion occurred; shown alone (no brackets) when there was no conversion
- `budgetCurrency` — the budget's ISO 4217 code; shown in brackets when conversion occurred; omitted when there was no conversion
- `label` — the text before the `#` separator, trimmed
- `categoryName` — resolved by `KeywordCategorizationService`; falls back to `Other`
- `comment` — the text after the `#` separator; omitted from the reply when absent
- The bot sends a **single reply message** containing one confirmation line per successfully recorded purchase.

### Works In

- Private chat with the bot
- Any group chat where the bot is a member

> **Group privacy mode:** By default, Telegram bots only receive messages that start with `/` in group chats. To allow the bot to receive plain-text purchase messages in a group, **privacy mode must be disabled** for the bot (configure via [@BotFather](https://t.me/BotFather) → Bot Settings → Group Privacy → Turn off), **or** the bot must be promoted to group admin. This must be done before adding the bot to any group.

---

## MVP Commands

### `/start`

**Available in:** private chat, group chat  
**Phase:** MVP

Sends an introductory message explaining what the bot does and how to use it.

**Usage:**
```
/start
```

**Bot reply (private chat):**
```
👋 Hello! I'm MyMoneyTrackingBot.

To record a purchase, send a message like:
  500 groceries
  12.50 coffee
  1000 rent

You can record several at once by putting each on its own line:
  500 groceries
  12.50 coffee
  85 phone bill # march invoice

Lines starting with # are ignored (useful for notes in group chats):
  # expenses from today

To delete a purchase, reply to the original message with:
  /delete

Use /createbudget to set up a personal budget before recording purchases.
```

**Bot reply (group chat):**
```
👋 Hi! Add me to your group and start recording shared expenses.

To record a purchase, send:
  500 groceries

To delete a purchase, reply to the original message with:
  /delete

Use /createbudget to create a budget for this chat.
Use /setbudget to switch which budget this chat records to.
```

**Notes:**
- No API call is made for the greeting reply itself. This is a purely local response.
- `POST /users/ensure` is called because **every message** (including `/start`) triggers it — this keeps the user record current and registers `personal_chat_id` when the message is from a private chat.

---

### `/createbudget`

**Available in:** private chat, group chat
**Phase:** MVP

Creates a new budget and sets it as the active budget for the current chat via a multi-step questionnaire.

**Usage:**
```
/createbudget
```

**Step 1 — Bot asks for a name:**
```
What should I call this budget? (max 100 characters)
```

**Step 2 — User replies with a name; bot asks for currency:**
```
Got it. What currency? Enter a 3-letter code (e.g. EUR, USD, GBP):
```

**Step 3 — User replies with currency; bot shows confirmation:**
```
Create budget "My Budget" (USD)?
  [ ✅ Create ]  [ ❌ Cancel ]
```

**On Create:**
```
✅ Budget "My Budget" (USD) created and set as active.
```

**On Cancel:**
```
Budget creation cancelled.
```

**Failure replies:**

| Situation | Reply |
|---|---|
| Name is empty or longer than 100 characters | `⚠️ Budget name must be between 1 and 100 characters. Please try again:` |
| Currency is not exactly 3 ASCII letters | `⚠️ Currency must be a 3-letter ISO 4217 code (e.g. EUR, USD, GBP). Please try again:` |
| Session expired before confirm tap | `Session expired. Use /createbudget to start again.` |
| API returns 400 | `⚠️ Invalid budget details. Please try /createbudget again.` |
| API returns 404 | `⚠️ User not found. Please send /start first.` |
| API returns 422 | `⚠️ This budget type doesn't match the chat type.` |
| API or server error | `❌ Something went wrong. Please try again later.` |

**Notes:**
- `IsPersonal` is determined automatically from the chat type — private chat → `true`, group chat → `false`.
- Sending any slash command during the questionnaire cancels it silently (session is removed, the slash command is processed normally).
- Session state is held in memory; it is lost if the bot restarts.
- Double-tapping ✅ Create is safe: the second tap finds no session and replies with "Session expired" without creating a duplicate budget.

**Sequence:**
1. Bot detects `/createbudget`; stores session `{AwaitingName, IsGroup}`; sends name prompt
2. User sends a name; bot validates (1–100 chars), updates session to `{AwaitingCurrency, Name=x}`; sends currency prompt
3. User sends a currency; bot validates (3 ASCII letters), updates session; sends confirmation keyboard
4. User taps ✅ Create: bot removes session; calls `POST /budgets` with `{ name, currency, isPersonal }`; calls `PUT /chats/{id}/active-budget`; edits message with success text
5. User taps ❌ Cancel: bot removes session; edits message with cancelled text

---

### `/delete`

**Available in:** private chat, group chat (must be sent as a **reply** to a purchase message)  
**Phase:** MVP

Deletes **all purchases** that were recorded in the message being replied to. A single message may have contained multiple purchase lines — `/delete` removes all of them as one operation.

**Usage:**
```
[reply to a previous purchase message]
/delete
```

**Preconditions:**
- The message must be a reply (`reply_to_message` must be present).
- The referenced message must correspond to one or more recorded purchases in the same chat.
- The requesting user must be the **author** of those purchases, or a **group chat administrator/creator** (for group chats).

**Success replies:**
```
🗑 Purchase deleted.
```
_(when the message contained a single purchase)_
```
🗑 3 purchases deleted.
```
_(when the message contained multiple purchases; N is taken from the API response `deletedCount` field)_

**Failure replies:**

| Situation | Reply |
|---|---|
| Used without replying to a message | `⚠️ Please reply to the purchase message you want to delete.` |
| Referenced message has no matching purchases | `⚠️ No purchases found for that message.` |
| User is not the author and is not a group admin | `⛔ You can only delete your own purchases.` |
| API or server error | `❌ Something went wrong. Please try again later.` |

**Sequence:**
1. Bot detects `/delete` with `reply_to_message` set
2. In group chats: calls `GetChatMember` to check if the requesting user is an administrator or creator; defaults to `isAdmin = false` on failure
3. Calls `DELETE /purchases/by-message` with `{ telegramChatId, referencedMessageId, requestingTelegramUserId, isAdmin }`
4. On `200` → reads `deletedCount`; replies `"🗑 Purchase deleted."` (N=1) or `"🗑 N purchases deleted."` (N>1)
5. On `403` → replies with permission error
6. On `404` → replies with not-found error
7. On other error → replies with generic error

---

### `/setbudget`

**Available in:** private chat, group chat
**Phase:** MVP

Switches the active budget for the current chat. All subsequent purchases in this chat will be recorded under the selected budget.

**Usage:**
```
/setbudget
```

The bot replies with an inline keyboard listing all budgets the user belongs to. The user taps to select.

**Bot reply:**
```
Which budget should be active for this chat?

  [ Personal (EUR) ]
  [ Family (EUR)   ]
```

**Success reply (after selection, the keyboard message is edited in-place):**
```
✅ Active budget updated for this chat.
```

**Failure replies:**

| Situation | Reply |
|---|---|
| User is not a member of the selected budget | `⛔ You don't have access to that budget.` |
| Budget type does not match chat type | `⚠️ This budget type doesn't match the chat type.` |
| Budget not found | `⚠️ Budget not found.` |
| No budgets found for user | `⚠️ You have no budgets yet. Use /createbudget to create one.` |
| API or server error | `❌ Something went wrong. Please try again later.` |

**Budget type rules enforced on selection:**
- Personal budgets (`is_personal = true`) may only be set as active for **private chats**.
- Shared budgets (`is_personal = false`) may only be set as active for **group chats**.

**Sequence:**
1. Bot detects `/setbudget`
2. Calls `GET /budgets?requestingTelegramUserId=<id>` to list budgets the user belongs to; presents inline keyboard
3. User taps a budget button (callback data: `setbudget:<budgetId>`)
4. Bot answers the callback query, then calls `PUT /chats/{telegramChatId}/active-budget` with `{ budgetId, requestingTelegramUserId }`
5. On `204` → edits the keyboard message to show success text
6. On `403` → edits the message with permission error
7. On `404` → edits the message with not-found error
8. On `422` → edits the message with type-mismatch error
9. On other error → edits the message with generic error

---

### `/setcurrency`

**Available in:** private chat, group chat
**Phase:** MVP (currency conversion feature)

Sets the user's default currency for purchase recording. Once set, any purchase message that does not include an explicit currency token will be treated as being in this currency and automatically converted to the budget's base currency.

**Usage:**
```
/setcurrency RUB
/setcurrency USD
/setcurrency EUR
```

**Success reply:**
```
✅ Default currency set to RUB.
```

**Failure replies:**

| Situation | Reply |
|---|---|
| Missing or invalid currency code (not 3 uppercase letters) | `⚠️ Usage: /setcurrency <CURRENCY> (e.g. /setcurrency RUB)` |
| Unsupported currency code (not recognised by the exchange rate API) | `⚠️ Unsupported currency: XYZ. Please provide a valid ISO 4217 currency code.` |
| API or server error | `❌ Something went wrong. Please try again later.` |

**Currency resolution order for purchases:**
1. Currency token in the message (e.g. `500 RUB groceries`) — highest priority
2. User's default currency (set via `/setcurrency`) — used when no token in the message
3. Budget's base currency — used when neither of the above is present; no conversion performed

**Sequence:**
1. Bot detects `/setcurrency <CODE>`
2. Validates that `<CODE>` matches `^[A-Z]{3}$`; replies with usage error if not
3. Calls `PUT /users/{telegramUserId}/default-currency` with `{ currency: "<CODE>" }`
4. On `204` → replies with success message
5. On `404` → user not found (shouldn't occur in normal flow)
6. On `422` → unsupported currency code; replies with unsupported-currency error
7. On other error → replies with generic error

---

### `/chart`

**Available in:** private chat, group chat
**Phase:** MVP

Shows a pie chart of spending by category for the active budget.

**Usage:**
```
/chart                    — current calendar month
/chart 2026-01            — specific month (YYYY-MM)
```

**Flow:**
1. Bot presents an inline keyboard listing the user's budgets.
2. User taps a budget. The keyboard message is deleted and a PNG pie chart is sent.

**Bot prompt (step 1):**
```
Which budget would you like to see stats for?
Period: Mar 1 – Mar 31, 2026
```

**Bot reply (step 2 — pie chart photo with caption):**
```
Mar 1 – Mar 31, 2026  •  Total: 1234.56 EUR
```
_(chart image attached)_

**Failure replies:**

| Situation | Reply |
|---|---|
| User has no budgets | `⚠️ You have no budgets yet. Use /createbudget to create one.` |
| User is not a member of the selected budget | `⛔ You don't have access to that budget.` |
| No purchases in period | `No purchases recorded for {period}.` |
| API or server error | `❌ Something went wrong. Please try again later.` |

**Sequence:**
1. Bot detects `/chart`; parses optional `YYYY-MM` argument; defaults to the current calendar month
2. Calls `GET /budgets?requestingTelegramUserId=<id>` to list the user's budgets; presents inline keyboard
3. User taps a budget (callback data: `chart:<budgetId>:<fromDate>:<toDate>`)
4. Bot deletes the keyboard message; calls `GET /budgets/{id}/summary?from=...&to=...`
5. On `200` with non-zero total → generates pie chart PNG; sends photo with period + total caption
6. On `200` with zero total → replies "No purchases recorded for …"
7. On `403` → replies with access error
8. On other error → replies with generic error

---

### `/summary`

**Available in:** private chat, group chat
**Phase:** MVP

Shows a text spending summary table by category for the active budget.

**Usage:**
```
/summary                  — current calendar month
/summary 2026-01          — specific month (YYYY-MM)
```

**Flow:**
1. Bot presents an inline keyboard listing the user's budgets.
2. User taps a budget. The keyboard message is deleted and a formatted summary is sent.

**Bot prompt (step 1):**
```
Which budget would you like to see a summary for?
Period: Mar 1 – Mar 31, 2026
```

**Bot reply (step 2 — monospace HTML table):**
```
📊 Mar 1 – Mar 31, 2026  ·  1,234.56 EUR

Category    Amount       #    %
────────────────────────────────
Food        800.00       8   65%
Transport   200.00       4   16%
Other       234.56       3   19%
────────────────────────────────
Total      1,234.56      15  100%
```
_(sent as HTML `<pre>` block; categories ordered by amount descending)_

**Failure replies:**

| Situation | Reply |
|---|---|
| User has no budgets | `⚠️ You have no budgets yet. Use /createbudget to create one.` |
| User is not a member of the selected budget | `⛔ You don't have access to that budget.` |
| No purchases in period | `No purchases recorded for {period}.` |
| API or server error | `❌ Something went wrong. Please try again later.` |

**Sequence:**
1. Bot detects `/summary`; parses optional `YYYY-MM` argument; defaults to the current calendar month
2. Calls `GET /budgets?requestingTelegramUserId=<id>` to list the user's budgets; presents inline keyboard
3. User taps a budget (callback data: `summary:<budgetId>:<fromDate>:<toDate>`)
4. Bot deletes the keyboard message; calls `GET /budgets/{id}/summary?from=...&to=...`
5. On `200` with non-zero total → formats and sends the aligned table
6. On `200` with zero total → replies "No purchases recorded for …"
7. On `403` → replies with access error
8. On other error → replies with generic error

---

## Non-MVP Commands (Phase 5)

The following commands are not yet implemented. They are listed here as a forward-looking specification for Phase 5.

---

### `/export`

**Available in:** private chat only  
**Phase:** Phase 5 — Reporting (deferred)

Exports all purchases for the active budget in a given period as a CSV file sent as a Telegram document.

**Usage:**
```
/export                   — current calendar month
/export 2026-01           — specific month
```

**Bot reply:**
```
📎 [family_2026-01.csv]   (Telegram document attachment)
```

CSV columns: `date`, `amount`, `currency`, `label`, `category`, `recorded_by`

---

## Update Types Handled

| Update type | Trigger | Action |
|---|---|---|
| `message` — single line matching amount+label regex | Any chat | Record one purchase via `POST /purchases`; reply with one confirmation line |
| `message` — multiple lines, at least one matching amount+label regex | Any chat | Record each valid line as a separate purchase; reply with one confirmation line per purchase |
| `message` — line starting with `#` (comment-only line or entire comment-only message) | Any chat | Silently ignored; no database write, no reply |
| `message` — `/start` command | Any chat | Send greeting reply |
| `message` — `/delete` command with `reply_to_message` | Any chat | Delete purchase via `DELETE /purchases/by-message` |
| `message` — `/delete` command **without** `reply_to_message` | Any chat | Reply with usage hint |
| `message` — `/setbudget` command | Any chat | Fetch user's budgets via `GET /budgets`; present inline keyboard |
| `message` — `/setcurrency <CODE>` command | Any chat | Call `PUT /users/{telegramUserId}/default-currency`; reply with success or error |
| `message` — `/createbudget` command | Any chat | Start questionnaire session; send name prompt |
| `message` — `/chart` command | Any chat | Fetch user's budgets via `GET /budgets`; present inline keyboard with date period |
| `message` — `/summary` command | Any chat | Fetch user's budgets via `GET /budgets`; present inline keyboard with date period |
| `message` — free text during active `/createbudget` session | Any chat | Advance questionnaire (validate name or currency); on final step send confirmation keyboard |
| `message` — any message from any chat | Any chat | Call `POST /users/ensure` (with `personalChatId` when from a private chat) to ensure the user record exists |
| `callback_query` — `setbudget:<budgetId>` | Any chat | Call `PUT /chats/{telegramChatId}/active-budget`; edit the keyboard message with result |
| `callback_query` — `createbudgetconfirm` | Any chat | Call `POST /budgets` + `PUT /chats/{id}/active-budget`; edit message with success text |
| `callback_query` — `createbudgetcancel` | Any chat | Remove session; edit message with cancelled text |
| `callback_query` — `chart:<budgetId>:<from>:<to>` | Any chat | Delete keyboard message; call `GET /budgets/{id}/summary`; send pie chart PNG |
| `callback_query` — `summary:<budgetId>:<from>:<to>` | Any chat | Delete keyboard message; call `GET /budgets/{id}/summary`; send HTML `<pre>` table |
| All other update types | — | Silently ignored; no reply sent |

---

## Error Replies

All unexpected errors (API unreachable, unhandled exceptions) are caught by the global `try/catch` in `UpdateHandler` and result in:

```
❌ Something went wrong. Please try again later.
```

The bot **never** exposes stack traces or internal error details to Telegram users. Full error details are logged via Serilog with the `TelegramUserId` and `ChatId` enriched in the log scope.

---

## Bot Registration (BotFather)

The following commands should be registered with [@BotFather](https://t.me/BotFather) using `/setcommands` so they appear in Telegram's command autocomplete:

**Current command list:**
```
start - Get started and learn how to use the bot
createbudget - Create a new budget for this chat
delete - Delete a purchase (reply to its message)
setbudget - Switch the active budget for this chat
setcurrency - Set your default currency (e.g. /setcurrency RUB)
chart - Show spending as a pie chart (e.g. /chart or /chart 2026-01)
summary - Show spending summary table (e.g. /summary or /summary 2026-01)
```

**Full command list (register after Phase 5):**
```
start - Get started and learn how to use the bot
createbudget - Create a new budget for this chat
delete - Delete a purchase (reply to its message)
setbudget - Switch the active budget for this chat
setcurrency - Set your default currency (e.g. /setcurrency RUB)
chart - Show spending as a pie chart (e.g. /chart or /chart 2026-01)
summary - Show spending summary table (e.g. /summary or /summary 2026-01)
export - Export purchases as a CSV file
```
