using System.Text.Json;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;
using MyMoneyTrackingBot.Infrastructure.Data;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories.SelectCategoriesByBudget;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories.SelectCategoryById;
using MyMoneyTrackingBot.Infrastructure.SqlCommands.Categories.SelectSystemCategories;
using Optional;

namespace MyMoneyTrackingBot.Infrastructure.Repositories;

internal sealed class DapperCategoryRepository : ICategoryRepository
{
    private readonly DapperUnitOfWork unitOfWork;
    private readonly SelectSystemCategoriesSqlCommand selectSystemCategories;
    private readonly SelectCategoriesByBudgetSqlCommand selectCategoriesByBudget;
    private readonly SelectCategoryByIdSqlCommand selectCategoryById;

    public DapperCategoryRepository(
        DapperUnitOfWork unitOfWork,
        SelectSystemCategoriesSqlCommand selectSystemCategories,
        SelectCategoriesByBudgetSqlCommand selectCategoriesByBudget,
        SelectCategoryByIdSqlCommand selectCategoryById)
    {
        this.unitOfWork = unitOfWork;
        this.selectSystemCategories = selectSystemCategories;
        this.selectCategoriesByBudget = selectCategoriesByBudget;
        this.selectCategoryById = selectCategoryById;
    }

    public async Task<IReadOnlyList<Category>> GetSystemCategories(
        CancellationToken ct = default)
    {
        var rows = await this.selectSystemCategories.Execute(
            unitOfWork: this.unitOfWork,
            ct: ct);

        return rows
            .Select(row => MapToCategory(row: row))
            .ToArray();
    }

    public async Task<IReadOnlyList<Category>> GetByBudget(
        Guid budgetId,
        CancellationToken ct = default)
    {
        var rows = await this.selectCategoriesByBudget.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectCategoriesByBudgetSqlCommand.Parameters(
                BudgetId: budgetId),
            ct: ct);

        return rows
            .Select(row => MapToCategory(row: row))
            .ToArray();
    }

    public async Task<Option<Category>> GetById(
        Guid id,
        CancellationToken ct = default)
    {
        var row = await this.selectCategoryById.Execute(
            unitOfWork: this.unitOfWork,
            parameters: new SelectCategoryByIdSqlCommand.Parameters(
                Id: id),
            ct: ct);

        return row is not null
            ? MapToCategory(row: row).Some()
            : Option.None<Category>();
    }

    private static Category MapToCategory(CategoryRow row)
    {
        var keywords = JsonSerializer.Deserialize<string[]>(json: row.Keywords) ?? [];

        return Category.Reconstitute(
            id: row.Id,
            budgetId: row.BudgetId,
            name: row.Name,
            keywords: keywords,
            isSystem: row.IsSystem,
            createdAt: row.CreatedAt);
    }
}
