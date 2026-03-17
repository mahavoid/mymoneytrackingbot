using FluentAssertions;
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
        this.sut = new UserService(
            userRepository: this.userRepository,
            unitOfWork: this.unitOfWork);
    }

    [Fact]
    public async Task EnsureUserExists_ReturnsDto_WithCorrectFields()
    {
        // Arrange
        var user = User.Create(
            telegramUserId: 100L,
            telegramUsername: "alice".Some(),
            personalChatId: Option.None<long>());
        this.userRepository
            .Upsert(
                telegramUserId: Arg.Any<long>(),
                telegramUsername: Arg.Any<Option<string>>(),
                personalChatId: Arg.Any<Option<long>>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(user);

        // Act
        var result = await this.sut.EnsureUserExists(
            telegramUserId: 100L,
            telegramUsername: "alice".Some(),
            personalChatId: Option.None<long>());

        // Assert
        result.Id.Should().Be(user.Id);
        result.TelegramUserId.Should().Be(100L);
        result.TelegramUsername.Should().Be("alice".Some());
        result.PersonalChatId.Should().Be(Option.None<long>());
    }

    [Fact]
    public async Task EnsureUserExists_BeginsAndCommitsTransaction()
    {
        // Arrange
        var user = User.Create(
            telegramUserId: 100L,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());
        this.userRepository
            .Upsert(
                telegramUserId: Arg.Any<long>(),
                telegramUsername: Arg.Any<Option<string>>(),
                personalChatId: Arg.Any<Option<long>>(),
                ct: Arg.Any<CancellationToken>())
            .Returns(user);

        // Act
        await this.sut.EnsureUserExists(
            telegramUserId: 100L,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());

        // Assert
        await this.unitOfWork.Received(1).Begin(Arg.Any<CancellationToken>());
        await this.unitOfWork.Received(1).Commit(Arg.Any<CancellationToken>());
        await this.unitOfWork.DidNotReceive().Rollback(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureUserExists_RollsBack_WhenRepositoryThrows()
    {
        // Arrange
        this.userRepository
            .Upsert(
                telegramUserId: Arg.Any<long>(),
                telegramUsername: Arg.Any<Option<string>>(),
                personalChatId: Arg.Any<Option<long>>(),
                ct: Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("db error"));

        // Act
        var act = () => this.sut.EnsureUserExists(
            telegramUserId: 100L,
            telegramUsername: Option.None<string>(),
            personalChatId: Option.None<long>());

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        await this.unitOfWork.Received(1).Rollback(Arg.Any<CancellationToken>());
        await this.unitOfWork.DidNotReceive().Commit(Arg.Any<CancellationToken>());
    }
}
