using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Data;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Users;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Users.SelectUserByTelegramUserId;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Users.UpdateUserDefaultCurrency;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Users.UpsertUser;
using Optional;

namespace MyMoneyTrackingBot.Infrastructure.Repositories;

internal sealed class DapperUserRepository : IUserRepository
{
    private readonly DapperUnitOfWork unitOfWork;
    private readonly SelectUserByTelegramUserIdSqlCommand selectByTelegramUserId;
    private readonly UpsertUserSqlCommand upsertUser;
    private readonly UpdateUserDefaultCurrencySqlCommand updateDefaultCurrency;

    public DapperUserRepository(
        DapperUnitOfWork unitOfWork,
        SelectUserByTelegramUserIdSqlCommand selectByTelegramUserId,
        UpsertUserSqlCommand upsertUser,
        UpdateUserDefaultCurrencySqlCommand updateDefaultCurrency)
    {
        this.unitOfWork = unitOfWork;
        this.selectByTelegramUserId = selectByTelegramUserId;
        this.upsertUser = upsertUser;
        this.updateDefaultCurrency = updateDefaultCurrency;
    }

    public async Task<Option<User>> GetByTelegramUserId(
        long telegramUserId,
        CancellationToken ct = default)
    {
        var row = await this.selectByTelegramUserId.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectUserByTelegramUserIdSqlCommand.Parameters(
                TelegramUserId: telegramUserId),
            ct: ct);

        return row is not null
            ? MapToUser(row: row).Some()
            : Option.None<User>();
    }

    public async Task<User> Upsert(
        long telegramUserId,
        Option<string> telegramUsername,
        Option<long> personalChatId,
        CancellationToken ct = default)
    {
        var row = await this.upsertUser.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new UpsertUserSqlCommand.Parameters(
                Id: Guid.NewGuid(),
                TelegramUserId: telegramUserId,
                TelegramUsername: telegramUsername.Match(
                    some: u => u,
                    none: () => (string?)null),
                PersonalChatId: personalChatId.Match(
                    some: c => (long?)c,
                    none: () => null),
                CreatedAt: DateTimeOffset.UtcNow),
            ct: ct);

        return MapToUser(row: row);
    }

    public async Task SetDefaultCurrency(
        long telegramUserId,
        string currency,
        CancellationToken ct = default)
    {
        await this.updateDefaultCurrency.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new UpdateUserDefaultCurrencySqlCommand.Parameters(
                TelegramUserId: telegramUserId,
                DefaultCurrency: currency),
            ct: ct);
    }

    private static User MapToUser(UserRow row) =>
        User.Reconstitute(
            id: row.Id,
            telegramUserId: row.TelegramUserId,
            telegramUsername: row.TelegramUsername,
            personalChatId: row.PersonalChatId,
            defaultCurrency: row.DefaultCurrency,
            createdAt: row.CreatedAt);
}
