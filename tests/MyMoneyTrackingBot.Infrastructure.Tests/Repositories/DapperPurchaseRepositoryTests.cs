using FluentAssertions;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Domain.ValueObjects;
using MyMoneyTrackingBot.Infrastructure.Tests.Fixtures;
using Optional;

namespace MyMoneyTrackingBot.Infrastructure.Tests.Repositories;

public sealed class DapperPurchaseRepositoryTests(PostgreSqlContainerFixture fixture)
    : RepositoryTestBase(fixture)
{
    [Fact]
    public async Task Create_WhenCalled_StoresPurchaseAndReturnsIt()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var (budget, user, chat, category) = await CreatePrerequisitesAsync(ctx);

        var purchase = Purchase.Create(
            budgetId: budget.Id,
            userId: user.Id,
            chatId: chat.Id,
            categoryId: category.Id,
            amount: 150.50m,
            label: "groceries",
            comment: "weekly shop".Some(),
            telegramMessageId: NextId());

        // Act
        var stored = await ctx.Resolve<IPurchaseRepository>().Create(purchase: purchase);

        await ctx.UnitOfWork.Commit();

        // Assert
        stored.Id.Should().Be(purchase.Id);
        stored.BudgetId.Should().Be(budget.Id);
        stored.UserId.Should().Be(user.Id);
        stored.ChatId.Should().Be(chat.Id);
        stored.CategoryId.Should().Be(category.Id);
        stored.Amount.Should().Be(150.50m);
        stored.Label.Should().Be("groceries");
        stored.Comment.HasValue.Should().BeTrue();
        stored.Comment.ValueOr(string.Empty).Should().Be("weekly shop");
        stored.TelegramMessageId.Should().Be(purchase.TelegramMessageId);
        stored.CreatedAt.Should().BeAfter(DateTimeOffset.UtcNow.AddMinutes(-1));
        stored.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task Create_WhenCommentIsNone_StoresPurchaseWithoutComment()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var (budget, user, chat, category) = await CreatePrerequisitesAsync(ctx);

        var purchase = Purchase.Create(
            budgetId: budget.Id,
            userId: user.Id,
            chatId: chat.Id,
            categoryId: category.Id,
            amount: 50m,
            label: "coffee",
            comment: Option.None<string>(),
            telegramMessageId: NextId());

        // Act
        var stored = await ctx.Resolve<IPurchaseRepository>().Create(purchase: purchase);

        await ctx.UnitOfWork.Commit();

        // Assert
        stored.Comment.HasValue.Should().BeFalse();
    }

    [Fact]
    public async Task GetByMessageReference_WhenPurchaseExists_ReturnsPurchase()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var (budget, user, chat, category) = await CreatePrerequisitesAsync(ctx);
        var telegramMessageId = NextId();

        var purchase = Purchase.Create(
            budgetId: budget.Id,
            userId: user.Id,
            chatId: chat.Id,
            categoryId: category.Id,
            amount: 200m,
            label: "transport",
            comment: Option.None<string>(),
            telegramMessageId: telegramMessageId);

        var purchaseRepo = ctx.Resolve<IPurchaseRepository>();
        await purchaseRepo.Create(purchase: purchase);

        // Act
        var reference = new MessageReference(
            telegramChatId: chat.TelegramChatId,
            telegramMessageId: telegramMessageId);

        var results = await purchaseRepo.GetByMessageReference(reference: reference);

        await ctx.UnitOfWork.Commit();

        // Assert
        results.Should().ContainSingle();
        results[0].Id.Should().Be(purchase.Id);
        results[0].Label.Should().Be("transport");
    }

    [Fact]
    public async Task GetByMessageReference_WhenNoPurchaseExists_ReturnsEmptyList()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var (budget, user, chat, _) = await CreatePrerequisitesAsync(ctx);

        // Act — message ID that was never used
        var reference = new MessageReference(
            telegramChatId: chat.TelegramChatId,
            telegramMessageId: NextId());

        var results = await ctx.Resolve<IPurchaseRepository>().GetByMessageReference(reference: reference);

        await ctx.UnitOfWork.Commit();

        // Assert
        results.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteByMessageReference_WhenPurchaseExists_DeletesItAndReturnsCount()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var (budget, user, chat, category) = await CreatePrerequisitesAsync(ctx);
        var telegramMessageId = NextId();

        var purchase = Purchase.Create(
            budgetId: budget.Id,
            userId: user.Id,
            chatId: chat.Id,
            categoryId: category.Id,
            amount: 75m,
            label: "lunch",
            comment: Option.None<string>(),
            telegramMessageId: telegramMessageId);

        var purchaseRepo = ctx.Resolve<IPurchaseRepository>();
        await purchaseRepo.Create(purchase: purchase);

        var reference = new MessageReference(
            telegramChatId: chat.TelegramChatId,
            telegramMessageId: telegramMessageId);

        // Act
        var deletedCount = await purchaseRepo.DeleteByMessageReference(reference: reference);

        await ctx.UnitOfWork.Commit();

        // Assert
        deletedCount.Should().Be(1);

        // Verify it's gone
        await using var verifyCtx = await this.BeginAsync();
        var remaining = await verifyCtx.Resolve<IPurchaseRepository>().GetByMessageReference(reference: reference);
        await verifyCtx.UnitOfWork.Commit();

        remaining.Should().BeEmpty();
    }

    [Fact]
    public async Task GetByBudget_WhenPurchasesExist_ReturnsPurchasesForThatBudget()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var (budget, user, chat, category) = await CreatePrerequisitesAsync(ctx);
        var purchaseRepo = ctx.Resolve<IPurchaseRepository>();

        var p1 = await purchaseRepo.Create(purchase: Purchase.Create(
            budgetId: budget.Id,
            userId: user.Id,
            chatId: chat.Id,
            categoryId: category.Id,
            amount: 100m,
            label: "food",
            comment: Option.None<string>(),
            telegramMessageId: NextId()));

        var p2 = await purchaseRepo.Create(purchase: Purchase.Create(
            budgetId: budget.Id,
            userId: user.Id,
            chatId: chat.Id,
            categoryId: category.Id,
            amount: 200m,
            label: "taxi",
            comment: Option.None<string>(),
            telegramMessageId: NextId()));

        // Act
        var results = await purchaseRepo.GetByBudget(
            budgetId: budget.Id,
            from: null,
            to: null);

        await ctx.UnitOfWork.Commit();

        // Assert
        results.Should().HaveCount(2);
        results.Should().Contain(p => p.Id == p1.Id);
        results.Should().Contain(p => p.Id == p2.Id);
    }

    [Fact]
    public async Task GetByBudget_WhenFilteredByDateRange_ReturnsOnlyMatchingPurchases()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var (budget, user, chat, category) = await CreatePrerequisitesAsync(ctx);
        var purchaseRepo = ctx.Resolve<IPurchaseRepository>();

        await purchaseRepo.Create(purchase: Purchase.Create(
            budgetId: budget.Id,
            userId: user.Id,
            chatId: chat.Id,
            categoryId: category.Id,
            amount: 50m,
            label: "old",
            comment: Option.None<string>(),
            telegramMessageId: NextId()));

        await ctx.UnitOfWork.Commit();

        // Act — query with a future "from" date that excludes all records
        await using var queryCtx = await this.BeginAsync();
        var results = await queryCtx.Resolve<IPurchaseRepository>().GetByBudget(
            budgetId: budget.Id,
            from: DateTimeOffset.UtcNow.AddDays(1),
            to: null);

        await queryCtx.UnitOfWork.Commit();

        // Assert
        results.Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_WhenPurchaseExists_DeletesAndReturnsTrue()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var (budget, user, chat, category) = await CreatePrerequisitesAsync(ctx);

        var purchase = Purchase.Create(
            budgetId: budget.Id,
            userId: user.Id,
            chatId: chat.Id,
            categoryId: category.Id,
            amount: 99m,
            label: "snacks",
            comment: Option.None<string>(),
            telegramMessageId: NextId());

        var purchaseRepo = ctx.Resolve<IPurchaseRepository>();
        var stored = await purchaseRepo.Create(purchase: purchase);

        // Act
        var deleted = await purchaseRepo.Delete(id: stored.Id);

        await ctx.UnitOfWork.Commit();

        // Assert
        deleted.Should().BeTrue();

        await using var verifyCtx = await this.BeginAsync();
        var results = await verifyCtx.Resolve<IPurchaseRepository>().GetByBudget(
            budgetId: budget.Id,
            from: null,
            to: null);
        await verifyCtx.UnitOfWork.Commit();

        results.Should().NotContain(p => p.Id == stored.Id);
    }

    [Fact]
    public async Task Delete_WhenPurchaseDoesNotExist_ReturnsFalse()
    {
        // Arrange & Act
        await using var ctx = await this.BeginAsync();
        var deleted = await ctx.Resolve<IPurchaseRepository>().Delete(id: Guid.NewGuid());

        await ctx.UnitOfWork.Commit();

        // Assert
        deleted.Should().BeFalse();
    }

    private static async Task<(Budget budget, Domain.Entities.User user, Chat chat, Category category)>
        CreatePrerequisitesAsync(TestScope ctx)
    {
        var userRepo = ctx.Resolve<IUserRepository>();
        var budgetRepo = ctx.Resolve<IBudgetRepository>();
        var chatRepo = ctx.Resolve<IChatRepository>();
        var categoryRepo = ctx.Resolve<ICategoryRepository>();

        var user = await userRepo.Upsert(
            telegramUserId: NextId(),
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());

        var budget = await budgetRepo.Create(budget: Budget.Create(ownerId: user.Id, name: "Personal", currency: "EUR", isPersonal: true));

        var chat = await chatRepo.Upsert(
            telegramChatId: NextId(),
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        var categories = await categoryRepo.GetSystemCategories();
        var category = categories[0];

        return (budget, user, chat, category);
    }

    private static long nextId = 400_000_000L;
    private static long NextId() => Interlocked.Increment(ref nextId);
}
