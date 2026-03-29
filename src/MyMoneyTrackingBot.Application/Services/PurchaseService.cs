using Microsoft.Extensions.Logging;
using Optional;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.DTOs;
using MyMoneyTrackingBot.Application.Exceptions;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Domain.ValueObjects;

namespace MyMoneyTrackingBot.Application.Services;

internal sealed class PurchaseService : IPurchaseService
{
    private readonly IUserRepository userRepository;
    private readonly IChatRepository chatRepository;
    private readonly IBudgetRepository budgetRepository;
    private readonly IPurchaseRepository purchaseRepository;
    private readonly ICategoryRepository categoryRepository;
    private readonly IPurchaseCategorizationService categorizationService;
    private readonly ICurrencyConverter currencyConverter;
    private readonly IUnitOfWork unitOfWork;
    private readonly ILogger<PurchaseService> logger;

    public PurchaseService(
        IUserRepository userRepository,
        IChatRepository chatRepository,
        IBudgetRepository budgetRepository,
        IPurchaseRepository purchaseRepository,
        ICategoryRepository categoryRepository,
        IPurchaseCategorizationService categorizationService,
        ICurrencyConverter currencyConverter,
        IUnitOfWork unitOfWork,
        ILogger<PurchaseService> logger)
    {
        this.userRepository = userRepository;
        this.chatRepository = chatRepository;
        this.budgetRepository = budgetRepository;
        this.purchaseRepository = purchaseRepository;
        this.categoryRepository = categoryRepository;
        this.categorizationService = categorizationService;
        this.currencyConverter = currencyConverter;
        this.unitOfWork = unitOfWork;
        this.logger = logger;
    }

    public async Task<PurchaseDto> RecordPurchase(
        long telegramUserId,
        long telegramChatId,
        bool isGroup,
        Option<string> chatTitle,
        decimal amount,
        string label,
        Option<string> comment,
        Option<string> currency,
        long telegramMessageId,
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

            var chat = await this.chatRepository.Upsert(
                telegramChatId: telegramChatId,
                isGroup: isGroup,
                title: chatTitle,
                activeBudgetId: Option.None<Guid>(),
                ct: ct);

            var budget = await EnsureActiveBudget(
                userId: user.Id,
                chatId: chat.Id,
                isGroup: isGroup,
                telegramChatId: telegramChatId,
                ct: ct);

            await this.EnsureBudgetMember(
                budgetId: budget.Id,
                userId: user.Id,
                ct: ct);

            using var budgetScope = this.logger.BeginScope(
                new Dictionary<string, object?> { ["BudgetId"] = budget.Id });

            var category = await this.categorizationService.CategorizePurchase(
                label: label,
                ct: ct);

            // Currency resolution: message currency → user default → budget currency (no conversion)
            var effectiveCurrency = currency.Match(
                some: c => c,
                none: () => user.DefaultCurrency.Match(
                    some: d => d,
                    none: () => budget.Currency));

            Option<decimal> originalAmount;
            Option<string> originalCurrency;
            decimal finalAmount;

            if (effectiveCurrency == budget.Currency)
            {
                finalAmount = amount;
                originalAmount = Option.None<decimal>();
                originalCurrency = Option.None<string>();
            }
            else
            {
                finalAmount = await this.currencyConverter.Convert(
                    amount: amount,
                    fromCurrency: effectiveCurrency,
                    toCurrency: budget.Currency,
                    ct: ct);
                originalAmount = amount.Some();
                originalCurrency = effectiveCurrency.Some();
            }

            var purchase = Purchase.Create(
                budgetId: budget.Id,
                userId: user.Id,
                chatId: chat.Id,
                categoryId: category.Id,
                amount: finalAmount,
                label: label,
                comment: comment,
                telegramMessageId: telegramMessageId,
                originalAmount: originalAmount,
                originalCurrency: originalCurrency);

            var savedPurchase = await this.purchaseRepository.Create(
                purchase: purchase,
                ct: ct);

            await this.unitOfWork.Commit(ct);

            return new PurchaseDto(
                Id: savedPurchase.Id,
                BudgetId: savedPurchase.BudgetId,
                UserId: savedPurchase.UserId,
                ChatId: savedPurchase.ChatId,
                CategoryId: savedPurchase.CategoryId,
                CategoryName: category.Name,
                Amount: savedPurchase.Amount,
                Currency: budget.Currency,
                Label: savedPurchase.Label,
                Comment: savedPurchase.Comment,
                OriginalAmount: savedPurchase.OriginalAmount,
                OriginalCurrency: savedPurchase.OriginalCurrency,
                TelegramMessageId: savedPurchase.TelegramMessageId,
                CreatedAt: savedPurchase.CreatedAt);
        }
        catch
        {
            await this.unitOfWork.Rollback(ct);
            throw;
        }
    }

    public async Task<IReadOnlyList<PurchaseDto>> DeletePurchaseByMessage(
        long telegramChatId,
        long referencedMessageId,
        long requestingTelegramUserId,
        bool isAdmin,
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

            var reference = new MessageReference(
                telegramChatId: telegramChatId,
                telegramMessageId: referencedMessageId);

            var purchases = await this.purchaseRepository.GetByMessageReference(
                reference: reference,
                ct: ct);

            if (purchases.Count == 0)
                throw new PurchaseNotFoundException(
                    telegramChatId: telegramChatId,
                    telegramMessageId: referencedMessageId);

            using var budgetScope = this.logger.BeginScope(
                new Dictionary<string, object?> { ["BudgetId"] = purchases[0].BudgetId });

            var isAuthor = purchases[0].UserId == requestingUser.Id;

            if (!isAuthor && !isAdmin)
                throw new ForbiddenException(
                    $"User {requestingTelegramUserId} is not the author of these purchases and is not an admin.");

            var budgetOption = await this.budgetRepository.GetById(
                id: purchases[0].BudgetId,
                ct: ct);

            var budget = budgetOption.Match(
                some: b => b,
                none: () => throw new InvalidOperationException($"Budget {purchases[0].BudgetId} not found."));

            var categoryIds = purchases.Select(p => p.CategoryId).Distinct().ToList();
            var categoryNames = new Dictionary<Guid, string>();
            foreach (var categoryId in categoryIds)
            {
                var categoryOption = await this.categoryRepository.GetById(
                    id: categoryId,
                    ct: ct);
                categoryNames[categoryId] = categoryOption.Match(
                    some: c => c.Name,
                    none: () => "Unknown");
            }

            await this.purchaseRepository.DeleteByMessageReference(
                reference: reference,
                ct: ct);

            await this.unitOfWork.Commit(ct);

            return purchases
                .Select(p => new PurchaseDto(
                    Id: p.Id,
                    BudgetId: p.BudgetId,
                    UserId: p.UserId,
                    ChatId: p.ChatId,
                    CategoryId: p.CategoryId,
                    CategoryName: categoryNames[p.CategoryId],
                    Amount: p.Amount,
                    Currency: budget.Currency,
                    Label: p.Label,
                    Comment: p.Comment,
                    OriginalAmount: p.OriginalAmount,
                    OriginalCurrency: p.OriginalCurrency,
                    TelegramMessageId: p.TelegramMessageId,
                    CreatedAt: p.CreatedAt))
                .ToList();
        }
        catch
        {
            await this.unitOfWork.Rollback(ct);
            throw;
        }
    }

    private async Task EnsureBudgetMember(
        Guid budgetId,
        Guid userId,
        CancellationToken ct)
    {
        var alreadyMember = await this.budgetRepository.IsMember(
            budgetId: budgetId,
            userId: userId,
            ct: ct);

        if (!alreadyMember)
        {
            var member = BudgetMember.CreateContributor(
                budgetId: budgetId,
                userId: userId);

            await this.budgetRepository.AddMember(
                member: member,
                ct: ct);
        }
    }

    private async Task<Budget> EnsureActiveBudget(
        Guid userId,
        Guid chatId,
        bool isGroup,
        long telegramChatId,
        CancellationToken ct)
    {
        var activeBudget = await this.budgetRepository.GetActiveBudgetForChat(
            chatId: chatId,
            ct: ct);

        return await activeBudget.Match(
            some: budget => Task.FromResult(budget),
            none: () => isGroup
                ? Task.FromException<Budget>(new GroupChatNoBudgetException(telegramChatId))
                : FindOrCreatePersonalBudgetAndLink(userId: userId, chatId: chatId, ct: ct));
    }

    private async Task<Budget> FindOrCreatePersonalBudgetAndLink(
        Guid userId,
        Guid chatId,
        CancellationToken ct)
    {
        var existingPersonal = await this.budgetRepository.GetPersonalBudgetForUser(
            userId: userId,
            ct: ct);

        var budget = await existingPersonal.Match(
            some: b => Task.FromResult(b),
            none: () => CreatePersonalBudget(userId: userId, ct: ct));

        await this.chatRepository.SetActiveBudget(
            chatId: chatId,
            budgetId: budget.Id,
            ct: ct);

        return budget;
    }

    private async Task<Budget> CreatePersonalBudget(
        Guid userId,
        CancellationToken ct)
    {
        var budget = Budget.CreatePersonal(ownerId: userId);

        var savedBudget = await this.budgetRepository.Create(
            budget: budget,
            ct: ct);

        var ownerMember = BudgetMember.CreateOwner(
            budgetId: savedBudget.Id,
            userId: userId);

        await this.budgetRepository.AddMember(
            member: ownerMember,
            ct: ct);

        return savedBudget;
    }
}
