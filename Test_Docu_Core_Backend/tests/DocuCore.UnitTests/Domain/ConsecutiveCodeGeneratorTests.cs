using DocuCore.Domain.Services;
using FluentAssertions;

namespace DocuCore.UnitTests.Domain;

public sealed class ConsecutiveCodeGeneratorTests
{
    [Fact]
    public void Generate_ShouldReturnConsecutiveCode()
    {
        var code = ConsecutiveCodeGenerator.Generate("EMP", 1);

        code.Should().NotBeNull();
        code.ToString().Should().StartWith("EMP-");
    }

    [Fact]
    public void Generate_WithDifferentPrefix_ShouldUsePrefix()
    {
        var code = ConsecutiveCodeGenerator.Generate("INV", 42);

        code.ToString().Should().StartWith("INV-");
    }

    [Fact]
    public void Generate_WithLargeNumber_ShouldWork()
    {
        var code = ConsecutiveCodeGenerator.Generate("DOC", 999999);

        code.Should().NotBeNull();
        code.ToString().Should().Contain("999999");
    }
}
