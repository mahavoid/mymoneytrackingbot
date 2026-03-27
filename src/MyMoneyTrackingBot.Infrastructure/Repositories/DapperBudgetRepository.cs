using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Data;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.ExistsBudgetMember;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.InsertBudget;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.InsertBudgetMember;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectActiveBudgetForChat;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectBudgetById;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectBudgetMembers;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectBudgetsByUser;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Budgets.SelectPersonalBudgetForUser;
using Optional;

namespace MyMoneyTrackingBot.Infrastructure.Repositories;

internal sealed class DapperBudgetRepository : IBudgetRepository
{
    private readonly DapperUnitOfWork unitOfWork;
    private readonly SelectBudgetByIdSqlCommand selectById;
    private readonly SelectActiveBudgetForChatSqlCommand selectActiveBudgetForChat;
    private readonly SelectPersonalBudgetForUserSqlCommand selectPersonalBudgetForUser;
    private readonly InsertBudgetSqlCommand insertBudget;
    private readonly InsertBudgetMemberSqlCommand insertBudgetMember;
    private readonly SelectBudgetMembersSqlCommand selectBudgetMembers;
    private readonly ExistsBudgetMemberSqlCommand existsBudgetMember;
    private readonly SelectBudgetsByUserSqlCommand selectBudgetsByUser;

    public DapperBudgetRepository(
        DapperUnitOfWork unitOfWork,
        SelectBudgetByIdSqlCommand selectById,
        SelectActiveBudgetForChatSqlCommand selectActiveBudgetForChat,
        SelectPersonalBudgetForUserSqlCommand selectPersonalBudgetForUser,
        InsertBudgetSqlCommand insertBudget,
        InsertBudgetMemberSqlCommand insertBudgetMember,
        SelectBudgetMembersSqlCommand selectBudgetMembers,
        ExistsBudgetMemberSqlCommand existsBudgetMember,
        SelectBudgetsByUserSqlCommand selectBudgetsByUser)
    {
        this.unitOfWork = unitOfWork;
        this.selectById = selectById;
        this.selectActiveBudgetForChat = selectActiveBudgetForChat;
        this.selectPersonalBudgetForUser = selectPersonalBudgetForUser;
        this.insertBudget = insertBudget;
        this.insertBudgetMember = insertBudgetMember;
        this.selectBudgetMembers = selectBudgetMembers;
        this.existsBudgetMember = existsBudgetMember;
        this.selectBudgetsByUser = selectBudgetsByUser;
    }

    public async Task<Option<Budget>> GetById(
        Guid id,
        CancellationToken ct = default)
    {
        var row = await this.selectById.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectBudgetByIdSqlCommand.Parameters(
                Id: id),
            ct: ct);

        return row is not null
            ? MapToBudget(row: row).Some()
            : Option.None<Budget>();
    }

    public async Task<Option<Budget>> GetActiveBudgetForChat(
        Guid chatId,
        CancellationToken ct = default)
    {
        var row = await this.selectActiveBudgetForChat.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectActiveBudgetForChatSqlCommand.Parameters(
                ChatId: chatId),
            ct: ct);

        return row is not null
            ? MapToBudget(row: row).Some()
            : Option.None<Budget>();
    }

    public async Task<Option<Budget>> GetPersonalBudgetForUser(
        Guid userId,
        CancellationToken ct = default)
    {
        var row = await this.selectPersonalBudgetForUser.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectPersonalBudgetForUserSqlCommand.Parameters(
                UserId: userId),
            ct: ct);

        return row is not null
            ? MapToBudget(row: row).Some()
            : Option.None<Budget>();
    }

    public async Task<Budget> Create(
        Budget budget,
        CancellationToken ct = default)
    {
        var row = await this.insertBudget.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new InsertBudgetSqlCommand.Parameters(
                Id: budget.Id,
                Name: budget.Name,
                OwnerId: budget.OwnerId,
                Currency: budget.Currency,
                CreatedAt: budget.CreatedAt,
                IsPersonal: budget.IsPersonal),
            ct: ct);

        return MapToBudget(row: row);
    }

    public async Task AddMember(
        BudgetMember member,
        CancellationToken ct = default)
    {
        var role = member.Role switch
        {
            BudgetMemberRole.Owner => "owner",
            BudgetMemberRole.Contributor => "contributor",
            _ => throw new ArgumentOutOfRangeException(
                paramName: nameof(member),
                message: $"Unknown budget member role: '{member.Role}'.")
        };

        await this.insertBudgetMember.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new InsertBudgetMemberSqlCommand.Parameters(
                BudgetId: member.BudgetId,
                UserId: member.UserId,
                Role: role,
                JoinedAt: member.JoinedAt),
            ct: ct);
    }

    public async Task<IReadOnlyList<BudgetMember>> GetMembers(
        Guid budgetId,
        CancellationToken ct = default)
    {
        var rows = await this.selectBudgetMembers.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectBudgetMembersSqlCommand.Parameters(
                BudgetId: budgetId),
            ct: ct);

        return rows
            .Select(row => MapToBudgetMember(row: row))
            .ToList();
    }

    public async Task<bool> IsMember(
        Guid budgetId,
        Guid userId,
        CancellationToken ct = default)
    {
        return await this.existsBudgetMember.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new ExistsBudgetMemberSqlCommand.Parameters(
                BudgetId: budgetId,
                UserId: userId),
            ct: ct);
    }

    public async Task<IReadOnlyList<Budget>> GetByUser(
        Guid userId,
        CancellationToken ct = default)
    {
        var rows = await this.selectBudgetsByUser.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectBudgetsByUserSqlCommand.Parameters(
                UserId: userId),
            ct: ct);

        return rows
            .Select(row => MapToBudget(row: row))
            .ToList();
    }

    private static Budget MapToBudget(BudgetRow row)
    {
        return Budget.Reconstitute(
            id: row.Id,
            name: row.Name,
            ownerId: row.OwnerId,
            currency: row.Currency,
            createdAt: row.CreatedAt,
            isPersonal: row.IsPersonal);
    }

    private static BudgetMember MapToBudgetMember(BudgetMemberRow row)
    {
        return BudgetMember.Reconstitute(
            budgetId: row.BudgetId,
            userId: row.UserId,
            role: row.Role,
            joinedAt: row.JoinedAt);
    }
}
