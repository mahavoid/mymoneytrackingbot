using System.Diagnostics.CodeAnalysis;
using Optional;

namespace MyMoneyTrackingBot.Application.DTOs;

[ExcludeFromCodeCoverage]
public sealed record ParseResult(
    decimal Amount,
    string Label,
    Option<string> Comment);
