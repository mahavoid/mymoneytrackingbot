using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Optional;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.Exceptions;
using MyMoneyTrackingBot.Application.Services;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Domain.ValueObjects;

namespace MyMoneyTrackingBot.Application.Tests.Services;

public sealed class PurchaseServiceTests
{
    private readonly IUserRepository userRepository = Substitute.For<IUserRepository>();
    private readonly IChatRepository chatRepository = Substitute.For<IChatRepository>();
    private readonly IBudgetRepository budgetRepository = Substitute.For<IBudgetRepository>();
    private readonly IPurchaseRepository purchaseRepository = Substitute.For<IPurchaseRepository>();
    private readonly ICategoryRepository categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IPurchaseCategorizationService categorizationService = Substitute.For<IPurchaseCategorizationService>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly PurchaseService sut;

    private static readonly User DefaultUser = User.Create(
        telegramUserId: 100L,
        telegramUsername: Option.None<string>(),
        personalChatId: Option.None<long>());

    private static readonly Chat DefaultChat = Chat.Create(
        telegramChatId: 999L,
        isGroup: false,
        title: Option.None<string>());

    private static readonly Category FoodCategory = Category.CreateSystem(
        name: "Food",
        keywords: ["groceries", "food"]);

    private static readonly Budget DefaultBudget = Budget.Create(
        ownerId: DefaultUser.Id,
        name: "Personal",
        currency: "EUR");

    public PurchaseServiceTests()
    {
        sut = new PurchaseService(
            userRepository: userRepository,
            chatRepository: chatRepository,
            budgetRepository: budgetRepository,
            purchaseRepository: purchaseRepository,
            categoryRepository: categoryRepository,
            categorizationService: categorizationService,
            unitOfWork: unitOfWork);

        userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultUser.Some());

        chatRepository
            .Upsert(
                telegramChatId: Arg.Any<long>(),
                isGroup: Arg.Any<bool>(),
                title: Arg.Any<Option<string>>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultChat);

        budgetRepository
            .GetActiveBudgetForChat(
                chatId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultBudget.Some());

        categorizationService
            .CategorizePurchase(
                label: Arg.Any<string>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(FoodCategory);

        purchaseRepository
            .Create(
                purchase: Arg.Any<Purchase>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Purchase>());

        IReadOnlyList<Purchase> emptyPurchases = [];
        purchaseRepository
            .GetByMessageReference(
                reference: Arg.Any<MessageReference>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(emptyPurchases);
    }

    // ── RecordPurchase ────────────────────────────────────────────────────

    [Fact]
    public async Task RecordPurchase_ReturnsPurchaseDto_WhenActiveBudgetExists()
    {
        var result = await sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            telegramMessageId: 42L);

        Assert.Equal(500m, result.Amount);
        Assert.Equal("groceries", result.Label);
        Assert.Equal("Food", result.CategoryName);
        Assert.Equal(DefaultBudget.Currency, result.Currency);
        Assert.Equal(DefaultBudget.Id, result.BudgetId);
    }

    [Fact]
    public async Task RecordPurchase_BeginsAndCommitsTransaction()
    {
        await sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            telegramMessageId: 42L);

        await unitOfWork.Received(1).Begin(Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).Commit(Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().Rollback(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_AutoCreatesPersonalBudget_WhenNoActiveBudgetAndNoPersonalBudget()
    {
        budgetRepository
            .GetActiveBudgetForChat(
                chatId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());
        budgetRepository
            .GetPersonalBudgetForUser(
                userId: DefaultUser.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());
        budgetRepository
            .Create(
                budget: Arg.Any<Budget>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Budget>());

        await sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            telegramMessageId: 42L);

        await budgetRepository.Received(1).Create(
            budget: Arg.Is<Budget>(b =>
                b.OwnerId == DefaultUser.Id && b.Name == Budget.DefaultPersonalName),
            ct: Arg.Any<CancellationToken>());
        await chatRepository.Received(1).SetActiveBudget(
            chatId: DefaultChat.Id,
            budgetId: Arg.Any<Guid>(),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_ReusesPersonalBudget_WhenNoActiveBudgetButPersonalBudgetExists()
    {
        var personalBudget = Budget.CreatePersonal(ownerId: DefaultUser.Id);
        budgetRepository
            .GetActiveBudgetForChat(
                chatId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());
        budgetRepository
            .GetPersonalBudgetForUser(
                userId: DefaultUser.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(personalBudget.Some());

        await sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            telegramMessageId: 42L);

        await budgetRepository.DidNotReceive().Create(
            budget: Arg.Any<Budget>(),
            ct: Arg.Any<CancellationToken>());
        await chatRepository.Received(1).SetActiveBudget(
            chatId: DefaultChat.Id,
            budgetId: personalBudget.Id,
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_ThrowsUserNotFoundException_WhenUserNotFound()
    {
        userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        await Assert.ThrowsAsync<UserNotFoundException>(() =>
            sut.RecordPurchase(
                telegramUserId: 100L,
                telegramChatId: 999L,
                isGroup: false,
                chatTitle: Option.None<string>(),
                amount: 500m,
                label: "groceries",
                comment: Option.None<string>(),
                telegramMessageId: 42L));
    }

    [Fact]
    public async Task RecordPurchase_RollsBack_WhenExceptionOccurs()
    {
        purchaseRepository
            .Create(
                purchase: Arg.Any<Purchase>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("db error"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.RecordPurchase(
                telegramUserId: 100L,
                telegramChatId: 999L,
                isGroup: false,
                chatTitle: Option.None<string>(),
                amount: 500m,
                label: "groceries",
                comment: Option.None<string>(),
                telegramMessageId: 42L));

        await unitOfWork.Received(1).Rollback(Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().Commit(Arg.Any<CancellationToken>());
    }

    // ── DeletePurchaseByMessage ──────────────────────────────────────────

    [Fact]
    public async Task DeletePurchaseByMessage_ReturnsDeletedCount_WhenMemberAndPurchasesExist()
    {
        var purchase = BuildPurchase(
            userId: DefaultUser.Id,
            chatId: DefaultChat.Id,
            budgetId: DefaultBudget.Id);
        IReadOnlyList<Purchase> purchases = [purchase];
        purchaseRepository
            .GetByMessageReference(
                reference: Arg.Any<MessageReference>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(purchases);
        budgetRepository
            .IsMember(
                budgetId: DefaultBudget.Id,
                userId: DefaultUser.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(true);
        purchaseRepository
            .DeleteByMessageReference(
                reference: Arg.Any<MessageReference>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(1);

        var count = await sut.DeletePurchaseByMessage(
            telegramChatId: 999L,
            referencedMessageId: 42L,
            requestingTelegramUserId: 100L);

        Assert.Equal(1, count);
    }

    [Fact]
    public async Task DeletePurchaseByMessage_ThrowsUserNotFoundException_WhenUserNotFound()
    {
        userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        await Assert.ThrowsAsync<UserNotFoundException>(() =>
            sut.DeletePurchaseByMessage(
                telegramChatId: 999L,
                referencedMessageId: 42L,
                requestingTelegramUserId: 100L));
    }

    [Fact]
    public async Task DeletePurchaseByMessage_ThrowsPurchaseNotFoundException_WhenNoPurchasesExist()
    {
        // constructor default: GetByMessageReference returns empty list
        await Assert.ThrowsAsync<PurchaseNotFoundException>(() =>
            sut.DeletePurchaseByMessage(
                telegramChatId: 999L,
                referencedMessageId: 42L,
                requestingTelegramUserId: 100L));
    }

    [Fact]
    public async Task DeletePurchaseByMessage_ThrowsForbiddenException_WhenNotBudgetMember()
    {
        var purchase = BuildPurchase(
            userId: DefaultUser.Id,
            chatId: DefaultChat.Id,
            budgetId: DefaultBudget.Id);
        IReadOnlyList<Purchase> purchases = [purchase];
        purchaseRepository
            .GetByMessageReference(
                reference: Arg.Any<MessageReference>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(purchases);
        budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(false);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            sut.DeletePurchaseByMessage(
                telegramChatId: 999L,
                referencedMessageId: 42L,
                requestingTelegramUserId: 100L));
    }

    private static Purchase BuildPurchase(Guid userId, Guid chatId, Guid budgetId) =>
        Purchase.Create(
            budgetId: budgetId,
            userId: userId,
            chatId: chatId,
            categoryId: FoodCategory.Id,
            amount: 100m,
            label: "groceries",
            comment: Option.None<string>(),
            telegramMessageId: 42L);
}
