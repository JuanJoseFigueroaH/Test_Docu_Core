using DocuCore.Domain.ValueObjects;
using FluentAssertions;

namespace DocuCore.UnitTests.Domain;

public sealed class ConsecutiveCodeTests
{
    [Fact]
    public void Create_WithValidInputs_ShouldFormatCorrectly()
    {
        var code = new ConsecutiveCode("EXP", 1);

        code.Value.Should().Be("EXP-000001");
        code.Prefix.Should().Be("EXP");
        code.Number.Should().Be(1);
    }

    [Fact]
    public void Create_WithLargeNumber_ShouldFormatCorrectly()
    {
        var code = new ConsecutiveCode("DOC", 123456);

        code.Value.Should().Be("DOC-123456");
    }

    [Fact]
    public void Create_WithLowercasePrefix_ShouldNormalize()
    {
        var code = new ConsecutiveCode("exp", 42);

        code.Prefix.Should().Be("EXP");
        code.Value.Should().Be("EXP-000042");
    }

    [Fact]
    public void Create_WithEmptyPrefix_ShouldThrow()
    {
        var act = () => new ConsecutiveCode("", 1);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithZeroNumber_ShouldThrow()
    {
        var act = () => new ConsecutiveCode("EXP", 0);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void ToString_ShouldReturnValue()
    {
        var code = new ConsecutiveCode("INV", 7);

        code.ToString().Should().Be("INV-000007");
    }

    [Fact]
    public void Equality_SameValues_ShouldBeEqual()
    {
        var code1 = new ConsecutiveCode("EXP", 1);
        var code2 = new ConsecutiveCode("EXP", 1);

        code1.Should().Be(code2);
    }
}
