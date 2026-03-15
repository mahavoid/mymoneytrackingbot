using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Tests.Entities;

public class UserTests
{
    [Fact]
    public void Create_SetsAllProperties()
    {
        var user = User.Create(
            telegramUserId: 123456789L,
            telegramUsername: "john_doe".Some(),
            personalChatId: 987654321L.Some());

        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal(123456789L, user.TelegramUserId);
        Assert.Equal("john_doe".Some(), user.TelegramUsername);
        Assert.Equal(987654321L.Some(), user.PersonalChatId);
        Assert.NotEqual(default, user.CreatedAt);
    }

    [Fact]
    public void Create_WithNoneUsernameAndNoPersonalChat_Succeeds()
    {
        var user = User.Create(
            telegramUserId: 123456789L,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());

        Assert.Equal(Option.None<string>(), user.TelegramUsername);
        Assert.Equal(Option.None<long>(), user.PersonalChatId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-999)]
    public void Create_WithNonPositiveTelegramUserId_ThrowsArgumentOutOfRangeException(long telegramUserId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => User.Create(
            telegramUserId: telegramUserId,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>()));
    }

    [Fact]
    public void CreateStub_SetsOnlyTelegramUserIdAndCreatedAt()
    {
        var user = User.CreateStub(123456789L);

        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal(123456789L, user.TelegramUserId);
        Assert.Equal(Option.None<string>(), user.TelegramUsername);
        Assert.Equal(Option.None<long>(), user.PersonalChatId);
        Assert.NotEqual(default, user.CreatedAt);
    }

    [Fact]
    public void CreateStub_WithNonPositiveTelegramUserId_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => User.CreateStub(0L));
    }
}
