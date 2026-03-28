using Optional;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.Exceptions;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Domain.ValueObjects;

namespace MyMoneyTrackingBot.Infrastructure.Stubs;

/// <summary>
/// Shared in-memory data store used by all stub repositories.
/// Registered as Singleton so data persists across requests.
/// </summary>
public sealed class StubDataStore
{
    public Dictionary<long, User> Users { get; } = new();
    public Dictionary<long, Chat> Chats { get; } = new();
    public Dictionary<Guid, Budget> Budgets { get; } = new();
    public List<BudgetMember> Members { get; } = new();
    public List<Purchase> Purchases { get; } = new();
    public Dictionary<Guid, Guid> ChatActiveBudgets { get; } = new(); // chatId → budgetId

    public IReadOnlyList<Category> SystemCategories { get; } =
    [
        Category.CreateSystem("Food & Drink", ["food", "coffee", "restaurant", "cafe", "lunch", "dinner", "drink"]),
        Category.CreateSystem("Transport", ["taxi", "bus", "metro", "train", "uber", "transport", "fuel"]),
        Category.CreateSystem("Shopping", ["shop", "store", "amazon", "mall", "clothes"]),
        Category.CreateSystem("Other", []),
    ];

    public Category OtherCategory => SystemCategories[^1];
}

public sealed class StubUnitOfWork : IUnitOfWork
{
    public Task Begin(CancellationToken ct = default) => Task.CompletedTask;
    public Task Commit(CancellationToken ct = default) => Task.CompletedTask;
    public Task Rollback(CancellationToken ct = default) => Task.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

public sealed class StubUserRepository(StubDataStore store) : IUserRepository
{
    public Task<Option<User>> GetByTelegramUserId(long telegramUserId, CancellationToken ct = default) =>
        Task.FromResult(store.Users.TryGetValue(telegramUserId, out var user)
            ? user.Some()
            : Option.None<User>());

    public Task<User> Upsert(
        long telegramUserId,
        Option<string> telegramUsername,
        Option<long> personalChatId,
        CancellationToken ct = default)
    {
        if (!store.Users.TryGetValue(telegramUserId, out var user))
        {
            user = User.Create(telegramUserId, telegramUsername, personalChatId);
            store.Users[telegramUserId] = user;
        }

        return Task.FromResult(user);
    }

    public Task SetDefaultCurrency(
        long telegramUserId,
        string currency,
        CancellationToken ct = default)
    {
        if (store.Users.TryGetValue(telegramUserId, out var existing))
        {
            store.Users[telegramUserId] = User.Reconstitute(
                id: existing.Id,
                telegramUserId: existing.TelegramUserId,
                telegramUsername: existing.TelegramUsername.Match(some: v => (string?)v, none: () => null),
                personalChatId: existing.PersonalChatId.Match(some: v => (long?)v, none: () => null),
                createdAt: existing.CreatedAt,
                defaultCurrency: currency);
        }

        return Task.CompletedTask;
    }
}

public sealed class StubChatRepository(StubDataStore store) : IChatRepository
{
    public Task<Chat> Upsert(
        long telegramChatId,
        bool isGroup,
        Option<string> title,
        Option<Guid> activeBudgetId,
        CancellationToken ct = default)
    {
        if (!store.Chats.TryGetValue(telegramChatId, out var chat))
        {
            chat = Chat.Create(
                telegramChatId: telegramChatId,
                isGroup: isGroup,
                title: title,
                activeBudgetId: activeBudgetId);
            store.Chats[telegramChatId] = chat;
        }

        return Task.FromResult(chat);
    }

    public Task<Option<Chat>> GetByTelegramChatId(long telegramChatId, CancellationToken ct = default) =>
        Task.FromResult(store.Chats.TryGetValue(telegramChatId, out var chat)
            ? chat.Some()
            : Option.None<Chat>());

    public Task SetActiveBudget(Guid chatId, Guid budgetId, CancellationToken ct = default)
    {
        store.ChatActiveBudgets[chatId] = budgetId;
        return Task.CompletedTask;
    }
}

public sealed class StubBudgetRepository(StubDataStore store) : IBudgetRepository
{
    public Task<Option<Budget>> GetById(Guid id, CancellationToken ct = default) =>
        Task.FromResult(store.Budgets.TryGetValue(id, out var budget)
            ? budget.Some()
            : Option.None<Budget>());

    public Task<Option<Budget>> GetActiveBudgetForChat(Guid chatId, CancellationToken ct = default)
    {
        if (store.ChatActiveBudgets.TryGetValue(chatId, out var budgetId) &&
            store.Budgets.TryGetValue(budgetId, out var budget))
            return Task.FromResult(budget.Some());

        return Task.FromResult(Option.None<Budget>());
    }

    public Task<Option<Budget>> GetPersonalBudgetForUser(Guid userId, CancellationToken ct = default)
    {
        var personal = store.Budgets.Values
            .FirstOrDefault(b => b.OwnerId == userId && b.IsPersonal);
        return Task.FromResult(personal is not null ? personal.Some() : Option.None<Budget>());
    }

    public Task<Budget> Create(Budget budget, CancellationToken ct = default)
    {
        store.Budgets[budget.Id] = budget;
        return Task.FromResult(budget);
    }

    public Task AddMember(BudgetMember member, CancellationToken ct = default)
    {
        store.Members.Add(member);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<BudgetMember>> GetMembers(Guid budgetId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<BudgetMember>>(
            store.Members.Where(m => m.BudgetId == budgetId).ToList());

    public Task<bool> IsMember(Guid budgetId, Guid userId, CancellationToken ct = default) =>
        Task.FromResult(store.Members.Any(m => m.BudgetId == budgetId && m.UserId == userId));

    public Task<IReadOnlyList<Budget>> GetByUser(Guid userId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Budget>>(
            store.Members
                .Where(m => m.UserId == userId)
                .Select(m => store.Budgets.TryGetValue(m.BudgetId, out var b) ? b : null)
                .OfType<Budget>()
                .ToList());
}

public sealed class StubPurchaseRepository(StubDataStore store) : IPurchaseRepository
{
    public Task<Purchase> Create(Purchase purchase, CancellationToken ct = default)
    {
        store.Purchases.Add(purchase);
        return Task.FromResult(purchase);
    }

    public Task<IReadOnlyList<Purchase>> GetByMessageReference(
        MessageReference reference,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Purchase>>(
            store.Purchases
                .Where(p => p.TelegramMessageId == reference.TelegramMessageId)
                .ToList());

    public Task<int> DeleteByMessageReference(
        MessageReference reference,
        CancellationToken ct = default)
    {
        var toDelete = store.Purchases
            .Where(p => p.TelegramMessageId == reference.TelegramMessageId)
            .ToList();
        foreach (var p in toDelete) store.Purchases.Remove(p);
        return Task.FromResult(toDelete.Count);
    }

    public Task<IReadOnlyList<Purchase>> GetByBudget(
        Guid budgetId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Purchase>>(
            store.Purchases
                .Where(p => p.BudgetId == budgetId &&
                            (from == null || p.CreatedAt >= from) &&
                            (to == null || p.CreatedAt <= to))
                .ToList());

    public Task<bool> Delete(Guid id, CancellationToken ct = default)
    {
        var purchase = store.Purchases.FirstOrDefault(p => p.Id == id);
        if (purchase is null) return Task.FromResult(false);
        store.Purchases.Remove(purchase);
        return Task.FromResult(true);
    }
}

public sealed class StubCategoryRepository(StubDataStore store) : ICategoryRepository
{
    public Task<IReadOnlyList<Category>> GetSystemCategories(CancellationToken ct = default) =>
        Task.FromResult(store.SystemCategories);

    public Task<IReadOnlyList<Category>> GetByBudget(Guid budgetId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Category>>(Array.Empty<Category>());

    public Task<Option<Category>> GetById(Guid id, CancellationToken ct = default)
    {
        var category = store.SystemCategories.FirstOrDefault(c => c.Id == id);
        return Task.FromResult(category is not null ? category.Some() : Option.None<Category>());
    }
}

public sealed class StubPurchaseCategorizationService(StubDataStore store) : IPurchaseCategorizationService
{
    public Task<Category> CategorizePurchase(string label, CancellationToken ct = default)
    {
        var lower = label.ToLowerInvariant();
        var matched = store.SystemCategories.FirstOrDefault(c => c.Keywords.Any(lower.Contains));
        return Task.FromResult(matched ?? store.OtherCategory);
    }
}

public sealed class StubCurrencyConverter : ICurrencyConverter
{
    private readonly Dictionary<(string From, string To), decimal> rates = new();
    private readonly HashSet<string> unsupportedCurrencies = new();

    public void SetRate(string from, string to, decimal rate) =>
        this.rates[(from, to)] = rate;

    public void MarkUnsupported(string currency) =>
        this.unsupportedCurrencies.Add(currency);

    public Task<decimal> Convert(
        decimal amount,
        string fromCurrency,
        string toCurrency,
        CancellationToken ct = default)
    {
        if (this.unsupportedCurrencies.Contains(fromCurrency))
            throw new UnsupportedCurrencyException(fromCurrency);

        if (this.unsupportedCurrencies.Contains(toCurrency))
            throw new UnsupportedCurrencyException(toCurrency);

        if (fromCurrency == toCurrency)
            return Task.FromResult(amount);

        if (this.rates.TryGetValue((fromCurrency, toCurrency), out var rate))
            return Task.FromResult(amount * rate);

        throw new InvalidOperationException(
            $"No rate configured in StubCurrencyConverter for {fromCurrency} → {toCurrency}.");
    }
}

public sealed class StubExchangeRateCacheRepository : IExchangeRateCacheRepository
{
    private readonly Dictionary<(string BaseCurrency, string TargetCurrency), ExchangeRateCacheEntry> cache = new();

    public Task<ExchangeRateCacheEntry?> GetRate(
        string baseCurrency,
        string targetCurrency,
        CancellationToken ct = default)
    {
        this.cache.TryGetValue((baseCurrency, targetCurrency), out var entry);
        return Task.FromResult(entry);
    }

    public Task Insert(
        ExchangeRateCacheEntry entry,
        CancellationToken ct = default)
    {
        this.cache[(entry.BaseCurrency, entry.TargetCurrency)] = entry;
        return Task.CompletedTask;
    }
}
