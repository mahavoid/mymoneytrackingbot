using System.Collections.Concurrent;

namespace MyMoneyTrackingBot.Bot.Sessions;

public sealed class BudgetCreationSessionStore : IBudgetCreationSessionStore
{
    private readonly ConcurrentDictionary<(long userId, long chatId), CreateBudgetSession> sessions = new();

    public void Set(long userId, long chatId, CreateBudgetSession session) =>
        this.sessions[(userId, chatId)] = session;

    public bool TryGet(long userId, long chatId, out CreateBudgetSession? session) =>
        this.sessions.TryGetValue((userId, chatId), out session);

    public void Remove(long userId, long chatId) =>
        this.sessions.TryRemove((userId, chatId), out _);
}
