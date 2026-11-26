using DocuCore.Domain.Exceptions;
using FluentAssertions;

namespace DocuCore.UnitTests.Domain;

public sealed class DomainExceptionTests
{
    [Fact]
    public void Constructor_WithCodeAndMessage_SetsProperties()
    {
        var ex = new DomainException("ERR_001", "Something went wrong");

        ex.Code.Should().Be("ERR_001");
        ex.Message.Should().Be("Something went wrong");
        ex.InnerException.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithInnerException_SetsAllProperties()
    {
        var inner = new InvalidOperationException("Inner error");
        var ex = new DomainException("ERR_002", "Outer error", inner);

        ex.Code.Should().Be("ERR_002");
        ex.Message.Should().Be("Outer error");
        ex.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void EntityNotFoundException_SetsCodeAndMessage()
    {
        var id = Guid.NewGuid();
        var ex = new EntityNotFoundException("RecordType", id);

        ex.Code.Should().NotBeNullOrEmpty();
        ex.Message.Should().Contain("RecordType");
    }

    [Fact]
    public void BusinessRuleViolationException_SetsMessage()
    {
        var ex = new BusinessRuleViolationException("Cannot do this");

        ex.Message.Should().Be("Cannot do this");
        ex.Code.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void ConcurrencyException_SetsMessage()
    {
        var ex = new ConcurrencyException("Modified by another user");

        ex.Message.Should().Be("Modified by another user");
        ex.Code.Should().NotBeNullOrEmpty();
    }
}
