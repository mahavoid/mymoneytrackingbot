using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Optional;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.Exceptions;
using MyMoneyTrackingBot.Application.Services;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;

namespace MyMoneyTrackingBot.Application.Tests.Services;

public sealed class BudgetServiceTests
{
    private readonly IUserRepository userRepository = Substitute.For<IUserRepository>();
    private readonly IChatRepository chatRepository = Substitute.For<IChatRepository>();
    private readonly IBudgetRepository budgetRepository = Substitute.For<IBudgetRepository>();
    private readonly IPurchaseRepository purchaseRepository = Substitute.For<IPurchaseRepository>();
    private readonly ICategoryRepository categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly BudgetService sut;

    private static readonly User OwnerUser = User.Create(
        telegramUserId: 100L,
        telegramUsername: Option.None<string>(),
        personalChatId: Option.None<long>());

    private static readonly User OtherUser = User.Create(
        telegramUserId: 200L,
        telegramUsername: Option.None<string>(),
        personalChatId: Option.None<long>());

    private static readonly Chat DefaultChat = Chat.Create(
        telegramChatId: 999L,
        isGroup: false,
        title: Option.None<string>());

    public BudgetServiceTests()
    {
        sut = new BudgetService(
            userRepository: userRepository,
            chatRepository: chatRepository,
            budgetRepository: budgetRepository,
            purchaseRepository: purchaseRepository,
            categoryRepository: categoryRepository,
            unitOfWork: unitOfWork);

        budgetRepository
            .Create(
                budget: Arg.Any<Budget>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Budget>());

        IReadOnlyList<Category> emptyCategories = [];
        categoryRepository
            .GetSystemCategories(Arg.Any<CancellationToken>())
            .Returns(emptyCategories);
        categoryRepository
            .GetByBudget(
                budgetId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(emptyCategories);

        IReadOnlyList<Purchase> emptyPurchases = [];
        purchaseRepository
            .GetByBudget(
                budgetId: Arg.Any<Guid>(),
                from: Arg.Any<DateTimeOffset?>(),
                to: Arg.Any<DateTimeOffset?>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(emptyPurchases);
    }

    // ── CreateBudget ─────────────────────────────────────────────────────

    [Fact]
    public async Task CreateBudget_ReturnsBudgetDto_WithCorrectFields()
    {
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());

        var result = await sut.CreateBudget(
            telegramUserId: 100L,
            name: "Family",
            currency: "EUR");

        Assert.Equal("Family", result.Name);
        Assert.Equal("EUR", result.Currency);
        Assert.Equal(OwnerUser.Id, result.OwnerId);
    }

    [Fact]
    public async Task CreateBudget_RegistersCallerAsOwner()
    {
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());

        await sut.CreateBudget(
            telegramUserId: 100L,
            name: "Family",
            currency: "EUR");

        await budgetRepository.Received(1).AddMember(
            member: Arg.Is<BudgetMember>(m =>
                m.UserId == OwnerUser.Id && m.Role == BudgetMemberRole.Owner),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateBudget_ThrowsUserNotFoundException_WhenUserNotFound()
    {
        userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        await Assert.ThrowsAsync<UserNotFoundException>(() =>
            sut.CreateBudget(
                telegramUserId: 100L,
                name: "Family",
                currency: "EUR"));
    }

    [Fact]
    public async Task CreateBudget_RollsBack_WhenExceptionOccurs()
    {
        userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        budgetRepository
            .Create(
                budget: Arg.Any<Budget>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("db error"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.CreateBudget(
                telegramUserId: 100L,
                name: "Family",
                currency: "EUR"));

        await unitOfWork.Received(1).Rollback(Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().Commit(Arg.Any<CancellationToken>());
    }

    // ── AddMember ────────────────────────────────────────────────────────

    [Fact]
    public async Task AddMember_ReturnsTrue_WhenOwnerInvitesNewUser()
    {
        var budget = Budget.Create(
            ownerId: OwnerUser.Id,
            name: "Family",
            currency: "EUR");
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 200L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OtherUser.Some());
        budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(false);

        var result = await sut.AddMember(
            budgetId: budget.Id,
            invitedTelegramUserId: 200L,
            requestingTelegramUserId: 100L);

        Assert.True(result);
        await budgetRepository.Received(1).AddMember(
            member: Arg.Is<BudgetMember>(m =>
                m.UserId == OtherUser.Id && m.Role == BudgetMemberRole.Contributor),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddMember_CreatesStubUser_WhenInvitedUserHasNeverMessaged()
    {
        var budget = Budget.Create(
            ownerId: OwnerUser.Id,
            name: "Family",
            currency: "EUR");
        var stubUser = User.CreateStub(telegramUserId: 200L);
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 200L,
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());
        userRepository
            .Upsert(
                telegramUserId: 200L,
                telegramUsername: Arg.Any<Option<string>>(),
                personalChatId: Arg.Any<Option<long>>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(stubUser);
        budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(false);

        await sut.AddMember(
            budgetId: budget.Id,
            invitedTelegramUserId: 200L,
            requestingTelegramUserId: 100L);

        await userRepository.Received(1).Upsert(
            telegramUserId: 200L,
            telegramUsername: Arg.Any<Option<string>>(),
            personalChatId: Arg.Any<Option<long>>(),
            ct: Arg.Any<CancellationToken>());
        await budgetRepository.Received(1).AddMember(
            member: Arg.Is<BudgetMember>(m =>
                m.UserId == stubUser.Id && m.Role == BudgetMemberRole.Contributor),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddMember_ThrowsUserNotFoundException_WhenRequestingUserNotFound()
    {
        userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        await Assert.ThrowsAsync<UserNotFoundException>(() =>
            sut.AddMember(
                budgetId: Guid.NewGuid(),
                invitedTelegramUserId: 200L,
                requestingTelegramUserId: 100L));
    }

    [Fact]
    public async Task AddMember_ThrowsBudgetNotFoundException_WhenBudgetNotFound()
    {
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());

        await Assert.ThrowsAsync<BudgetNotFoundException>(() =>
            sut.AddMember(
                budgetId: Guid.NewGuid(),
                invitedTelegramUserId: 200L,
                requestingTelegramUserId: 100L));
    }

    [Fact]
    public async Task AddMember_ThrowsForbiddenException_WhenRequestingUserIsNotOwner()
    {
        var budget = Budget.Create(
            ownerId: OtherUser.Id,
            name: "Family",
            currency: "EUR");
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            sut.AddMember(
                budgetId: budget.Id,
                invitedTelegramUserId: 200L,
                requestingTelegramUserId: 100L));
    }

    [Fact]
    public async Task AddMember_ThrowsAlreadyMemberException_WhenUserAlreadyBelongsToBudget()
    {
        var budget = Budget.Create(
            ownerId: OwnerUser.Id,
            name: "Family",
            currency: "EUR");
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 200L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OtherUser.Some());
        budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(true);

        await Assert.ThrowsAsync<AlreadyMemberException>(() =>
            sut.AddMember(
                budgetId: budget.Id,
                invitedTelegramUserId: 200L,
                requestingTelegramUserId: 100L));
    }

    // ── GetBudgetSummary ─────────────────────────────────────────────────

    [Fact]
    public async Task GetBudgetSummary_ReturnsSummary_WithCategoryGrouping()
    {
        var budget = Budget.Create(
            ownerId: OwnerUser.Id,
            name: "Family",
            currency: "EUR");
        var food = Category.CreateSystem(
            name: "Food",
            keywords: ["groceries"]);
        var purchase = Purchase.Create(
            budgetId: budget.Id,
            userId: OwnerUser.Id,
            chatId: DefaultChat.Id,
            categoryId: food.Id,
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            telegramMessageId: 1L);

        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        budgetRepository
            .GetById(
                id: budget.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        budgetRepository
            .IsMember(
                budgetId: budget.Id,
                userId: OwnerUser.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(true);
        IReadOnlyList<Purchase> purchases = [purchase];
        purchaseRepository
            .GetByBudget(
                budgetId: budget.Id,
                from: Arg.Any<DateTimeOffset?>(),
                to: Arg.Any<DateTimeOffset?>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(purchases);
        IReadOnlyList<Category> systemCategories = [food];
        categoryRepository
            .GetSystemCategories(Arg.Any<CancellationToken>())
            .Returns(systemCategories);

        var result = await sut.GetBudgetSummary(
            budgetId: budget.Id,
            requestingTelegramUserId: 100L,
            from: Option.None<DateOnly>(),
            to: Option.None<DateOnly>());

        Assert.Equal(500m, result.TotalAmount);
        Assert.Single(result.Categories);
        Assert.Equal("Food", result.Categories[0].CategoryName);
        Assert.Equal(500m, result.Categories[0].TotalAmount);
        Assert.Equal(1, result.Categories[0].PurchaseCount);
    }

    [Fact]
    public async Task GetBudgetSummary_ThrowsUserNotFoundException_WhenUserNotFound()
    {
        userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        await Assert.ThrowsAsync<UserNotFoundException>(() =>
            sut.GetBudgetSummary(
                budgetId: Guid.NewGuid(),
                requestingTelegramUserId: 100L,
                from: Option.None<DateOnly>(),
                to: Option.None<DateOnly>()));
    }

    [Fact]
    public async Task GetBudgetSummary_ThrowsBudgetNotFoundException_WhenBudgetNotFound()
    {
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());

        await Assert.ThrowsAsync<BudgetNotFoundException>(() =>
            sut.GetBudgetSummary(
                budgetId: Guid.NewGuid(),
                requestingTelegramUserId: 100L,
                from: Option.None<DateOnly>(),
                to: Option.None<DateOnly>()));
    }

    [Fact]
    public async Task GetBudgetSummary_ThrowsForbiddenException_WhenNotMember()
    {
        var budget = Budget.Create(
            ownerId: OwnerUser.Id,
            name: "Family",
            currency: "EUR");
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        budgetRepository
            .GetById(
                id: budget.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(false);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            sut.GetBudgetSummary(
                budgetId: budget.Id,
                requestingTelegramUserId: 100L,
                from: Option.None<DateOnly>(),
                to: Option.None<DateOnly>()));
    }

    // ── SetActiveBudgetForChat ───────────────────────────────────────────

    [Fact]
    public async Task SetActiveBudgetForChat_CallsSetActiveBudget_WhenUserIsMember()
    {
        var budgetId = Guid.NewGuid();
        var budget = Budget.Create(
            ownerId: OtherUser.Id,
            name: "Shared",
            currency: "EUR");
        chatRepository
            .GetByTelegramChatId(
                telegramChatId: 999L,
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultChat.Some());
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        budgetRepository
            .GetById(
                id: budgetId,
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        budgetRepository
            .IsMember(
                budgetId: budgetId,
                userId: OwnerUser.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(true);

        await sut.SetActiveBudgetForChat(
            telegramChatId: 999L,
            budgetId: budgetId,
            requestingTelegramUserId: 100L);

        await chatRepository.Received(1).SetActiveBudget(
            chatId: DefaultChat.Id,
            budgetId: budgetId,
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetActiveBudgetForChat_ThrowsChatNotFoundException_WhenChatNotFound()
    {
        chatRepository
            .GetByTelegramChatId(
                telegramChatId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Chat>());

        await Assert.ThrowsAsync<ChatNotFoundException>(() =>
            sut.SetActiveBudgetForChat(
                telegramChatId: 999L,
                budgetId: Guid.NewGuid(),
                requestingTelegramUserId: 100L));
    }

    [Fact]
    public async Task SetActiveBudgetForChat_ThrowsUserNotFoundException_WhenUserNotFound()
    {
        chatRepository
            .GetByTelegramChatId(
                telegramChatId: 999L,
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultChat.Some());
        userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        await Assert.ThrowsAsync<UserNotFoundException>(() =>
            sut.SetActiveBudgetForChat(
                telegramChatId: 999L,
                budgetId: Guid.NewGuid(),
                requestingTelegramUserId: 100L));
    }

    [Fact]
    public async Task SetActiveBudgetForChat_ThrowsBudgetNotFoundException_WhenBudgetNotFound()
    {
        chatRepository
            .GetByTelegramChatId(
                telegramChatId: 999L,
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultChat.Some());
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());

        await Assert.ThrowsAsync<BudgetNotFoundException>(() =>
            sut.SetActiveBudgetForChat(
                telegramChatId: 999L,
                budgetId: Guid.NewGuid(),
                requestingTelegramUserId: 100L));
    }

    [Fact]
    public async Task SetActiveBudgetForChat_ThrowsForbiddenException_WhenNotMember()
    {
        var budgetId = Guid.NewGuid();
        var budget = Budget.Create(
            ownerId: OtherUser.Id,
            name: "Shared",
            currency: "EUR");
        chatRepository
            .GetByTelegramChatId(
                telegramChatId: 999L,
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultChat.Some());
        userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        budgetRepository
            .GetById(
                id: budgetId,
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(false);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            sut.SetActiveBudgetForChat(
                telegramChatId: 999L,
                budgetId: budgetId,
                requestingTelegramUserId: 100L));
    }
}
