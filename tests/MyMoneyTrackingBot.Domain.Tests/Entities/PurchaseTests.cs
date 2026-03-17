using FluentAssertions;
using Optional;
using MyMoneyTrackingBot.Domain.Entities;

namespace MyMoneyTrackingBot.Domain.Tests.Entities;

public class PurchaseTests
{
    private static readonly Guid BudgetId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid ChatId = Guid.NewGuid();
    private static readonly Guid CategoryId = Guid.NewGuid();

    [Fact]
    public void Create_SetsAllProperties()
    {
        // Act
        var purchase = Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 500m,
            label: "groceries",
            comment: "weekly shop".Some(),
            telegramMessageId: 42L);

        // Assert
        purchase.Id.Should().NotBe(Guid.Empty);
        purchase.BudgetId.Should().Be(BudgetId);
        purchase.UserId.Should().Be(UserId);
        purchase.ChatId.Should().Be(ChatId);
        purchase.CategoryId.Should().Be(CategoryId);
        purchase.Amount.Should().Be(500m);
        purchase.Label.Should().Be("groceries");
        purchase.Comment.Should().Be("weekly shop".Some());
        purchase.TelegramMessageId.Should().Be(42L);
        purchase.CreatedAt.Should().NotBe(default);
    }

    [Fact]
    public void Create_WithNoneComment_SetsNoneComment()
    {
        // Act
        var purchase = Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "coffee",
            comment: Option.None<string>(),
            telegramMessageId: 1L);

        // Assert
        purchase.Comment.Should().Be(Option.None<string>());
    }

    [Fact]
    public void Create_WithWhitespaceComment_NormalizesToNone()
    {
        // Act
        var purchase = Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "coffee",
            comment: "   ".Some(),
            telegramMessageId: 1L);

        // Assert
        purchase.Comment.Should().Be(Option.None<string>());
    }

    [Fact]
    public void Create_TrimsLabel()
    {
        // Act
        var purchase = Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "  coffee  ",
            comment: Option.None<string>(),
            telegramMessageId: 1L);

        // Assert
        purchase.Label.Should().Be("coffee");
    }

    [Fact]
    public void Create_TrimsComment()
    {
        // Act
        var purchase = Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "coffee",
            comment: "  weekly shop  ".Some(),
            telegramMessageId: 1L);

        // Assert
        purchase.Comment.Should().Be("weekly shop".Some());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-100)]
    public void Create_WithNonPositiveAmount_ThrowsArgumentOutOfRangeException(decimal amount)
    {
        // Act
        var act = () => Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: amount,
            label: "label",
            comment: Option.None<string>(),
            telegramMessageId: 1L);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithEmptyOrWhitespaceLabel_ThrowsArgumentException(string label)
    {
        // Act
        var act = () => Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: label,
            comment: Option.None<string>(),
            telegramMessageId: 1L);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithEmptyBudgetId_ThrowsArgumentException()
    {
        // Act
        var act = () => Purchase.Create(
            budgetId: Guid.Empty,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "label",
            comment: Option.None<string>(),
            telegramMessageId: 1L);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithEmptyUserId_ThrowsArgumentException()
    {
        // Act
        var act = () => Purchase.Create(
            budgetId: BudgetId,
            userId: Guid.Empty,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "label",
            comment: Option.None<string>(),
            telegramMessageId: 1L);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithEmptyChatId_ThrowsArgumentException()
    {
        // Act
        var act = () => Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: Guid.Empty,
            categoryId: CategoryId,
            amount: 100m,
            label: "label",
            comment: Option.None<string>(),
            telegramMessageId: 1L);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithEmptyCategoryId_ThrowsArgumentException()
    {
        // Act
        var act = () => Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: Guid.Empty,
            amount: 100m,
            label: "label",
            comment: Option.None<string>(),
            telegramMessageId: 1L);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositiveTelegramMessageId_ThrowsArgumentOutOfRangeException(long messageId)
    {
        // Act
        var act = () => Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "label",
            comment: Option.None<string>(),
            telegramMessageId: messageId);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
