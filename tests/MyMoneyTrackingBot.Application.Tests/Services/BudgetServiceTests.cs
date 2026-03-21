using FluentAssertions;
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
        title: Option.None<string>(),
        activeBudgetId: Option.None<Guid>());

    public BudgetServiceTests()
    {
        this.sut = new BudgetService(
            userRepository: this.userRepository,
            chatRepository: this.chatRepository,
            budgetRepository: this.budgetRepository,
            purchaseRepository: this.purchaseRepository,
            categoryRepository: this.categoryRepository,
            unitOfWork: this.unitOfWork);

        this.budgetRepository
            .Create(
                budget: Arg.Any<Budget>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Budget>());

        IReadOnlyList<Category> emptyCategories = [];
        this.categoryRepository
            .GetSystemCategories(Arg.Any<CancellationToken>())
            .Returns(emptyCategories);
        this.categoryRepository
            .GetByBudget(
                budgetId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(emptyCategories);

        IReadOnlyList<Purchase> emptyPurchases = [];
        this.purchaseRepository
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
        // Arrange
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());

        // Act
        var result = await this.sut.CreateBudget(
            telegramUserId: 100L,
            name: "Family",
            currency: "EUR");

        // Assert
        result.Name.Should().Be("Family");
        result.Currency.Should().Be("EUR");
        result.OwnerId.Should().Be(OwnerUser.Id);
    }

    [Fact]
    public async Task CreateBudget_RegistersCallerAsOwner()
    {
        // Arrange
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());

        // Act
        await this.sut.CreateBudget(
            telegramUserId: 100L,
            name: "Family",
            currency: "EUR");

        // Assert
        await this.budgetRepository.Received(1).AddMember(
            member: Arg.Is<BudgetMember>(m =>
                m.UserId == OwnerUser.Id && m.Role == BudgetMemberRole.Owner),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateBudget_ThrowsUserNotFoundException_WhenUserNotFound()
    {
        // Arrange
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        // Act
        var act = () => this.sut.CreateBudget(
            telegramUserId: 100L,
            name: "Family",
            currency: "EUR");

        // Assert
        await act.Should().ThrowAsync<UserNotFoundException>();
    }

    [Fact]
    public async Task CreateBudget_RollsBack_WhenExceptionOccurs()
    {
        // Arrange
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.budgetRepository
            .Create(
                budget: Arg.Any<Budget>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("db error"));

        // Act
        var act = () => this.sut.CreateBudget(
            telegramUserId: 100L,
            name: "Family",
            currency: "EUR");

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        await this.unitOfWork.Received(1).Rollback(Arg.Any<CancellationToken>());
        await this.unitOfWork.DidNotReceive().Commit(Arg.Any<CancellationToken>());
    }

    // ── AddMember ────────────────────────────────────────────────────────

    [Fact]
    public async Task AddMember_ReturnsTrue_WhenOwnerInvitesNewUser()
    {
        // Arrange
        var budget = Budget.Create(
            ownerId: OwnerUser.Id,
            name: "Family",
            currency: "EUR");
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 200L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OtherUser.Some());
        this.budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        this.budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(false);

        // Act
        var result = await this.sut.AddMember(
            budgetId: budget.Id,
            invitedTelegramUserId: 200L,
            requestingTelegramUserId: 100L);

        // Assert
        result.Should().BeTrue();
        await this.budgetRepository.Received(1).AddMember(
            member: Arg.Is<BudgetMember>(m =>
                m.UserId == OtherUser.Id && m.Role == BudgetMemberRole.Contributor),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddMember_CreatesStubUser_WhenInvitedUserHasNeverMessaged()
    {
        // Arrange
        var budget = Budget.Create(
            ownerId: OwnerUser.Id,
            name: "Family",
            currency: "EUR");
        var stubUser = User.CreateStub(telegramUserId: 200L);
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 200L,
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());
        this.userRepository
            .Upsert(
                telegramUserId: 200L,
                telegramUsername: Arg.Any<Option<string>>(),
                personalChatId: Arg.Any<Option<long>>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(stubUser);
        this.budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        this.budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(false);

        // Act
        await this.sut.AddMember(
            budgetId: budget.Id,
            invitedTelegramUserId: 200L,
            requestingTelegramUserId: 100L);

        // Assert
        await this.userRepository.Received(1).Upsert(
            telegramUserId: 200L,
            telegramUsername: Arg.Any<Option<string>>(),
            personalChatId: Arg.Any<Option<long>>(),
            ct: Arg.Any<CancellationToken>());
        await this.budgetRepository.Received(1).AddMember(
            member: Arg.Is<BudgetMember>(m =>
                m.UserId == stubUser.Id && m.Role == BudgetMemberRole.Contributor),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddMember_ThrowsUserNotFoundException_WhenRequestingUserNotFound()
    {
        // Arrange
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        // Act
        var act = () => this.sut.AddMember(
            budgetId: Guid.NewGuid(),
            invitedTelegramUserId: 200L,
            requestingTelegramUserId: 100L);

        // Assert
        await act.Should().ThrowAsync<UserNotFoundException>();
    }

    [Fact]
    public async Task AddMember_ThrowsBudgetNotFoundException_WhenBudgetNotFound()
    {
        // Arrange
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());

        // Act
        var act = () => this.sut.AddMember(
            budgetId: Guid.NewGuid(),
            invitedTelegramUserId: 200L,
            requestingTelegramUserId: 100L);

        // Assert
        await act.Should().ThrowAsync<BudgetNotFoundException>();
    }

    [Fact]
    public async Task AddMember_ThrowsForbiddenException_WhenRequestingUserIsNotOwner()
    {
        // Arrange
        var budget = Budget.Create(
            ownerId: OtherUser.Id,
            name: "Family",
            currency: "EUR");
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());

        // Act
        var act = () => this.sut.AddMember(
            budgetId: budget.Id,
            invitedTelegramUserId: 200L,
            requestingTelegramUserId: 100L);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task AddMember_ThrowsAlreadyMemberException_WhenUserAlreadyBelongsToBudget()
    {
        // Arrange
        var budget = Budget.Create(
            ownerId: OwnerUser.Id,
            name: "Family",
            currency: "EUR");
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 200L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OtherUser.Some());
        this.budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        this.budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(true);

        // Act
        var act = () => this.sut.AddMember(
            budgetId: budget.Id,
            invitedTelegramUserId: 200L,
            requestingTelegramUserId: 100L);

        // Assert
        await act.Should().ThrowAsync<AlreadyMemberException>();
    }

    // ── GetBudgetSummary ─────────────────────────────────────────────────

    [Fact]
    public async Task GetBudgetSummary_ReturnsSummary_WithCategoryGrouping()
    {
        // Arrange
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
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.budgetRepository
            .GetById(
                id: budget.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        this.budgetRepository
            .IsMember(
                budgetId: budget.Id,
                userId: OwnerUser.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(true);
        IReadOnlyList<Purchase> purchases = [purchase];
        this.purchaseRepository
            .GetByBudget(
                budgetId: budget.Id,
                from: Arg.Any<DateTimeOffset?>(),
                to: Arg.Any<DateTimeOffset?>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(purchases);
        IReadOnlyList<Category> systemCategories = [food];
        this.categoryRepository
            .GetSystemCategories(Arg.Any<CancellationToken>())
            .Returns(systemCategories);

        // Act
        var result = await this.sut.GetBudgetSummary(
            budgetId: budget.Id,
            requestingTelegramUserId: 100L,
            from: Option.None<DateOnly>(),
            to: Option.None<DateOnly>());

        // Assert
        result.TotalAmount.Should().Be(500m);
        result.Categories.Should().ContainSingle();
        result.Categories[0].CategoryName.Should().Be("Food");
        result.Categories[0].TotalAmount.Should().Be(500m);
        result.Categories[0].PurchaseCount.Should().Be(1);
    }

    [Fact]
    public async Task GetBudgetSummary_ThrowsUserNotFoundException_WhenUserNotFound()
    {
        // Arrange
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        // Act
        var act = () => this.sut.GetBudgetSummary(
            budgetId: Guid.NewGuid(),
            requestingTelegramUserId: 100L,
            from: Option.None<DateOnly>(),
            to: Option.None<DateOnly>());

        // Assert
        await act.Should().ThrowAsync<UserNotFoundException>();
    }

    [Fact]
    public async Task GetBudgetSummary_ThrowsBudgetNotFoundException_WhenBudgetNotFound()
    {
        // Arrange
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());

        // Act
        var act = () => this.sut.GetBudgetSummary(
            budgetId: Guid.NewGuid(),
            requestingTelegramUserId: 100L,
            from: Option.None<DateOnly>(),
            to: Option.None<DateOnly>());

        // Assert
        await act.Should().ThrowAsync<BudgetNotFoundException>();
    }

    [Fact]
    public async Task GetBudgetSummary_ThrowsForbiddenException_WhenNotMember()
    {
        // Arrange
        var budget = Budget.Create(
            ownerId: OwnerUser.Id,
            name: "Family",
            currency: "EUR");
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.budgetRepository
            .GetById(
                id: budget.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        this.budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(false);

        // Act
        var act = () => this.sut.GetBudgetSummary(
            budgetId: budget.Id,
            requestingTelegramUserId: 100L,
            from: Option.None<DateOnly>(),
            to: Option.None<DateOnly>());

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // ── SetActiveBudgetForChat ───────────────────────────────────────────

    [Fact]
    public async Task SetActiveBudgetForChat_CallsSetActiveBudget_WhenUserIsMember()
    {
        // Arrange
        var budgetId = Guid.NewGuid();
        var budget = Budget.Create(
            ownerId: OtherUser.Id,
            name: "Shared",
            currency: "EUR");
        this.chatRepository
            .GetByTelegramChatId(
                telegramChatId: 999L,
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultChat.Some());
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.budgetRepository
            .GetById(
                id: budgetId,
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        this.budgetRepository
            .IsMember(
                budgetId: budgetId,
                userId: OwnerUser.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(true);

        // Act
        await this.sut.SetActiveBudgetForChat(
            telegramChatId: 999L,
            budgetId: budgetId,
            requestingTelegramUserId: 100L);

        // Assert
        await this.chatRepository.Received(1).SetActiveBudget(
            chatId: DefaultChat.Id,
            budgetId: budgetId,
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetActiveBudgetForChat_ThrowsChatNotFoundException_WhenChatNotFound()
    {
        // Arrange
        this.chatRepository
            .GetByTelegramChatId(
                telegramChatId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Chat>());

        // Act
        var act = () => this.sut.SetActiveBudgetForChat(
            telegramChatId: 999L,
            budgetId: Guid.NewGuid(),
            requestingTelegramUserId: 100L);

        // Assert
        await act.Should().ThrowAsync<ChatNotFoundException>();
    }

    [Fact]
    public async Task SetActiveBudgetForChat_ThrowsUserNotFoundException_WhenUserNotFound()
    {
        // Arrange
        this.chatRepository
            .GetByTelegramChatId(
                telegramChatId: 999L,
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultChat.Some());
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        // Act
        var act = () => this.sut.SetActiveBudgetForChat(
            telegramChatId: 999L,
            budgetId: Guid.NewGuid(),
            requestingTelegramUserId: 100L);

        // Assert
        await act.Should().ThrowAsync<UserNotFoundException>();
    }

    [Fact]
    public async Task SetActiveBudgetForChat_ThrowsBudgetNotFoundException_WhenBudgetNotFound()
    {
        // Arrange
        this.chatRepository
            .GetByTelegramChatId(
                telegramChatId: 999L,
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultChat.Some());
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());

        // Act
        var act = () => this.sut.SetActiveBudgetForChat(
            telegramChatId: 999L,
            budgetId: Guid.NewGuid(),
            requestingTelegramUserId: 100L);

        // Assert
        await act.Should().ThrowAsync<BudgetNotFoundException>();
    }

    [Fact]
    public async Task SetActiveBudgetForChat_ThrowsForbiddenException_WhenNotMember()
    {
        // Arrange
        var budgetId = Guid.NewGuid();
        var budget = Budget.Create(
            ownerId: OtherUser.Id,
            name: "Shared",
            currency: "EUR");
        this.chatRepository
            .GetByTelegramChatId(
                telegramChatId: 999L,
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultChat.Some());
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(OwnerUser.Some());
        this.budgetRepository
            .GetById(
                id: budgetId,
                ct: Arg.Any<CancellationToken>())
            .Returns(budget.Some());
        this.budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(false);

        // Act
        var act = () => this.sut.SetActiveBudgetForChat(
            telegramChatId: 999L,
            budgetId: budgetId,
            requestingTelegramUserId: 100L);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
