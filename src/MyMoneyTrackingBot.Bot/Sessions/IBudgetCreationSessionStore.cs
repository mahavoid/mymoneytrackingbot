namespace MyMoneyTrackingBot.Bot.Sessions;

public interface IBudgetCreationSessionStore
{
    void Set(long userId, long chatId, CreateBudgetSession session);
    bool TryGet(long userId, long chatId, out CreateBudgetSession? session);
    void Remove(long userId, long chatId);
}
