using Optional;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.DTOs;
using MyMoneyTrackingBot.Application.Exceptions;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;

namespace MyMoneyTrackingBot.Application.Services;

internal sealed class BudgetService : IBudgetService
{
    private readonly IUserRepository userRepository;
    private readonly IChatRepository chatRepository;
    private readonly IBudgetRepository budgetRepository;
    private readonly IPurchaseRepository purchaseRepository;
    private readonly ICategoryRepository categoryRepository;
    private readonly IUnitOfWork unitOfWork;

    public BudgetService(
        IUserRepository userRepository,
        IChatRepository chatRepository,
        IBudgetRepository budgetRepository,
        IPurchaseRepository purchaseRepository,
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork)
    {
        this.userRepository = userRepository;
        this.chatRepository = chatRepository;
        this.budgetRepository = budgetRepository;
        this.purchaseRepository = purchaseRepository;
        this.categoryRepository = categoryRepository;
        this.unitOfWork = unitOfWork;
    }

    public async Task<BudgetDto> CreateBudget(
        long telegramUserId,
        string name,
        string currency,
        bool isPersonal,
        CancellationToken ct = default)
    {
        await this.unitOfWork.Begin(ct);
        try
        {
            var userOption = await userRepository.GetByTelegramUserId(
                telegramUserId: telegramUserId,
                ct: ct);

            var user = userOption.Match(
                some: u => u,
                none: () => throw new UserNotFoundException(telegramUserId));

            var budget = Budget.Create(
                ownerId: user.Id,
                name: name,
                currency: currency,
                isPersonal: isPersonal);

            var savedBudget = await this.budgetRepository.Create(
                budget: budget,
                ct: ct);

            var ownerMember = BudgetMember.CreateOwner(
                budgetId: savedBudget.Id,
                userId: user.Id);

            await this.budgetRepository.AddMember(
                member: ownerMember,
                ct: ct);

            await this.unitOfWork.Commit(ct);

            return new BudgetDto(
                Id: savedBudget.Id,
                Name: savedBudget.Name,
                OwnerId: savedBudget.OwnerId,
                Currency: savedBudget.Currency,
                CreatedAt: savedBudget.CreatedAt);
        }
        catch
        {
            await this.unitOfWork.Rollback(ct);
            throw;
        }
    }

    public async Task<BudgetSummaryDto> GetBudgetSummary(
        Guid budgetId,
        long requestingTelegramUserId,
        Option<DateOnly> from,
        Option<DateOnly> to,
        CancellationToken ct = default)
    {
        await this.unitOfWork.Begin(ct);
        try
        {
            var requestingUserOption = await this.userRepository.GetByTelegramUserId(
                telegramUserId: requestingTelegramUserId,
                ct: ct);

            var requestingUser = requestingUserOption.Match(
                some: u => u,
                none: () => throw new UserNotFoundException(requestingTelegramUserId));

            var budgetOption = await this.budgetRepository.GetById(
                id: budgetId,
                ct: ct);

            var budget = budgetOption.Match(
                some: b => b,
                none: () => throw new BudgetNotFoundException(budgetId));

            var isMember = await this.budgetRepository.IsMember(
                budgetId: budgetId,
                userId: requestingUser.Id,
                ct: ct);

            if (!isMember)
                throw new ForbiddenException(
                    $"User {requestingTelegramUserId} is not a member of budget {budgetId}.");

            var fromUtc = from.Match(
                some: d => (DateTimeOffset?)d.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                none: () => null);

            var toUtc = to.Match(
                some: d => (DateTimeOffset?)d.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                none: () => null);

            var purchases = await this.purchaseRepository.GetByBudget(
                budgetId: budgetId,
                from: fromUtc,
                to: toUtc,
                ct: ct);

            var systemCategories = await this.categoryRepository.GetSystemCategories(ct);
            var budgetCategories = await this.categoryRepository.GetByBudget(
                budgetId: budgetId,
                ct: ct);

            var categoryLookup = systemCategories
                .Concat(budgetCategories)
                .ToDictionary(
                    keySelector: c => c.Id,
                    elementSelector: c => c.Name);

            var categoryGroups = purchases
                .GroupBy(p => p.CategoryId)
                .Select(g => new CategorySummaryDto(
                    CategoryId: g.Key,
                    CategoryName: categoryLookup.GetValueOrDefault(g.Key, "Unknown"),
                    TotalAmount: g.Sum(p => p.Amount),
                    PurchaseCount: g.Count()))
                .OrderByDescending(c => c.TotalAmount)
                .ToList();

            var result = new BudgetSummaryDto(
                BudgetId: budgetId,
                Currency: budget.Currency,
                TotalAmount: purchases.Sum(p => p.Amount),
                From: from,
                To: to,
                Categories: categoryGroups);

            await this.unitOfWork.Commit(ct);

            return result;
        }
        catch
        {
            await this.unitOfWork.Rollback(ct);
            throw;
        }
    }

    public async Task SetActiveBudgetForChat(
        long telegramChatId,
        Guid budgetId,
        long requestingTelegramUserId,
        bool isGroup,
        Option<string> title,
        CancellationToken ct = default)
    {
        await this.unitOfWork.Begin(ct);
        try
        {
            var chat = await this.chatRepository.Upsert(
                telegramChatId: telegramChatId,
                isGroup: isGroup,
                title: title,
                activeBudgetId: Option.None<Guid>(),
                ct: ct);

            var requestingUserOption = await this.userRepository.GetByTelegramUserId(
                telegramUserId: requestingTelegramUserId,
                ct: ct);

            var requestingUser = requestingUserOption.Match(
                some: u => u,
                none: () => throw new UserNotFoundException(requestingTelegramUserId));

            var budgetOption = await this.budgetRepository.GetById(
                id: budgetId,
                ct: ct);

            var budget = budgetOption.Match(
                some: b => b,
                none: () => throw new BudgetNotFoundException(budgetId));

            var isMember = await this.budgetRepository.IsMember(
                budgetId: budgetId,
                userId: requestingUser.Id,
                ct: ct);

            if (!isMember)
                throw new ForbiddenException(
                    $"User {requestingTelegramUserId} is not a member of budget {budgetId}.");

            if (chat.IsGroup && budget.IsPersonal)
                throw new BudgetTypeMismatchException(
                    $"Personal budget '{budget.Name}' cannot be assigned to a group chat.");

            if (!chat.IsGroup && !budget.IsPersonal)
                throw new BudgetTypeMismatchException(
                    $"Shared budget '{budget.Name}' cannot be assigned to a private chat.");

            await this.chatRepository.SetActiveBudget(
                chatId: chat.Id,
                budgetId: budgetId,
                ct: ct);

            await this.unitOfWork.Commit(ct);
        }
        catch
        {
            await this.unitOfWork.Rollback(ct);
            throw;
        }
    }

    public async Task<IReadOnlyList<BudgetDto>> GetBudgetsForUser(
        long telegramUserId,
        CancellationToken ct = default)
    {
        await this.unitOfWork.Begin(ct);
        try
        {
            var userOption = await this.userRepository.GetByTelegramUserId(
                telegramUserId: telegramUserId,
                ct: ct);

            var user = userOption.Match(
                some: u => u,
                none: () => throw new UserNotFoundException(telegramUserId));

            var budgets = await this.budgetRepository.GetByUser(
                userId: user.Id,
                ct: ct);

            await this.unitOfWork.Commit(ct);

            return budgets
                .Select(b => new BudgetDto(
                    Id: b.Id,
                    Name: b.Name,
                    OwnerId: b.OwnerId,
                    Currency: b.Currency,
                    CreatedAt: b.CreatedAt))
                .ToList();
        }
        catch
        {
            await this.unitOfWork.Rollback(ct);
            throw;
        }
    }

}
