using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Optional;
using MyMoneyTrackingBot.Application.Abstractions;
using MyMoneyTrackingBot.Application.Services;
using MyMoneyTrackingBot.Domain.Entities;
using MyMoneyTrackingBot.Domain.Repositories;

namespace MyMoneyTrackingBot.Application.Tests.Services;

public sealed class UserServiceTests
{
    private readonly IUserRepository userRepository = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly UserService sut;

    public UserServiceTests()
    {
        sut = new UserService(
            userRepository: userRepository,
            unitOfWork: unitOfWork);
    }

    [Fact]
    public async Task EnsureUserExists_ReturnsDto_WithCorrectFields()
    {
        var user = User.Create(
            telegramUserId: 100L,
            telegramUsername: "alice".Some(),
            personalChatId: Option.None<long>());
        userRepository
            .Upsert(
                telegramUserId: Arg.Any<long>(),
                telegramUsername: Arg.Any<Option<string>>(),
                personalChatId: Arg.Any<Option<long>>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(user);

        var result = await sut.EnsureUserExists(
            telegramUserId: 100L,
            telegramUsername: "alice".Some(),
            personalChatId: Option.None<long>());

        Assert.Equal(user.Id, result.Id);
        Assert.Equal(100L, result.TelegramUserId);
        Assert.Equal("alice".Some(), result.TelegramUsername);
        Assert.Equal(Option.None<long>(), result.PersonalChatId);
    }

    [Fact]
    public async Task EnsureUserExists_BeginsAndCommitsTransaction()
    {
        var user = User.Create(
            telegramUserId: 100L,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());
        userRepository
            .Upsert(
                telegramUserId: Arg.Any<long>(),
                telegramUsername: Arg.Any<Option<string>>(),
                personalChatId: Arg.Any<Option<long>>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(user);

        await sut.EnsureUserExists(
            telegramUserId: 100L,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());

        await unitOfWork.Received(1).Begin(Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).Commit(Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().Rollback(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureUserExists_RollsBack_WhenRepositoryThrows()
    {
        userRepository
            .Upsert(
                telegramUserId: Arg.Any<long>(),
                telegramUsername: Arg.Any<Option<string>>(),
                personalChatId: Arg.Any<Option<long>>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("db error"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.EnsureUserExists(
                telegramUserId: 100L,
                telegramUsername: Option.None<string>(),
                personalChatId: Option.None<long>()));

        await unitOfWork.Received(1).Rollback(Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().Commit(Arg.Any<CancellationToken>());
    }
}
