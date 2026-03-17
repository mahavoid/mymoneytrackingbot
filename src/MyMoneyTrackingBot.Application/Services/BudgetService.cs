using Optional;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.DTOs;
using MyMoneyTrackingBot.Application.Exceptions;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;

namespace MyMoneyTrackingBot.Application.Services;

internal sealed class BudgetService : IBudgetService
{
    private readonly IUserRepository _userRepository;
    private readonly IChatRepository _chatRepository;
    private readonly IBudgetRepository _budgetRepository;
    private readonly IPurchaseRepository _purchaseRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public BudgetService(
        IUserRepository userRepository,
        IChatRepository chatRepository,
        IBudgetRepository budgetRepository,
        IPurchaseRepository purchaseRepository,
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _chatRepository = chatRepository;
        _budgetRepository = budgetRepository;
        _purchaseRepository = purchaseRepository;
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<BudgetDto> CreateBudgetAsync(
        long telegramUserId,
        string name,
        string currency,
        CancellationToken ct = default)
    {
        await _unitOfWork.BeginAsync(ct);
        try
        {
            var userOption = await _userRepository.GetByTelegramUserIdAsync(
                telegramUserId: telegramUserId,
                ct: ct);

            var user = userOption.Match(
                some: u => u,
                none: () => throw new UserNotFoundException(telegramUserId));

            var budget = Budget.Create(
                ownerId: user.Id,
                name: name,
                currency: currency);

            var savedBudget = await _budgetRepository.CreateAsync(
                budget: budget,
                ct: ct);

            var ownerMember = BudgetMember.CreateOwner(
                budgetId: savedBudget.Id,
                userId: user.Id);

            await _budgetRepository.AddMemberAsync(
                member: ownerMember,
                ct: ct);

            await _unitOfWork.CommitAsync(ct);

            return new BudgetDto(
                Id: savedBudget.Id,
                Name: savedBudget.Name,
                OwnerId: savedBudget.OwnerId,
                Currency: savedBudget.Currency,
                CreatedAt: savedBudget.CreatedAt);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> AddMemberAsync(
        Guid budgetId,
        long invitedTelegramUserId,
        long requestingTelegramUserId,
        CancellationToken ct = default)
    {
        await _unitOfWork.BeginAsync(ct);
        try
        {
            var requestingUserOption = await _userRepository.GetByTelegramUserIdAsync(
                telegramUserId: requestingTelegramUserId,
                ct: ct);

            var requestingUser = requestingUserOption.Match(
                some: u => u,
                none: () => throw new UserNotFoundException(requestingTelegramUserId));

            var budgetOption = await _budgetRepository.GetByIdAsync(
                id: budgetId,
                ct: ct);

            var budget = budgetOption.Match(
                some: b => b,
                none: () => throw new BudgetNotFoundException(budgetId));

            if (budget.OwnerId != requestingUser.Id)
                throw new ForbiddenException(
                    $"User {requestingTelegramUserId} is not the owner of budget {budgetId}.");

            var invitedUserOption = await _userRepository.GetByTelegramUserIdAsync(
                telegramUserId: invitedTelegramUserId,
                ct: ct);

            var invitedUser = await invitedUserOption.Match(
                some: u => Task.FromResult(u),
                none: () => CreateStubUserAsync(telegramUserId: invitedTelegramUserId, ct: ct));

            var alreadyMember = await _budgetRepository.IsMemberAsync(
                budgetId: budgetId,
                userId: invitedUser.Id,
                ct: ct);

            if (alreadyMember)
                throw new AlreadyMemberException(
                    budgetId: budgetId,
                    telegramUserId: invitedTelegramUserId);

            var contributorMember = BudgetMember.CreateContributor(
                budgetId: budgetId,
                userId: invitedUser.Id);

            await _budgetRepository.AddMemberAsync(
                member: contributorMember,
                ct: ct);

            await _unitOfWork.CommitAsync(ct);

            return true;
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<BudgetSummaryDto> GetBudgetSummaryAsync(
        Guid budgetId,
        long requestingTelegramUserId,
        Option<DateOnly> from,
        Option<DateOnly> to,
        CancellationToken ct = default)
    {
        await _unitOfWork.BeginAsync(ct);
        try
        {
            var requestingUserOption = await _userRepository.GetByTelegramUserIdAsync(
                telegramUserId: requestingTelegramUserId,
                ct: ct);

            var requestingUser = requestingUserOption.Match(
                some: u => u,
                none: () => throw new UserNotFoundException(requestingTelegramUserId));

            var budgetOption = await _budgetRepository.GetByIdAsync(
                id: budgetId,
                ct: ct);

            var budget = budgetOption.Match(
                some: b => b,
                none: () => throw new BudgetNotFoundException(budgetId));

            var isMember = await _budgetRepository.IsMemberAsync(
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

            var purchases = await _purchaseRepository.GetByBudgetAsync(
                budgetId: budgetId,
                from: fromUtc,
                to: toUtc,
                ct: ct);

            var systemCategories = await _categoryRepository.GetSystemCategoriesAsync(ct);
            var budgetCategories = await _categoryRepository.GetByBudgetAsync(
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

            await _unitOfWork.CommitAsync(ct);

            return result;
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    public async Task SetActiveBudgetForChatAsync(
        long telegramChatId,
        Guid budgetId,
        long requestingTelegramUserId,
        CancellationToken ct = default)
    {
        await _unitOfWork.BeginAsync(ct);
        try
        {
            var chatOption = await _chatRepository.GetByTelegramChatIdAsync(
                telegramChatId: telegramChatId,
                ct: ct);

            var chat = chatOption.Match(
                some: c => c,
                none: () => throw new ChatNotFoundException(telegramChatId));

            var requestingUserOption = await _userRepository.GetByTelegramUserIdAsync(
                telegramUserId: requestingTelegramUserId,
                ct: ct);

            var requestingUser = requestingUserOption.Match(
                some: u => u,
                none: () => throw new UserNotFoundException(requestingTelegramUserId));

            var budgetOption = await _budgetRepository.GetByIdAsync(
                id: budgetId,
                ct: ct);

            budgetOption.Match(
                some: _ => { },
                none: () => throw new BudgetNotFoundException(budgetId));

            var isMember = await _budgetRepository.IsMemberAsync(
                budgetId: budgetId,
                userId: requestingUser.Id,
                ct: ct);

            if (!isMember)
                throw new ForbiddenException(
                    $"User {requestingTelegramUserId} is not a member of budget {budgetId}.");

            await _chatRepository.SetActiveBudgetAsync(
                chatId: chat.Id,
                budgetId: budgetId,
                ct: ct);

            await _unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    private async Task<User> CreateStubUserAsync(
        long telegramUserId,
        CancellationToken ct)
    {
        return await _userRepository.UpsertAsync(
            telegramUserId: telegramUserId,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>(),
            ct: ct);
    }
}
