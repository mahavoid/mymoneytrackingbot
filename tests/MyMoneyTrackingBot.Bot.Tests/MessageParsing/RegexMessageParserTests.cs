using FluentAssertions;
using MyMoneyTrackingBot.Bot.MessageParsing;

namespace MyMoneyTrackingBot.Bot.Tests.MessageParsing;

public sealed class RegexMessageParserTests
{
    private readonly RegexMessageParser sut = new();

    // -------------------------------------------------------------------------
    // Single-line basic patterns
    // -------------------------------------------------------------------------

    [Fact]
    public void Parse_IntegerAmount_ReturnsSingleLine()
    {
        var result = this.sut.Parse("500 groceries");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(500m);
        result[0].Label.Should().Be("groceries");
        result[0].Comment.Should().BeNull();
    }

    [Fact]
    public void Parse_DecimalDotAmount_ReturnsSingleLine()
    {
        var result = this.sut.Parse("12.50 coffee");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(12.50m);
        result[0].Label.Should().Be("coffee");
    }

    [Fact]
    public void Parse_DecimalCommaAmount_ReturnsSingleLine()
    {
        var result = this.sut.Parse("12,50 coffee");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(12.50m);
        result[0].Label.Should().Be("coffee");
    }

    [Fact]
    public void Parse_ThousandsSeparatorAmount_ReturnsSingleLine()
    {
        var result = this.sut.Parse("1,000 taxi");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(1000m);
        result[0].Label.Should().Be("taxi");
    }

    [Fact]
    public void Parse_LargeThousandsSeparatorAmount_ReturnsCorrectAmount()
    {
        var result = this.sut.Parse("12,500 rent");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(12500m);
        result[0].Label.Should().Be("rent");
    }

    [Fact]
    public void Parse_ThousandsWithDecimalAmount_ReturnsCorrectAmount()
    {
        var result = this.sut.Parse("1,000.50 rent");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(1000.50m);
    }

    [Fact]
    public void Parse_MultiWordLabel_ReturnsSingleLine()
    {
        var result = this.sut.Parse("85 phone bill");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(85m);
        result[0].Label.Should().Be("phone bill");
    }

    [Fact]
    public void Parse_CyrillicLabel_ReturnsSingleLine()
    {
        var result = this.sut.Parse("300 продукты");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(300m);
        result[0].Label.Should().Be("продукты");
    }

    [Fact]
    public void Parse_LowercaseCurrencyToken_NormalizesCurrencyToUppercase()
    {
        var result = this.sut.Parse("100 rub taxi");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(100m);
        result[0].Currency.Should().Be("RUB");
        result[0].Label.Should().Be("taxi");
    }

    [Fact]
    public void Parse_MixedCaseCurrencyToken_NormalizesCurrencyToUppercase()
    {
        var result = this.sut.Parse("100 rUb taxi");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(100m);
        result[0].Currency.Should().Be("RUB");
        result[0].Label.Should().Be("taxi");
    }

    // -------------------------------------------------------------------------
    // Comment handling
    // -------------------------------------------------------------------------

    [Fact]
    public void Parse_WithComment_ParsesComment()
    {
        var result = this.sut.Parse("500 groceries # weekly shop at lidl");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(500m);
        result[0].Label.Should().Be("groceries");
        result[0].Comment.Should().Be("weekly shop at lidl");
    }

    [Fact]
    public void Parse_MultiWordLabelWithComment_ParsesBothCorrectly()
    {
        var result = this.sut.Parse("85 phone bill # march invoice");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(85m);
        result[0].Label.Should().Be("phone bill");
        result[0].Comment.Should().Be("march invoice");
    }

    [Fact]
    public void Parse_CyrillicWithComment_ParsesBothCorrectly()
    {
        var result = this.sut.Parse("300 продукты # пятёрочка");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(300m);
        result[0].Label.Should().Be("продукты");
        result[0].Comment.Should().Be("пятёрочка");
    }

    [Fact]
    public void Parse_BareHashWithNoComment_ReturnsNullComment()
    {
        var result = this.sut.Parse("100 food #");

        result.Should().HaveCount(1);
        result[0].Comment.Should().BeNull();
    }

    // -------------------------------------------------------------------------
    // Comment-only lines (lines starting with #)
    // -------------------------------------------------------------------------

    [Fact]
    public void Parse_CommentOnlyLine_ReturnsEmptyList()
    {
        var result = this.sut.Parse("# paid expenses from today's lunch");

        result.Should().BeEmpty();
    }

    [Fact]
    public void Parse_EntireMessageIsCommentOnly_ReturnsEmptyList()
    {
        var result = this.sut.Parse("# just a note");

        result.Should().BeEmpty();
    }

    // -------------------------------------------------------------------------
    // Multi-line messages
    // -------------------------------------------------------------------------

    [Fact]
    public void Parse_MultiLineMessage_ParsesAllValidLines()
    {
        var message = """
            500 groceries # lidl
            12.50 coffee
            85 phone bill # march invoice
            """;

        var result = this.sut.Parse(message);

        result.Should().HaveCount(3);

        result[0].Amount.Should().Be(500m);
        result[0].Label.Should().Be("groceries");
        result[0].Comment.Should().Be("lidl");

        result[1].Amount.Should().Be(12.50m);
        result[1].Label.Should().Be("coffee");
        result[1].Comment.Should().BeNull();

        result[2].Amount.Should().Be(85m);
        result[2].Label.Should().Be("phone bill");
        result[2].Comment.Should().Be("march invoice");
    }

    [Fact]
    public void Parse_MultiLineWithCommentOnlyLines_SkipsCommentLines()
    {
        var message = """
            500 groceries
            # this is a note
            12.50 coffee
            """;

        var result = this.sut.Parse(message);

        result.Should().HaveCount(2);
        result[0].Label.Should().Be("groceries");
        result[1].Label.Should().Be("coffee");
    }

    [Fact]
    public void Parse_MultiLineWithInvalidLines_SkipsInvalidLines()
    {
        var message = """
            500 groceries
            not a purchase line
            12.50 coffee
            """;

        var result = this.sut.Parse(message);

        result.Should().HaveCount(2);
        result[0].Label.Should().Be("groceries");
        result[1].Label.Should().Be("coffee");
    }

    [Fact]
    public void Parse_NoMatchingLines_ReturnsEmptyList()
    {
        var result = this.sut.Parse("not a purchase at all");

        result.Should().BeEmpty();
    }

    // -------------------------------------------------------------------------
    // Inline calculator (= prefix)
    // -------------------------------------------------------------------------

    [Fact]
    public void Parse_ExpressionSubtraction_ReturnsCorrectAmount()
    {
        var result = this.sut.Parse("=500-150 RUB еда");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(350m);
        result[0].Currency.Should().Be("RUB");
        result[0].Label.Should().Be("еда");
    }

    [Fact]
    public void Parse_ExpressionDivision_ReturnsCorrectAmount()
    {
        var result = this.sut.Parse("=698/2 такси");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(349m);
        result[0].Label.Should().Be("такси");
    }

    [Fact]
    public void Parse_ExpressionMultipleAdditions_ReturnsCorrectAmount()
    {
        var result = this.sut.Parse("=128+300+150+150 продукты");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(728m);
        result[0].Label.Should().Be("продукты");
    }

    [Fact]
    public void Parse_ExpressionMultiplication_ReturnsCorrectAmount()
    {
        var result = this.sut.Parse("=100*2 test");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(200m);
    }

    [Fact]
    public void Parse_ExpressionOperatorPrecedence_MultipliesBeforeAdding()
    {
        var result = this.sut.Parse("=2+3*4 test");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(14m);
    }

    [Fact]
    public void Parse_ExpressionDecimalCommaOperand_ReturnsCorrectAmount()
    {
        var result = this.sut.Parse("=100,5+50 test");

        result.Should().HaveCount(1);
        result[0].Amount.Should().Be(150.5m);
    }

    [Fact]
    public void Parse_ExpressionDivisionByZero_SkipsLine()
    {
        var result = this.sut.Parse("=100/0 test");

        result.Should().BeEmpty();
    }

    [Fact]
    public void Parse_ExpressionInvalidContent_SkipsLine()
    {
        var result = this.sut.Parse("=abc test");

        result.Should().BeEmpty();
    }

    [Fact]
    public void Parse_ExpressionZeroResult_SkipsLine()
    {
        var result = this.sut.Parse("=100-100 test");

        result.Should().BeEmpty();
    }

    // -------------------------------------------------------------------------
    // Edge cases
    // -------------------------------------------------------------------------

    [Fact]
    public void Parse_EmptyMessage_ReturnsEmptyList()
    {
        var result = this.sut.Parse(string.Empty);

        result.Should().BeEmpty();
    }

    [Fact]
    public void Parse_WhitespaceOnlyMessage_ReturnsEmptyList()
    {
        var result = this.sut.Parse("   ");

        result.Should().BeEmpty();
    }

    [Fact]
    public void Parse_AmountWithoutLabel_ReturnsEmptyList()
    {
        var result = this.sut.Parse("500");

        result.Should().BeEmpty();
    }
}
