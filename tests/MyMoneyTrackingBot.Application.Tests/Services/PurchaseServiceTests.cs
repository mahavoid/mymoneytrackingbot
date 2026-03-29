using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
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
    private readonly ICurrencyConverter currencyConverter = Substitute.For<ICurrencyConverter>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly PurchaseService sut;

    private static readonly User DefaultUser = User.Create(
        telegramUserId: 100L,
        telegramUsername: Option.None<string>(),
        personalChatId: Option.None<long>());

    private static readonly Chat DefaultChat = Chat.Create(
        telegramChatId: 999L,
        isGroup: false,
        title: Option.None<string>(),
        activeBudgetId: Option.None<Guid>());

    private static readonly Category FoodCategory = Category.CreateSystem(
        name: "Food",
        keywords: ["groceries", "food"]);

    private static readonly Budget DefaultBudget = Budget.Create(
        ownerId: DefaultUser.Id,
        name: "Personal",
        currency: "EUR");

    public PurchaseServiceTests()
    {
        this.sut = new PurchaseService(
            userRepository: this.userRepository,
            chatRepository: this.chatRepository,
            budgetRepository: this.budgetRepository,
            purchaseRepository: this.purchaseRepository,
            categoryRepository: this.categoryRepository,
            categorizationService: this.categorizationService,
            currencyConverter: this.currencyConverter,
            unitOfWork: this.unitOfWork,
            logger: NullLogger<PurchaseService>.Instance);

        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultUser.Some());

        this.chatRepository
            .Upsert(
                telegramChatId: Arg.Any<long>(),
                isGroup: Arg.Any<bool>(),
                title: Arg.Any<Option<string>>(),
                activeBudgetId: Arg.Any<Option<Guid>>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultChat);

        this.budgetRepository
            .GetActiveBudgetForChat(
                chatId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultBudget.Some());

        this.categorizationService
            .CategorizePurchase(
                label: Arg.Any<string>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(FoodCategory);

        this.budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(true);

        this.purchaseRepository
            .Create(
                purchase: Arg.Any<Purchase>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Purchase>());

        IReadOnlyList<Purchase> emptyPurchases = [];
        this.purchaseRepository
            .GetByMessageReference(
                reference: Arg.Any<MessageReference>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(emptyPurchases);

        this.budgetRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(DefaultBudget.Some());

        this.categoryRepository
            .GetById(
                id: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(FoodCategory.Some());
    }

    // ── RecordPurchase ────────────────────────────────────────────────────

    [Fact]
    public async Task RecordPurchase_ReturnsPurchaseDto_WhenActiveBudgetExists()
    {
        // Arrange — constructor defaults provide happy-path setup

        // Act
        var result = await this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: Option.None<string>(),
            telegramMessageId: 42L);

        // Assert
        result.Amount.Should().Be(500m);
        result.Label.Should().Be("groceries");
        result.CategoryName.Should().Be("Food");
        result.Currency.Should().Be(DefaultBudget.Currency);
        result.BudgetId.Should().Be(DefaultBudget.Id);
    }

    [Fact]
    public async Task RecordPurchase_BeginsAndCommitsTransaction()
    {
        // Arrange — constructor defaults provide happy-path setup

        // Act
        await this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: Option.None<string>(),
            telegramMessageId: 42L);

        // Assert
        await this.unitOfWork.Received(1).Begin(Arg.Any<CancellationToken>());
        await this.unitOfWork.Received(1).Commit(Arg.Any<CancellationToken>());
        await this.unitOfWork.DidNotReceive().Rollback(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_AutoCreatesPersonalBudget_WhenNoActiveBudgetAndNoPersonalBudget()
    {
        // Arrange
        this.budgetRepository
            .GetActiveBudgetForChat(
                chatId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());
        this.budgetRepository
            .GetPersonalBudgetForUser(
                userId: DefaultUser.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());
        this.budgetRepository
            .Create(
                budget: Arg.Any<Budget>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Budget>());

        // Act
        await this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: Option.None<string>(),
            telegramMessageId: 42L);

        // Assert
        await this.budgetRepository.Received(1).Create(
            budget: Arg.Is<Budget>(b =>
                b.OwnerId == DefaultUser.Id && b.Name == Budget.DefaultPersonalName),
            ct: Arg.Any<CancellationToken>());
        await this.chatRepository.Received(1).SetActiveBudget(
            chatId: DefaultChat.Id,
            budgetId: Arg.Any<Guid>(),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_ReusesPersonalBudget_WhenNoActiveBudgetButPersonalBudgetExists()
    {
        // Arrange
        var personalBudget = Budget.CreatePersonal(ownerId: DefaultUser.Id);
        this.budgetRepository
            .GetActiveBudgetForChat(
                chatId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());
        this.budgetRepository
            .GetPersonalBudgetForUser(
                userId: DefaultUser.Id,
                ct: Arg.Any<CancellationToken>())
            .Returns(personalBudget.Some());

        // Act
        await this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: Option.None<string>(),
            telegramMessageId: 42L);

        // Assert
        await this.budgetRepository.DidNotReceive().Create(
            budget: Arg.Any<Budget>(),
            ct: Arg.Any<CancellationToken>());
        await this.chatRepository.Received(1).SetActiveBudget(
            chatId: DefaultChat.Id,
            budgetId: personalBudget.Id,
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_AutoEnrollsUserAsBudgetContributor_WhenNotAlreadyMember()
    {
        // Arrange
        this.budgetRepository
            .IsMember(
                budgetId: Arg.Any<Guid>(),
                userId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(false);

        // Act
        await this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: Option.None<string>(),
            telegramMessageId: 42L);

        // Assert
        await this.budgetRepository.Received(1).AddMember(
            member: Arg.Is<BudgetMember>(m =>
                m.UserId == DefaultUser.Id && m.Role == BudgetMemberRole.Contributor),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_ThrowsGroupChatNoBudgetException_WhenGroupChatHasNoActiveBudget()
    {
        // Arrange
        this.budgetRepository
            .GetActiveBudgetForChat(
                chatId: Arg.Any<Guid>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<Budget>());

        // Act
        var act = () => this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: true,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: Option.None<string>(),
            telegramMessageId: 42L);

        // Assert
        await act.Should().ThrowAsync<GroupChatNoBudgetException>();
        await this.budgetRepository.DidNotReceive().Create(
            budget: Arg.Any<Budget>(),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_ThrowsUserNotFoundException_WhenUserNotFound()
    {
        // Arrange
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        // Act
        var act = () => this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: Option.None<string>(),
            telegramMessageId: 42L);

        // Assert
        await act.Should().ThrowAsync<UserNotFoundException>();
    }

    [Fact]
    public async Task RecordPurchase_RollsBack_WhenExceptionOccurs()
    {
        // Arrange
        this.purchaseRepository
            .Create(
                purchase: Arg.Any<Purchase>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("db error"));

        // Act
        var act = () => this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: Option.None<string>(),
            telegramMessageId: 42L);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        await this.unitOfWork.Received(1).Rollback(Arg.Any<CancellationToken>());
        await this.unitOfWork.DidNotReceive().Commit(Arg.Any<CancellationToken>());
    }

    // ── DeletePurchaseByMessage ──────────────────────────────────────────

    [Fact]
    public async Task DeletePurchaseByMessage_ReturnsDeletedPurchaseDtos_WhenRequesterIsAuthor()
    {
        // Arrange
        var purchase = BuildPurchase(
            userId: DefaultUser.Id,
            chatId: DefaultChat.Id,
            budgetId: DefaultBudget.Id);
        IReadOnlyList<Purchase> purchases = [purchase];
        this.purchaseRepository
            .GetByMessageReference(
                reference: Arg.Any<MessageReference>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(purchases);
        this.purchaseRepository
            .DeleteByMessageReference(
                reference: Arg.Any<MessageReference>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(1);

        // Act
        var result = await this.sut.DeletePurchaseByMessage(
            telegramChatId: 999L,
            referencedMessageId: 42L,
            requestingTelegramUserId: 100L,
            isAdmin: false);

        // Assert
        result.Should().HaveCount(1);
        result[0].Label.Should().Be("groceries");
        result[0].Currency.Should().Be(DefaultBudget.Currency);
        result[0].CategoryName.Should().Be(FoodCategory.Name);
    }

    [Fact]
    public async Task DeletePurchaseByMessage_ReturnsDeletedPurchaseDtos_WhenRequesterIsAdminButNotAuthor()
    {
        // Arrange
        var otherUser = User.Create(
            telegramUserId: 999L,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());
        var purchase = BuildPurchase(
            userId: otherUser.Id,
            chatId: DefaultChat.Id,
            budgetId: DefaultBudget.Id);
        IReadOnlyList<Purchase> purchases = [purchase];
        this.purchaseRepository
            .GetByMessageReference(
                reference: Arg.Any<MessageReference>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(purchases);
        this.purchaseRepository
            .DeleteByMessageReference(
                reference: Arg.Any<MessageReference>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(1);

        // Act
        var result = await this.sut.DeletePurchaseByMessage(
            telegramChatId: 999L,
            referencedMessageId: 42L,
            requestingTelegramUserId: 100L,
            isAdmin: true);

        // Assert
        result.Should().HaveCount(1);
        result[0].Label.Should().Be("groceries");
        result[0].Currency.Should().Be(DefaultBudget.Currency);
    }

    [Fact]
    public async Task DeletePurchaseByMessage_ThrowsForbiddenException_WhenNotAuthorAndNotAdmin()
    {
        // Arrange
        var otherUser = User.Create(
            telegramUserId: 999L,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());
        var purchase = BuildPurchase(
            userId: otherUser.Id,
            chatId: DefaultChat.Id,
            budgetId: DefaultBudget.Id);
        IReadOnlyList<Purchase> purchases = [purchase];
        this.purchaseRepository
            .GetByMessageReference(
                reference: Arg.Any<MessageReference>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(purchases);

        // Act
        var act = () => this.sut.DeletePurchaseByMessage(
            telegramChatId: 999L,
            referencedMessageId: 42L,
            requestingTelegramUserId: 100L,
            isAdmin: false);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task DeletePurchaseByMessage_ThrowsUserNotFoundException_WhenUserNotFound()
    {
        // Arrange
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: Arg.Any<long>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(Option.None<User>());

        // Act
        var act = () => this.sut.DeletePurchaseByMessage(
            telegramChatId: 999L,
            referencedMessageId: 42L,
            requestingTelegramUserId: 100L,
            isAdmin: false);

        // Assert
        await act.Should().ThrowAsync<UserNotFoundException>();
    }

    [Fact]
    public async Task DeletePurchaseByMessage_ThrowsPurchaseNotFoundException_WhenNoPurchasesExist()
    {
        // Arrange — constructor default: GetByMessageReference returns empty list

        // Act
        var act = () => this.sut.DeletePurchaseByMessage(
            telegramChatId: 999L,
            referencedMessageId: 42L,
            requestingTelegramUserId: 100L,
            isAdmin: false);

        // Assert
        await act.Should().ThrowAsync<PurchaseNotFoundException>();
    }

    // ── Currency conversion ───────────────────────────────────────────────

    [Fact]
    public async Task RecordPurchase_NoCurrencyAndNoUserDefault_StoresInBudgetCurrencyWithNoOriginalFields()
    {
        // Arrange — DefaultUser has no DefaultCurrency; DefaultBudget is EUR
        // currency: None, user default: None → effectiveCurrency = EUR = budget.Currency → no conversion

        // Act
        var result = await this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: Option.None<string>(),
            telegramMessageId: 42L);

        // Assert
        result.Amount.Should().Be(500m);
        result.Currency.Should().Be("EUR");
        result.OriginalAmount.Should().Be(Option.None<decimal>());
        result.OriginalCurrency.Should().Be(Option.None<string>());
        await this.currencyConverter.DidNotReceive().Convert(
            amount: Arg.Any<decimal>(),
            fromCurrency: Arg.Any<string>(),
            toCurrency: Arg.Any<string>(),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_MessageCurrencyEqualsBudgetCurrency_NoConversionAndNoOriginalFields()
    {
        // Arrange — message currency matches budget currency → no conversion

        // Act
        var result = await this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: "EUR".Some(),
            telegramMessageId: 42L);

        // Assert
        result.Amount.Should().Be(500m);
        result.Currency.Should().Be("EUR");
        result.OriginalAmount.Should().Be(Option.None<decimal>());
        result.OriginalCurrency.Should().Be(Option.None<string>());
        await this.currencyConverter.DidNotReceive().Convert(
            amount: Arg.Any<decimal>(),
            fromCurrency: Arg.Any<string>(),
            toCurrency: Arg.Any<string>(),
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_MessageCurrencyDifferentFromBudgetCurrency_ConvertsAndSetsOriginalFields()
    {
        // Arrange
        this.currencyConverter
            .Convert(
                amount: 500m,
                fromCurrency: "RUB",
                toCurrency: "EUR",
                ct: Arg.Any<CancellationToken>())
            .Returns(5.50m);

        // Act
        var result = await this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: "RUB".Some(),
            telegramMessageId: 42L);

        // Assert
        result.Amount.Should().Be(5.50m);
        result.Currency.Should().Be("EUR");
        result.OriginalAmount.Should().Be(500m.Some());
        result.OriginalCurrency.Should().Be("RUB".Some());
        await this.currencyConverter.Received(1).Convert(
            amount: 500m,
            fromCurrency: "RUB",
            toCurrency: "EUR",
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_NoMessageCurrencyButUserDefaultDifferentFromBudget_ConvertsUsingUserDefault()
    {
        // Arrange
        var userWithDefault = User.Reconstitute(
            id: DefaultUser.Id,
            telegramUserId: 100L,
            telegramUsername: null,
            personalChatId: null,
            createdAt: DefaultUser.CreatedAt,
            defaultCurrency: "RUB");
        this.userRepository
            .GetByTelegramUserId(
                telegramUserId: 100L,
                ct: Arg.Any<CancellationToken>())
            .Returns(userWithDefault.Some());
        this.currencyConverter
            .Convert(
                amount: 500m,
                fromCurrency: "RUB",
                toCurrency: "EUR",
                ct: Arg.Any<CancellationToken>())
            .Returns(5.50m);

        // Act
        var result = await this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: Option.None<string>(),
            telegramMessageId: 42L);

        // Assert
        result.Amount.Should().Be(5.50m);
        result.OriginalAmount.Should().Be(500m.Some());
        result.OriginalCurrency.Should().Be("RUB".Some());
        await this.currencyConverter.Received(1).Convert(
            amount: 500m,
            fromCurrency: "RUB",
            toCurrency: "EUR",
            ct: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordPurchase_UnsupportedCurrency_PropagatesUnsupportedCurrencyException()
    {
        // Arrange
        this.currencyConverter
            .Convert(
                amount: Arg.Any<decimal>(),
                fromCurrency: "XYZ",
                toCurrency: Arg.Any<string>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new UnsupportedCurrencyException("XYZ"));

        // Act
        var act = () => this.sut.RecordPurchase(
            telegramUserId: 100L,
            telegramChatId: 999L,
            isGroup: false,
            chatTitle: Option.None<string>(),
            amount: 500m,
            label: "groceries",
            comment: Option.None<string>(),
            currency: "XYZ".Some(),
            telegramMessageId: 42L);

        // Assert
        await act.Should().ThrowAsync<UnsupportedCurrencyException>()
            .Where(ex => ex.Currency == "XYZ");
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
