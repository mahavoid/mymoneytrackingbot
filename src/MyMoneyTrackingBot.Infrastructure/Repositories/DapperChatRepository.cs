using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Data;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats.SelectChatByTelegramChatId;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats.SetActiveBudget;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Chats.UpsertChat;
using Optional;

namespace MyMoneyTrackingBot.Infrastructure.Repositories;

internal sealed class DapperChatRepository : IChatRepository
{
    private readonly DapperUnitOfWork unitOfWork;
    private readonly SelectChatByTelegramChatIdSqlCommand selectByTelegramChatId;
    private readonly UpsertChatSqlCommand upsertChat;
    private readonly SetActiveBudgetSqlCommand setActiveBudget;

    public DapperChatRepository(
        DapperUnitOfWork unitOfWork,
        SelectChatByTelegramChatIdSqlCommand selectByTelegramChatId,
        UpsertChatSqlCommand upsertChat,
        SetActiveBudgetSqlCommand setActiveBudget)
    {
        this.unitOfWork = unitOfWork;
        this.selectByTelegramChatId = selectByTelegramChatId;
        this.upsertChat = upsertChat;
        this.setActiveBudget = setActiveBudget;
    }

    public async Task<Option<Chat>> GetByTelegramChatId(
        long telegramChatId,
        CancellationToken ct = default)
    {
        var row = await this.selectByTelegramChatId.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectChatByTelegramChatIdSqlCommand.Parameters(
                TelegramChatId: telegramChatId),
            ct: ct);

        return row is not null
            ? MapToChat(row: row).Some()
            : Option.None<Chat>();
    }

    public async Task<Chat> Upsert(
        long telegramChatId,
        bool isGroup,
        Option<string> title,
        Option<Guid> activeBudgetId,
        CancellationToken ct = default)
    {
        var row = await this.upsertChat.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new UpsertChatSqlCommand.Parameters(
                Id: Guid.NewGuid(),
                TelegramChatId: telegramChatId,
                IsGroup: isGroup,
                Title: title.Match(
                    some: t => t,
                    none: () => (string?)null),
                ActiveBudgetId: activeBudgetId.Match(
                    some: ab => ab,
                    none: () => (Guid?)null)),
            ct: ct);

        return MapToChat(row: row);
    }

    public async Task SetActiveBudget(
        Guid chatId,
        Guid budgetId,
        CancellationToken ct = default)
    {
        await this.setActiveBudget.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SetActiveBudgetSqlCommand.Parameters(
                ChatId: chatId,
                BudgetId: budgetId),
            ct: ct);
    }

    private static Chat MapToChat(ChatRow row)
    {
        return Chat.Reconstitute(
            id: row.Id,
            telegramChatId: row.TelegramChatId,
            isGroup: row.IsGroup,
            title: row.Title,
            activeBudgetId: row.ActiveBudgetId);
    }
}
