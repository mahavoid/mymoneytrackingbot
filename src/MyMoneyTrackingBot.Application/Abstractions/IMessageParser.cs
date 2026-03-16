using Optional;
using MyMoneyTrackingBot.Application.DTOs;

namespace MyMoneyTrackingBot.Application.Abstractions;

public interface IMessageParser
{
    Option<ParseResult> Parse(string text);
}
