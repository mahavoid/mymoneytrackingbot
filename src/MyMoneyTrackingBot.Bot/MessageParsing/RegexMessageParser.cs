using System.Globalization;
using System.Text.RegularExpressions;

namespace MyMoneyTrackingBot.Bot.MessageParsing;

/// <summary>
/// Parses plain-text Telegram messages into purchase lines.
///
/// Accepted amount formats (per BOT_COMMANDS.md):
///   - Integer:              500    → 500.00
///   - Decimal (dot):        12.50  → 12.50
///   - Decimal (comma):      12,50  → 12.50  (comma + non-3-digit group = decimal)
///   - Thousands (comma):    1,000  → 1000.00 (comma + exactly 3 digits = thousands)
///   - Combo:                1,000.50 → 1000.50
///
/// Lines starting with '#' are silently ignored (comment-only lines).
/// Lines that do not match the amount+label pattern are silently skipped.
/// </summary>
public sealed partial class RegexMessageParser
{
    // Matches: <amount_token> <label_text> [' # ' <comment_text>]
    // - amount_token: non-whitespace characters (validated separately)
    // - label_text:   trimmed text before optional ' # ' separator
    // - comment_text: text after ' # '; null when absent
    [GeneratedRegex(
        pattern: @"^(\S+)\s+(.+?)(?:\s+#\s+(\S.*\S|\S))?$",
        options: RegexOptions.None,
        cultureName: "")]
    private static partial Regex LinePattern();

    // Thousands: e.g. 1,000 / 1,000,000 / 1,000.50
    [GeneratedRegex(
        pattern: @"^\d{1,3}(,\d{3})+(\.\d+)?$",
        options: RegexOptions.None,
        cultureName: "")]
    private static partial Regex ThousandsPattern();

    // Currency prefix: optional 3-letter token at the start of the label, case-insensitive, e.g. "RUB groceries" or "rub groceries"
    // Group 1 = currency code, Group 2 = remainder label (may be absent when only currency given)
    [GeneratedRegex(
        pattern: @"^([A-Z]{3})(?:\s+(.+))?$",
        options: RegexOptions.IgnoreCase,
        cultureName: "")]
    private static partial Regex CurrencyPrefixPattern();

    // Matches a single token in a calculator expression: either a number (with optional decimal) or an operator
    [GeneratedRegex(
        pattern: @"\d+(?:[.,]\d+)?|[+\-*/]",
        options: RegexOptions.None,
        cultureName: "")]
    private static partial Regex ExpressionTokenPattern();

    public IReadOnlyList<ParsedPurchaseLine> Parse(string messageText)
    {
        var lines = messageText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var results = new List<ParsedPurchaseLine>(lines.Length);

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();

            if (line.StartsWith('#'))
                continue;

            var parsed = TryParseLine(line);

            if (parsed is not null)
                results.Add(parsed);
        }

        return results;
    }

    private static ParsedPurchaseLine? TryParseLine(string line)
    {
        var match = LinePattern().Match(line);

        if (!match.Success)
            return null;

        var amountToken = match.Groups[1].Value;
        var rawLabel = match.Groups[2].Value.TrimEnd();
        var commentGroup = match.Groups[3];
        var comment = commentGroup.Success && !string.IsNullOrWhiteSpace(commentGroup.Value)
            ? commentGroup.Value.Trim()
            : null;

        var amount = TryParseAmount(amountToken);

        if (amount is null)
            return null;

        var currencyMatch = CurrencyPrefixPattern().Match(rawLabel);
        string? currency = null;
        string label;

        if (currencyMatch.Success)
        {
            var remainder = currencyMatch.Groups[2].Value.Trim();

            if (string.IsNullOrEmpty(remainder))
                return null; // currency token with no label

            currency = currencyMatch.Groups[1].Value.ToUpperInvariant();
            label = remainder;
        }
        else
        {
            label = rawLabel;
        }

        return new ParsedPurchaseLine(
            Amount: amount.Value,
            Label: label,
            Currency: currency,
            Comment: comment);
    }

    private static decimal? TryParseAmount(string token)
    {
        if (token.StartsWith('='))
            return TryEvaluateExpression(token[1..]);

        // Thousands format: digits{1-3} followed by one or more (,digits{3}) groups
        // optionally followed by a dot-decimal part, e.g. 1,000 / 1,000,000 / 1,000.50
        if (ThousandsPattern().IsMatch(token))
        {
            var normalised = token.Replace(",", string.Empty);
            return decimal.TryParse(
                s: normalised,
                style: NumberStyles.Number,
                provider: CultureInfo.InvariantCulture,
                result: out var value)
                ? value
                : null;
        }

        // Decimal comma format: digits,digits where the part after the comma is NOT exactly 3 digits
        // e.g. 12,50 → 12.50 / 12,5 → 12.5 / 12,500 is ambiguous — but matched by ThousandsPattern above
        // only handle single-comma decimal here (no thousands groups)
        if (token.Contains(',') && !token.Contains('.'))
        {
            var normalised = token.Replace(',', '.');
            return decimal.TryParse(
                s: normalised,
                style: NumberStyles.Number,
                provider: CultureInfo.InvariantCulture,
                result: out var value)
                ? value
                : null;
        }

        // Integer or dot-decimal: 500 / 12.50
        return decimal.TryParse(
            s: token,
            style: NumberStyles.Number,
            provider: CultureInfo.InvariantCulture,
            result: out var result)
            ? result
            : null;
    }

    // Evaluates a simple arithmetic expression with +, -, *, / and proper operator precedence.
    // Supports integer and decimal (dot or comma) operands; no parentheses.
    // Returns null for invalid expressions, division by zero, or non-positive results.
    private static decimal? TryEvaluateExpression(string expr)
    {
        if (string.IsNullOrWhiteSpace(expr))
            return null;

        var matches = ExpressionTokenPattern().Matches(expr);

        // At least one token required; total token count must be odd (num [op num]*)
        if (matches.Count == 0 || matches.Count % 2 == 0)
            return null;

        // Ensure the expression contains nothing beyond recognised tokens
        var reconstructed = string.Concat(matches.Cast<Match>().Select(m => m.Value));
        if (reconstructed != expr)
            return null;

        // Two-pass evaluation: resolve * and / immediately, accumulate + and - as terms
        var firstNum = TryParseExpressionNumber(matches[0].Value);
        if (firstNum is null)
            return null;

        decimal current = firstNum.Value;
        char pendingSign = '+';
        var terms = new List<(decimal value, char sign)>(matches.Count / 2 + 1);

        for (var i = 1; i < matches.Count; i += 2)
        {
            var op = matches[i].Value[0];
            var right = TryParseExpressionNumber(matches[i + 1].Value);

            if (right is null)
                return null;

            if (op == '*')
            {
                current *= right.Value;
            }
            else if (op == '/')
            {
                if (right.Value == 0)
                    return null;
                current /= right.Value;
            }
            else
            {
                terms.Add((current, pendingSign));
                current = right.Value;
                pendingSign = op;
            }
        }

        terms.Add((current, pendingSign));

        decimal result = 0;
        foreach (var (value, sign) in terms)
            result += sign == '-' ? -value : value;

        return result > 0 ? result : null;
    }

    private static decimal? TryParseExpressionNumber(string token)
    {
        var normalised = token.Replace(',', '.');
        return decimal.TryParse(
            s: normalised,
            style: NumberStyles.Number,
            provider: CultureInfo.InvariantCulture,
            result: out var value)
            ? value
            : null;
    }
}
