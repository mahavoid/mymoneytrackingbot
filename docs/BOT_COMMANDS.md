# MyMoneyTrackingBot — Telegram Command & Message Reference

This document describes every command and message pattern the bot understands, the expected inputs, and the replies it produces. Commands are grouped by MVP status.

---

## Table of Contents

1. [Message Format for Recording Purchases](#message-format-for-recording-purchases)
2. [MVP Commands](#mvp-commands)
   - [/start](#start)
   - [/delete](#delete)
3. [Non-MVP Commands (Phase 5)](#non-mvp-commands-phase-5)
   - [/invite](#invite)
   - [/setbudget](#setbudget)
   - [/summary](#summary)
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
# <anything>                   ← comment-only line, never saved

<amount> <label>
<amount> <label> # <comment>   ← multiple purchases in one message
<amount> <label>
```

Each line in a message is processed independently. The optional `# <comment>` suffix attaches a free-text note to a purchase — **stored as-is but never used for categorization**. A line that begins with `#` (with no amount before it) is a **comment-only line** and is entirely ignored by the bot — nothing is saved and no reply is sent for that line.

#### Single-purchase patterns

| Pattern | Example input | Parsed amount | Parsed label | Parsed comment |
|---|---|---|---|---|
| Integer amount | `500 groceries` | `500.00` | `groceries` | _(none)_ |
| Decimal amount (dot) | `12.50 coffee` | `12.50` | `coffee` | _(none)_ |
| Decimal amount (comma) | `12,50 coffee` | `12.50` | `coffee` | _(none)_ |
| Thousands separator | `1,000 taxi` | `1000.00` | `taxi` | _(none)_ |
| Multi-word label | `85 phone bill` | `85.00` | `phone bill` | _(none)_ |
| Cyrillic label | `300 продукты` | `300.00` | `продукты` | _(none)_ |
| With comment | `500 groceries # weekly shop at lidl` | `500.00` | `groceries` | `weekly shop at lidl` |
| Multi-word label + comment | `85 phone bill # march invoice` | `85.00` | `phone bill` | `march invoice` |
| Cyrillic + comment | `300 продукты # пятёрочка` | `300.00` | `продукты` | `пятёрочка` |

#### Multi-purchase message

Sending multiple lines in a single Telegram message records each valid line as a separate purchase in one go:

```
500 groceries # lidl
12.50 coffee
85 phone bill # march invoice
```

Lines that do not match the amount+label pattern (including comment-only lines) are skipped; valid lines are all recorded.

#### Comment-only message

A line (or an entire message) that **starts with `#`** is treated as a formatting annotation — it is silently ignored and produces no database record and no bot reply.

```
# paid expenses from today's lunch
```

This is useful for leaving context notes in a group chat without triggering the bot.

> **Rules:**
> - The amount must come **first** on its line, followed by at least one space, then the label.
> - **Comma disambiguation:** a comma is treated as a **thousands separator** if it is followed by exactly three digits (e.g. `1,000` → `1000.00`, `12,500` → `12500.00`). Otherwise it is treated as a **decimal separator** (e.g. `12,50` → `12.50`). Both rules cannot match simultaneously, so there is no ambiguity.
> - The comment separator is ` # ` (space, hash, space). Everything after it to the end of the line is the comment.
> - A line that **starts with `#`** (no amount before it) is a comment-only line and is fully ignored.
> - The label is trimmed of trailing whitespace before the `#` is stripped.
> - A bare `#` with nothing after it is treated as no comment (empty comment is discarded).
> - Lines in a multi-line message that do not match the amount+label pattern are silently skipped.
> - An entire message where **no** line matches the amount+label pattern produces no reply.

### Confirmation Reply

Single purchase, no comment:
```
✅ 500.00 — groceries (Food)
```

Single purchase, with comment:
```
✅ 500.00 — groceries (Food) · weekly shop at lidl
```

Multiple purchases (one line per recorded item):
```
✅ 500.00 — groceries (Food) · lidl
✅ 12.50 — coffee (Food)
✅ 85.00 — phone bill (Utilities) · march invoice
```

Format per line: `✅ {amount} — {label} ({categoryName})[ · {comment}]`

- `amount` — two decimal places in the budget's currency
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

Your personal budget is created automatically on your first purchase.
```

**Bot reply (group chat):**
```
👋 Hi! Add me to your group and start recording shared expenses.

To record a purchase, send:
  500 groceries

To delete a purchase, reply to the original message with:
  /delete
```

**Notes:**
- No API call is made for the greeting reply itself. This is a purely local response.
- `POST /users/ensure` is called because **every private-chat message** (including `/start`) triggers it — not because `/start` is special. This keeps the user record current and registers `personal_chat_id` on first contact.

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
- The requesting user must be a member of the budget those purchases belong to.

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
| User is not a member of the purchase's budget | `⛔ You don't have permission to delete those purchases.` |
| API or server error | `❌ Something went wrong. Please try again later.` |

**Sequence:**
1. Bot detects `/delete` with `reply_to_message` set
2. Calls `DELETE /purchases/by-message` with `{ telegramChatId, referencedMessageId, requestingTelegramUserId }`
3. On `200` → reads `deletedCount`; replies `"🗑 Purchase deleted."` (N=1) or `"🗑 N purchases deleted."` (N>1)
4. On `403` → replies with permission error
5. On `404` → replies with not-found error
6. On other error → replies with generic error

---

## Non-MVP Commands (Phase 5)

The following commands are not implemented in the MVP. They are listed here as a forward-looking specification for Phase 5.

---

### `/invite`

**Available in:** private chat, group chat  
**Phase:** Phase 5 — Shared Budgets

Invites another Telegram user to the caller's active budget as a contributor.

**Usage:**
```
/invite
```

After sending `/invite`, the bot prompts the user to share a contact using Telegram's native **Send Contact** UI. The bot then receives a `contact` update with the invited user's Telegram user ID and calls `POST /budgets/{id}/members`.

**Bot prompt:**
```
👥 Please share the contact of the person you want to invite.
Use the 📎 attachment button → Contact.
```

**Success reply:**
```
✅ @username has been added to budget "Family" as a contributor.
```

**Failure replies:**

| Situation | Reply |
|---|---|
| Caller is not a budget owner | `⛔ Only the budget owner can invite members.` |
| Contact has no Telegram account | `⚠️ That contact doesn't appear to have a Telegram account.` |
| User already a member | `⚠️ That user is already a member of this budget.` |

---

### `/setbudget`

**Available in:** private chat, group chat  
**Phase:** Phase 5 — Shared Budgets

Switches the active budget for the current chat. All subsequent purchases in this chat will be recorded under the selected budget.

**Usage:**
```
/setbudget
```

The bot replies with an inline keyboard listing all budgets the user belongs to. The user taps to select.

**Bot reply:**
```
📂 Select the active budget for this chat:

  [ Personal (USD) ]
  [ Family (EUR)   ]
```

**Success reply (after selection):**
```
✅ Active budget set to "Family" (EUR) for this chat.
```

**Failure replies:**

| Situation | Reply |
|---|---|
| User is not a member of the selected budget | `⛔ You don't have access to that budget.` |
| No budgets found for user | `⚠️ You have no budgets yet. Record a purchase first.` |
| API or server error | `❌ Something went wrong. Please try again later.` |

**Sequence:**
1. Bot detects `/setbudget`
2. Calls `GET /budgets` (future endpoint) to list budgets the user belongs to; presents inline keyboard
3. User taps a budget
4. Calls `PUT /chats/{telegramChatId}/active-budget` with `{ budgetId, requestingTelegramUserId }`
5. On `204` → replies with success message
6. On `403` → replies with permission error
7. On `404` → replies with not-found error
8. On other error → replies with generic error

---

### `/summary`

**Available in:** private chat, group chat  
**Phase:** Phase 5 — Reporting

Shows the spending summary for the active budget.

**Usage:**
```
/summary                  — current calendar month
/summary 2026-01          — specific month (YYYY-MM)
/summary 2026-01-01 2026-03-31  — custom date range (YYYY-MM-DD YYYY-MM-DD)
```

**Bot reply example:**
```
📊 Family budget — February 2026 (EUR)

  Food          €320.50   (12 purchases)
  Transport     €85.00    (4 purchases)
  Utilities     €150.00   (2 purchases)
  Other         €45.75    (3 purchases)
  ──────────────────────
  Total         €601.25   (21 purchases)
```

**Failure replies:**

| Situation | Reply |
|---|---|
| Invalid date format | `⚠️ Invalid date format. Use YYYY-MM or YYYY-MM-DD YYYY-MM-DD.` |
| No purchases in range | `ℹ️ No purchases recorded in that period.` |
| User has no active budget | `⚠️ You don't have an active budget. Send a purchase message to create one.` |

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
| `message` — any private chat message | Private chat only | Call `POST /users/ensure` with `personalChatId` to keep the user record current |
| `message` — `contact` update _(Phase 5)_ | Any chat | Process budget invitation |
| `callback_query` — budget selection _(Phase 5)_ | Any chat | Confirm active budget change |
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

**MVP command list (register immediately):**
```
start - Get started and learn how to use the bot
delete - Delete a purchase (reply to its message)
```

**Full command list (register after Phase 5):**
```
start - Get started and learn how to use the bot
delete - Delete a purchase (reply to its message)
invite - Invite someone to your shared budget
setbudget - Switch the active budget for this chat
summary - Show spending summary for the current month
export - Export purchases as a CSV file
```
