using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;

namespace MyMoneyTrackingBot.Infrastructure.Services;

internal sealed class KeywordCategorizationService : IPurchaseCategorizationService
{
    private const string FallbackCategoryName = "Не указано";
    private const int MaxThreshold = 3;

    private readonly ICategoryRepository categoryRepository;

    public KeywordCategorizationService(ICategoryRepository categoryRepository)
    {
        this.categoryRepository = categoryRepository;
    }

    public async Task<Category> CategorizePurchase(
        string label,
        CancellationToken ct = default)
    {
        var categories = await this.categoryRepository.GetSystemCategories(ct: ct);
        var lower = label.ToLowerInvariant();

        Category? bestCategory = null;
        var bestDistance = int.MaxValue;
        var bestKeywordLength = 0;

        foreach (var category in categories)
        {
            foreach (var keyword in category.Keywords)
            {
                var threshold = ComputeThreshold(keyword: keyword);
                var distance = ComputeLevenshtein(
                    source: lower,
                    target: keyword);

                if (distance > threshold)
                    continue;

                if (distance < bestDistance || (distance == bestDistance && keyword.Length > bestKeywordLength))
                {
                    bestCategory = category;
                    bestDistance = distance;
                    bestKeywordLength = keyword.Length;
                }
            }
        }

        return bestCategory
            ?? categories.FirstOrDefault(c => c.Name == FallbackCategoryName)
            ?? categories.First(c => c.Keywords.Count == 0);
    }

    // Threshold scales with keyword length (1 edit per 4 chars), capped at MaxThreshold.
    // Short keywords (≤3 chars) require an exact match.
    private static int ComputeThreshold(string keyword) =>
        Math.Min(MaxThreshold, keyword.Length / 4);

    private static int ComputeLevenshtein(string source, string target)
    {
        var n = source.Length;
        var m = target.Length;

        if (n == 0) return m;
        if (m == 0) return n;

        var previous = new int[m + 1];
        var current = new int[m + 1];

        for (var j = 0; j <= m; j++)
            previous[j] = j;

        for (var i = 1; i <= n; i++)
        {
            current[0] = i;
            for (var j = 1; j <= m; j++)
            {
                var cost = source[i - 1] == target[j - 1] ? 0 : 1;
                current[j] = Math.Min(
                    val1: current[j - 1] + 1,
                    val2: Math.Min(
                        val1: previous[j] + 1,
                        val2: previous[j - 1] + cost));
            }

            (previous, current) = (current, previous);
        }

        return previous[m];
    }
}
