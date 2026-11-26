using DocuCore.Application.Common;
using FluentAssertions;

namespace DocuCore.UnitTests.Application;

public sealed class ResultTests
{
    [Fact]
    public void Success_ShouldCreateSuccessResult()
    {
        var result = Result<string>.Success("test data");

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Be("test data");
        result.ErrorCode.Should().BeNull();
        result.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public void Success_WithIntData_ShouldCreateSuccessResult()
    {
        var result = Result<int>.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Be(42);
    }

    [Fact]
    public void Failure_ShouldCreateFailureResult()
    {
        var result = Result<string>.Failure("ERR_001", "Something went wrong");

        result.IsSuccess.Should().BeFalse();
        result.Data.Should().BeNull();
        result.ErrorCode.Should().Be("ERR_001");
        result.ErrorMessage.Should().Be("Something went wrong");
    }

    [Fact]
    public void Success_WithNullData_ShouldStillBeSuccess()
    {
        var result = Result<string?>.Success(null);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().BeNull();
    }

    [Fact]
    public void Failure_WithComplexType_ShouldHaveNullData()
    {
        var result = Result<List<int>>.Failure("NOT_FOUND", "List not found");

        result.IsSuccess.Should().BeFalse();
        result.Data.Should().BeNull();
        result.ErrorCode.Should().Be("NOT_FOUND");
        result.ErrorMessage.Should().Be("List not found");
    }
}
