using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Domain.ValueObjects;
using MyMoneyTrackingBot.Infrastructure.Data;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.DeletePurchaseById;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.DeletePurchasesByMessageReference;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.InsertPurchase;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.SelectPurchasesByBudget;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Purchases.SelectPurchasesByMessageReference;
using Optional;

namespace MyMoneyTrackingBot.Infrastructure.Repositories;

internal sealed class DapperPurchaseRepository : IPurchaseRepository
{
    private readonly DapperUnitOfWork unitOfWork;
    private readonly InsertPurchaseSqlCommand insertPurchase;
    private readonly SelectPurchasesByMessageReferenceSqlCommand selectByMessageReference;
    private readonly DeletePurchasesByMessageReferenceSqlCommand deleteByMessageReference;
    private readonly SelectPurchasesByBudgetSqlCommand selectByBudget;
    private readonly DeletePurchaseByIdSqlCommand deleteById;

    public DapperPurchaseRepository(
        DapperUnitOfWork unitOfWork,
        InsertPurchaseSqlCommand insertPurchase,
        SelectPurchasesByMessageReferenceSqlCommand selectByMessageReference,
        DeletePurchasesByMessageReferenceSqlCommand deleteByMessageReference,
        SelectPurchasesByBudgetSqlCommand selectByBudget,
        DeletePurchaseByIdSqlCommand deleteById)
    {
        this.unitOfWork = unitOfWork;
        this.insertPurchase = insertPurchase;
        this.selectByMessageReference = selectByMessageReference;
        this.deleteByMessageReference = deleteByMessageReference;
        this.selectByBudget = selectByBudget;
        this.deleteById = deleteById;
    }

    public async Task<Purchase> Create(
        Purchase purchase,
        CancellationToken ct = default)
    {
        var row = await this.insertPurchase.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new InsertPurchaseSqlCommand.Parameters(
                Id: purchase.Id,
                BudgetId: purchase.BudgetId,
                UserId: purchase.UserId,
                ChatId: purchase.ChatId,
                CategoryId: purchase.CategoryId,
                Amount: purchase.Amount,
                Label: purchase.Label,
                Comment: purchase.Comment.Match(
                    some: c => c,
                    none: () => (string?)null),
                OriginalAmount: purchase.OriginalAmount.Match(
                    some: a => (decimal?)a,
                    none: () => null),
                OriginalCurrency: purchase.OriginalCurrency.Match(
                    some: c => c,
                    none: () => (string?)null),
                TelegramMessageId: purchase.TelegramMessageId,
                CreatedAt: purchase.CreatedAt),
            ct: ct);

        return MapToPurchase(row: row);
    }

    public async Task<IReadOnlyList<Purchase>> GetByMessageReference(
        MessageReference reference,
        CancellationToken ct = default)
    {
        var rows = await this.selectByMessageReference.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectPurchasesByMessageReferenceSqlCommand.Parameters(
                TelegramChatId: reference.TelegramChatId,
                TelegramMessageId: reference.TelegramMessageId),
            ct: ct);

        return rows
            .Select(row => MapToPurchase(row: row))
            .ToList();
    }

    public async Task<int> DeleteByMessageReference(
        MessageReference reference,
        CancellationToken ct = default)
    {
        return await this.deleteByMessageReference.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new DeletePurchasesByMessageReferenceSqlCommand.Parameters(
                TelegramChatId: reference.TelegramChatId,
                TelegramMessageId: reference.TelegramMessageId),
            ct: ct);
    }

    public async Task<IReadOnlyList<Purchase>> GetByBudget(
        Guid budgetId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken ct = default)
    {
        var rows = await this.selectByBudget.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectPurchasesByBudgetSqlCommand.Parameters(
                BudgetId: budgetId,
                From: from,
                To: to),
            ct: ct);

        return rows
            .Select(row => MapToPurchase(row: row))
            .ToList();
    }

    public async Task<bool> Delete(
        Guid id,
        CancellationToken ct = default)
    {
        var affectedRows = await this.deleteById.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new DeletePurchaseByIdSqlCommand.Parameters(
                Id: id),
            ct: ct);

        return affectedRows > 0;
    }

    private static Purchase MapToPurchase(PurchaseRow row) =>
        Purchase.Reconstitute(
            id: row.Id,
            budgetId: row.BudgetId,
            userId: row.UserId,
            chatId: row.ChatId,
            categoryId: row.CategoryId,
            amount: row.Amount,
            label: row.Label,
            comment: row.Comment,
            originalAmount: row.OriginalAmount,
            originalCurrency: row.OriginalCurrency,
            telegramMessageId: row.TelegramMessageId,
            createdAt: row.CreatedAt);
}
