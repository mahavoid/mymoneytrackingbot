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

    public async Task<PurchaseDto> RecordPurchase(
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
        await _unitOfWork.Begin(ct);
        try
        {
            var userOption = await _userRepository.GetByTelegramUserId(
                telegramUserId: telegramUserId,
                ct: ct);

            var user = userOption.Match(
                some: u => u,
                none: () => throw new UserNotFoundException(telegramUserId));

            var chat = await _chatRepository.Upsert(
                telegramChatId: telegramChatId,
                isGroup: isGroup,
                title: chatTitle,
                ct: ct);

            var budget = await EnsureActiveBudget(
                userId: user.Id,
                chatId: chat.Id,
                ct: ct);

            var category = await _categorizationService.CategorizePurchase(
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

            var savedPurchase = await _purchaseRepository.Create(
                purchase: purchase,
                ct: ct);

            await _unitOfWork.Commit(ct);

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
            await _unitOfWork.Rollback(ct);
            throw;
        }
    }

    public async Task<int> DeletePurchaseByMessage(
        long telegramChatId,
        long referencedMessageId,
        long requestingTelegramUserId,
        CancellationToken ct = default)
    {
        var requestingUser = await _userRepository.GetByTelegramUserId(
            telegramUserId: requestingTelegramUserId,
            ct: ct);

        var userId = requestingUser.Match(
            some: u => u.Id,
            none: () => throw new UserNotFoundException(requestingTelegramUserId));

        var reference = new MessageReference(
            telegramChatId: telegramChatId,
            telegramMessageId: referencedMessageId);

        var purchases = await _purchaseRepository.GetByMessageReference(
            reference: reference,
            ct: ct);

        if (purchases.Count == 0)
            throw new PurchaseNotFoundException(
                telegramChatId: telegramChatId,
                telegramMessageId: referencedMessageId);

        var budgetId = purchases[0].BudgetId;
        var isMember = await _budgetRepository.IsMember(
            budgetId: budgetId,
            userId: userId,
            ct: ct);

        if (!isMember)
            throw new ForbiddenException(
                $"User {requestingTelegramUserId} is not a member of budget {budgetId}.");

        return await _purchaseRepository.DeleteByMessageReference(
            reference: reference,
            ct: ct);
    }

    private async Task<Budget> EnsureActiveBudget(
        Guid userId,
        Guid chatId,
        CancellationToken ct)
    {
        var activeBudget = await _budgetRepository.GetActiveBudgetForChat(
            chatId: chatId,
            ct: ct);

        return await activeBudget.Match(
            some: budget => Task.FromResult(budget),
            none: () => FindOrCreatePersonalBudgetAndLink(userId: userId, chatId: chatId, ct: ct));
    }

    private async Task<Budget> FindOrCreatePersonalBudgetAndLink(
        Guid userId,
        Guid chatId,
        CancellationToken ct)
    {
        var existingPersonal = await _budgetRepository.GetPersonalBudgetForUser(
            userId: userId,
            ct: ct);

        var budget = await existingPersonal.Match(
            some: b => Task.FromResult(b),
            none: () => CreatePersonalBudget(userId: userId, ct: ct));

        await _chatRepository.SetActiveBudget(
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

        var savedBudget = await _budgetRepository.Create(
            budget: budget,
            ct: ct);

        var ownerMember = BudgetMember.CreateOwner(
            budgetId: savedBudget.Id,
            userId: userId);

        await _budgetRepository.AddMember(
            member: ownerMember,
            ct: ct);

        return savedBudget;
    }
}
