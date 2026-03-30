using MyMoneyTrackingBot.Bot.ApiClient.Models;
using ScottPlot;

namespace MyMoneyTrackingBot.Bot.Charts;

public sealed class PieChartGenerator
{
    private const float MinHueDistance = 30f;

    private static float ComputeHue(int index, int total, float? previousHue)
    {
        var hue = index * 360f / total;

        if (previousHue is not null)
        {
            var clockwise = (hue - previousHue.Value + 360f) % 360f;
            var counterClockwise = (previousHue.Value - hue + 360f) % 360f;
            var distance = Math.Min(clockwise, counterClockwise);

            if (distance < MinHueDistance)
                hue = (previousHue.Value + MinHueDistance) % 360f;
        }

        return hue;
    }

    private static Color HslToColor(float hue, float saturation = 0.65f, float lightness = 0.55f)
    {
        var c = (1f - Math.Abs(2f * lightness - 1f)) * saturation;
        var x = c * (1f - Math.Abs(hue / 60f % 2f - 1f));
        var m = lightness - c / 2f;

        float r, g, b;
        if (hue < 60)       { r = c; g = x; b = 0; }
        else if (hue < 120) { r = x; g = c; b = 0; }
        else if (hue < 180) { r = 0; g = c; b = x; }
        else if (hue < 240) { r = 0; g = x; b = c; }
        else if (hue < 300) { r = x; g = 0; b = c; }
        else                { r = c; g = 0; b = x; }

        return new Color(
            red: (byte)((r + m) * 255),
            green: (byte)((g + m) * 255),
            blue: (byte)((b + m) * 255));
    }

    public byte[] Generate(
        BudgetSummaryResponse summary,
        DateOnly from,
        DateOnly to)
    {
        var categories = summary.Categories
            .Where(c => c.TotalAmount > 0)
            .ToList();

        if (categories.Count == 0)
            return [];

        var slices = new List<PieSlice>(categories.Count);
        float? previousHue = null;

        for (var i = 0; i < categories.Count; i++)
        {
            var category = categories[i];
            var hue = ComputeHue(index: i, total: categories.Count, previousHue: previousHue);
            previousHue = hue;

            slices.Add(new PieSlice
            {
                Value = (double)category.TotalAmount,
                FillColor = HslToColor(hue: hue),
                Label = $"{category.CategoryName}\n{category.TotalAmount:F2} {summary.Currency}",
                LegendText = $"{category.CategoryName}: {category.TotalAmount:F2} {summary.Currency}",
            });
        }

        var plt = new Plot();

        plt.Add.Pie(slices);

        var dateRange = from == to
            ? from.ToString("MMM d, yyyy")
            : $"{from:MMM d} – {to:MMM d, yyyy}";

        plt.Title($"{dateRange}  •  Total: {summary.TotalAmount:F2} {summary.Currency}");
        plt.ShowLegend();
        plt.HideAxesAndGrid();

        return plt.GetImageBytes(width: 900, height: 650, format: ImageFormat.Png);
    }
}
