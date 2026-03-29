using FluentAssertions;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Tests.Fixtures;
using Optional;

namespace MyMoneyTrackingBot.Infrastructure.Tests.Repositories;

public sealed class DapperBudgetRepositoryTests(PostgreSqlContainerFixture fixture)
    : RepositoryTestBase(fixture)
{
    [Fact]
    public async Task Create_WhenCalled_StoresBudgetAndReturnsIt()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var user = await CreateUserAsync(ctx);
        var budget = Budget.Create(
            ownerId: user.Id,
            name: "Vacation Fund",
            currency: "USD");

        // Act
        var stored = await ctx.Resolve<IBudgetRepository>().Create(budget: budget);

        await ctx.UnitOfWork.Commit();

        // Assert
        stored.Id.Should().Be(budget.Id);
        stored.Name.Should().Be("Vacation Fund");
        stored.OwnerId.Should().Be(user.Id);
        stored.Currency.Should().Be("USD");
        stored.CreatedAt.Should().BeAfter(DateTimeOffset.UtcNow.AddMinutes(-1));
        stored.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task GetById_WhenBudgetExists_ReturnsBudget()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var user = await CreateUserAsync(ctx);
        var budgetRepo = ctx.Resolve<IBudgetRepository>();
        var created = await budgetRepo.Create(budget: Budget.Create(ownerId: user.Id, name: "Personal", currency: "EUR", isPersonal: true));

        // Act
        var result = await budgetRepo.GetById(id: created.Id);

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeTrue();
        var budget = result.Match(some: b => b, none: () => null!);
        budget.Id.Should().Be(created.Id);
        budget.Name.Should().Be(Budget.DefaultPersonalName);
        budget.OwnerId.Should().Be(user.Id);
    }

    [Fact]
    public async Task GetById_WhenBudgetDoesNotExist_ReturnsNone()
    {
        // Arrange & Act
        await using var ctx = await this.BeginAsync();
        var result = await ctx.Resolve<IBudgetRepository>().GetById(id: Guid.NewGuid());

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeFalse();
    }

    [Fact]
    public async Task AddMember_WhenCalled_StoresMemberRecord()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var user = await CreateUserAsync(ctx);
        var budgetRepo = ctx.Resolve<IBudgetRepository>();
        var budget = await budgetRepo.Create(budget: Budget.Create(ownerId: user.Id, name: "Personal", currency: "EUR", isPersonal: true));
        var member = BudgetMember.CreateOwner(
            budgetId: budget.Id,
            userId: user.Id);

        // Act
        await budgetRepo.AddMember(member: member);

        await ctx.UnitOfWork.Commit();

        // Assert — verify via GetMembers
        await using var verifyCtx = await this.BeginAsync();
        var members = await verifyCtx.Resolve<IBudgetRepository>().GetMembers(budgetId: budget.Id);
        await verifyCtx.UnitOfWork.Commit();

        members.Should().ContainSingle();
        members[0].BudgetId.Should().Be(budget.Id);
        members[0].UserId.Should().Be(user.Id);
        members[0].Role.Should().Be(BudgetMemberRole.Owner);
    }

    [Fact]
    public async Task GetMembers_WhenMultipleMembersAdded_ReturnsAllMembers()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var owner = await CreateUserAsync(ctx);
        var contributor = await CreateUserAsync(ctx);
        var budgetRepo = ctx.Resolve<IBudgetRepository>();
        var budget = await budgetRepo.Create(budget: Budget.Create(ownerId: owner.Id, name: "Personal", currency: "EUR", isPersonal: true));
        await budgetRepo.AddMember(member: BudgetMember.CreateOwner(budgetId: budget.Id, userId: owner.Id));
        await budgetRepo.AddMember(member: BudgetMember.CreateContributor(budgetId: budget.Id, userId: contributor.Id));

        // Act
        var members = await budgetRepo.GetMembers(budgetId: budget.Id);

        await ctx.UnitOfWork.Commit();

        // Assert
        members.Should().HaveCount(2);
        members.Should().Contain(m => m.UserId == owner.Id && m.Role == BudgetMemberRole.Owner);
        members.Should().Contain(m => m.UserId == contributor.Id && m.Role == BudgetMemberRole.Contributor);
    }

    [Fact]
    public async Task IsMember_WhenUserIsBudgetMember_ReturnsTrue()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var user = await CreateUserAsync(ctx);
        var budgetRepo = ctx.Resolve<IBudgetRepository>();
        var budget = await budgetRepo.Create(budget: Budget.Create(ownerId: user.Id, name: "Personal", currency: "EUR", isPersonal: true));
        await budgetRepo.AddMember(member: BudgetMember.CreateOwner(budgetId: budget.Id, userId: user.Id));

        // Act
        var result = await budgetRepo.IsMember(
            budgetId: budget.Id,
            userId: user.Id);

        await ctx.UnitOfWork.Commit();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsMember_WhenUserIsNotBudgetMember_ReturnsFalse()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var user = await CreateUserAsync(ctx);
        var budgetRepo = ctx.Resolve<IBudgetRepository>();
        var budget = await budgetRepo.Create(budget: Budget.Create(ownerId: user.Id, name: "Personal", currency: "EUR", isPersonal: true));

        // Act — user is NOT added as member
        var result = await budgetRepo.IsMember(
            budgetId: budget.Id,
            userId: user.Id);

        await ctx.UnitOfWork.Commit();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetPersonalBudgetForUser_WhenOwnerHasPersonalBudget_ReturnsBudget()
    {
        // Arrange — personal budget query uses: WHERE owner_id = @UserId AND name = 'Personal'
        await using var ctx = await this.BeginAsync();
        var user = await CreateUserAsync(ctx);
        var budgetRepo = ctx.Resolve<IBudgetRepository>();
        var created = await budgetRepo.Create(budget: Budget.Create(ownerId: user.Id, name: "Personal", currency: "EUR", isPersonal: true));

        // Act
        var result = await budgetRepo.GetPersonalBudgetForUser(userId: user.Id);

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeTrue();
        var budget = result.Match(some: b => b, none: () => null!);
        budget.Id.Should().Be(created.Id);
        budget.Name.Should().Be(Budget.DefaultPersonalName);
        budget.OwnerId.Should().Be(user.Id);
    }

    [Fact]
    public async Task GetPersonalBudgetForUser_WhenUserHasNoBudget_ReturnsNone()
    {
        // Arrange & Act
        await using var ctx = await this.BeginAsync();
        var user = await CreateUserAsync(ctx);
        var result = await ctx.Resolve<IBudgetRepository>().GetPersonalBudgetForUser(userId: user.Id);

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeFalse();
    }

    [Fact]
    public async Task GetActiveBudgetForChat_WhenActiveBudgetIsSet_ReturnsBudget()
    {
        // Arrange — GetActiveBudgetForChat queries via: JOIN chats ON active_budget_id WHERE c.id = @ChatId
        await using var ctx = await this.BeginAsync();
        var user = await CreateUserAsync(ctx);
        var budgetRepo = ctx.Resolve<IBudgetRepository>();
        var chatRepo = ctx.Resolve<IChatRepository>();

        var budget = await budgetRepo.Create(budget: Budget.Create(ownerId: user.Id, name: "Personal", currency: "EUR", isPersonal: true));

        var chat = await chatRepo.Upsert(
            telegramChatId: NextId(),
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        await chatRepo.SetActiveBudget(
            chatId: chat.Id,
            budgetId: budget.Id);

        // Act
        var result = await budgetRepo.GetActiveBudgetForChat(chatId: chat.Id);

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeTrue();
        var activeBudget = result.Match(some: b => b, none: () => null!);
        activeBudget.Id.Should().Be(budget.Id);
        activeBudget.OwnerId.Should().Be(user.Id);
    }

    [Fact]
    public async Task GetActiveBudgetForChat_WhenNoActiveBudgetSet_ReturnsNone()
    {
        // Arrange
        await using var ctx = await this.BeginAsync();
        var chatRepo = ctx.Resolve<IChatRepository>();

        var chat = await chatRepo.Upsert(
            telegramChatId: NextId(),
            isGroup: false,
            title: Option.None<string>(),
            activeBudgetId: Option.None<Guid>());

        // Act
        var result = await ctx.Resolve<IBudgetRepository>().GetActiveBudgetForChat(chatId: chat.Id);

        await ctx.UnitOfWork.Commit();

        // Assert
        result.HasValue.Should().BeFalse();
    }

    private static async Task<Domain.Entities.User> CreateUserAsync(TestScope ctx)
    {
        return await ctx.Resolve<IUserRepository>().Upsert(
            telegramUserId: NextId(),
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());
    }

    private static long nextId = 300_000_000L;
    private static long NextId() => Interlocked.Increment(ref nextId);
}
