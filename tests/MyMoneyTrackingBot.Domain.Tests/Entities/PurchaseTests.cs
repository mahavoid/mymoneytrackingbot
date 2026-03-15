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
        var purchase = Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 500m,
            label: "groceries",
            comment: "weekly shop".Some(),
            telegramMessageId: 42L);

        Assert.NotEqual(Guid.Empty, purchase.Id);
        Assert.Equal(BudgetId, purchase.BudgetId);
        Assert.Equal(UserId, purchase.UserId);
        Assert.Equal(ChatId, purchase.ChatId);
        Assert.Equal(CategoryId, purchase.CategoryId);
        Assert.Equal(500m, purchase.Amount);
        Assert.Equal("groceries", purchase.Label);
        Assert.Equal("weekly shop".Some(), purchase.Comment);
        Assert.Equal(42L, purchase.TelegramMessageId);
        Assert.NotEqual(default, purchase.CreatedAt);
    }

    [Fact]
    public void Create_WithNoneComment_SetsNoneComment()
    {
        var purchase = Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "coffee",
            comment: Option.None<string>(),
            telegramMessageId: 1L);
        Assert.Equal(Option.None<string>(), purchase.Comment);
    }

    [Fact]
    public void Create_WithWhitespaceComment_NormalizesToNone()
    {
        var purchase = Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "coffee",
            comment: "   ".Some(),
            telegramMessageId: 1L);
        Assert.Equal(Option.None<string>(), purchase.Comment);
    }

    [Fact]
    public void Create_TrimsLabel()
    {
        var purchase = Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "  coffee  ",
            comment: Option.None<string>(),
            telegramMessageId: 1L);
        Assert.Equal("coffee", purchase.Label);
    }

    [Fact]
    public void Create_TrimsComment()
    {
        var purchase = Purchase.Create(
            budgetId: BudgetId,
            userId: UserId,
            chatId: ChatId,
            categoryId: CategoryId,
            amount: 100m,
            label: "coffee",
            comment: "  weekly shop  ".Some(),
            telegramMessageId: 1L);
        Assert.Equal("weekly shop".Some(), purchase.Comment);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-100)]
    public void Create_WithNonPositiveAmount_ThrowsArgumentOutOfRangeException(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Purchase.Create(
                budgetId: BudgetId,
                userId: UserId,
                chatId: ChatId,
                categoryId: CategoryId,
                amount: amount,
                label: "label",
                comment: Option.None<string>(),
                telegramMessageId: 1L));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithEmptyOrWhitespaceLabel_ThrowsArgumentException(string label)
    {
        Assert.Throws<ArgumentException>(() =>
            Purchase.Create(
                budgetId: BudgetId,
                userId: UserId,
                chatId: ChatId,
                categoryId: CategoryId,
                amount: 100m,
                label: label,
                comment: Option.None<string>(),
                telegramMessageId: 1L));
    }

    [Fact]
    public void Create_WithEmptyBudgetId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            Purchase.Create(
                budgetId: Guid.Empty,
                userId: UserId,
                chatId: ChatId,
                categoryId: CategoryId,
                amount: 100m,
                label: "label",
                comment: Option.None<string>(),
                telegramMessageId: 1L));
    }

    [Fact]
    public void Create_WithEmptyUserId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            Purchase.Create(
                budgetId: BudgetId,
                userId: Guid.Empty,
                chatId: ChatId,
                categoryId: CategoryId,
                amount: 100m,
                label: "label",
                comment: Option.None<string>(),
                telegramMessageId: 1L));
    }

    [Fact]
    public void Create_WithEmptyChatId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            Purchase.Create(
                budgetId: BudgetId,
                userId: UserId,
                chatId: Guid.Empty,
                categoryId: CategoryId,
                amount: 100m,
                label: "label",
                comment: Option.None<string>(),
                telegramMessageId: 1L));
    }

    [Fact]
    public void Create_WithEmptyCategoryId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            Purchase.Create(
                budgetId: BudgetId,
                userId: UserId,
                chatId: ChatId,
                categoryId: Guid.Empty,
                amount: 100m,
                label: "label",
                comment: Option.None<string>(),
                telegramMessageId: 1L));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositiveTelegramMessageId_ThrowsArgumentOutOfRangeException(long messageId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Purchase.Create(
                budgetId: BudgetId,
                userId: UserId,
                chatId: ChatId,
                categoryId: CategoryId,
                amount: 100m,
                label: "label",
                comment: Option.None<string>(),
                telegramMessageId: messageId));
    }
}
