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
    private readonly IUserRepository _userRepository;
    private readonly IChatRepository _chatRepository;
    private readonly IBudgetRepository _budgetRepository;
    private readonly IPurchaseRepository _purchaseRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IPurchaseCategorizationService _categorizationService;
    private readonly IUnitOfWork _unitOfWork;

    public PurchaseService(
        IUserRepository userRepository,
        IChatRepository chatRepository,
        IBudgetRepository budgetRepository,
        IPurchaseRepository purchaseRepository,
        ICategoryRepository categoryRepository,
        IPurchaseCategorizationService categorizationService,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _chatRepository = chatRepository;
        _budgetRepository = budgetRepository;
        _purchaseRepository = purchaseRepository;
        _categoryRepository = categoryRepository;
        _categorizationService = categorizationService;
        _unitOfWork = unitOfWork;
    }

    public async Task<PurchaseDto> RecordPurchaseAsync(
        long telegramUserId,
        long telegramChatId,
        bool isGroup,
        Option<string> chatTitle,
        decimal amount,
        string label,
        Option<string> comment,
        long telegramMessageId,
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

            var chat = await _chatRepository.UpsertAsync(
                telegramChatId: telegramChatId,
                isGroup: isGroup,
                title: chatTitle,
                ct: ct);

            var budget = await EnsureActiveBudgetAsync(
                userId: user.Id,
                chatId: chat.Id,
                ct: ct);

            var category = await _categorizationService.CategorizePurchaseAsync(
                label: label,
                ct: ct);

            var purchase = Purchase.Create(
                budgetId: budget.Id,
                userId: user.Id,
                chatId: chat.Id,
                categoryId: category.Id,
                amount: amount,
                label: label,
                comment: comment,
                telegramMessageId: telegramMessageId);

            var savedPurchase = await _purchaseRepository.CreateAsync(
                purchase: purchase,
                ct: ct);

            await _unitOfWork.CommitAsync(ct);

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
                TelegramMessageId: savedPurchase.TelegramMessageId,
                CreatedAt: savedPurchase.CreatedAt);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<int> DeletePurchaseByMessageAsync(
        long telegramChatId,
        long referencedMessageId,
        long requestingTelegramUserId,
        CancellationToken ct = default)
    {
        var requestingUser = await _userRepository.GetByTelegramUserIdAsync(
            telegramUserId: requestingTelegramUserId,
            ct: ct);

        var userId = requestingUser.Match(
            some: u => u.Id,
            none: () => throw new UserNotFoundException(requestingTelegramUserId));

        var reference = new MessageReference(
            telegramChatId: telegramChatId,
            telegramMessageId: referencedMessageId);

        var purchases = await _purchaseRepository.GetByMessageReferenceAsync(
            reference: reference,
            ct: ct);

        if (purchases.Count == 0)
            throw new PurchaseNotFoundException(
                telegramChatId: telegramChatId,
                telegramMessageId: referencedMessageId);

        var budgetId = purchases[0].BudgetId;
        var isMember = await _budgetRepository.IsMemberAsync(
            budgetId: budgetId,
            userId: userId,
            ct: ct);

        if (!isMember)
            throw new ForbiddenException(
                $"User {requestingTelegramUserId} is not a member of budget {budgetId}.");

        return await _purchaseRepository.DeleteByMessageReferenceAsync(
            reference: reference,
            ct: ct);
    }

    private async Task<Budget> EnsureActiveBudgetAsync(
        Guid userId,
        Guid chatId,
        CancellationToken ct)
    {
        var activeBudget = await _budgetRepository.GetActiveBudgetForChatAsync(
            chatId: chatId,
            ct: ct);

        return await activeBudget.Match(
            some: budget => Task.FromResult(budget),
            none: () => FindOrCreatePersonalBudgetAndLinkAsync(userId: userId, chatId: chatId, ct: ct));
    }

    private async Task<Budget> FindOrCreatePersonalBudgetAndLinkAsync(
        Guid userId,
        Guid chatId,
        CancellationToken ct)
    {
        var existingPersonal = await _budgetRepository.GetPersonalBudgetForUserAsync(
            userId: userId,
            ct: ct);

        var budget = await existingPersonal.Match(
            some: b => Task.FromResult(b),
            none: () => CreatePersonalBudgetAsync(userId: userId, ct: ct));

        await _chatRepository.SetActiveBudgetAsync(
            chatId: chatId,
            budgetId: budget.Id,
            ct: ct);

        return budget;
    }

    private async Task<Budget> CreatePersonalBudgetAsync(
        Guid userId,
        CancellationToken ct)
    {
        var budget = Budget.CreatePersonal(ownerId: userId);

        var savedBudget = await _budgetRepository.CreateAsync(
            budget: budget,
            ct: ct);

        var ownerMember = BudgetMember.CreateOwner(
            budgetId: savedBudget.Id,
            userId: userId);

        await _budgetRepository.AddMemberAsync(
            member: ownerMember,
            ct: ct);

        return savedBudget;
    }
}
