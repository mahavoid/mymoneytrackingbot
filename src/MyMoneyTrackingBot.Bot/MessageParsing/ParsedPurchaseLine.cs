namespace MyMoneyTrackingBot.Bot.MessageParsing;

public sealed record ParsedPurchaseLine(
    decimal Amount,
    string Label,
    string? Currency,
    string? Comment);
