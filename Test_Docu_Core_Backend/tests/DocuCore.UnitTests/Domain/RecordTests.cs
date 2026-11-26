using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using DocuCore.Domain.ValueObjects;
using FluentAssertions;
using DomainRecord = DocuCore.Domain.Entities.Record;

namespace DocuCore.UnitTests.Domain;

public sealed class RecordTests
{
    [Fact]
    public void Create_WithValidInputs_ShouldSucceed()
    {
        var code = new ConsecutiveCode("EMP", 1);
        var record = DomainRecord.Create(Guid.NewGuid(), code, "Test Record");

        record.Title.Should().Be("Test Record");
        record.Code.Should().Be("EMP-000001");
        record.SequenceNumber.Should().Be(1);
        record.Status.Should().Be(RecordStatus.Draft);
    }

    [Fact]
    public void Create_WithEmptyTitle_ShouldThrow()
    {
        var code = new ConsecutiveCode("EMP", 1);

        var act = () => DomainRecord.Create(Guid.NewGuid(), code, "");

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void Activate_FromDraft_ShouldSucceed()
    {
        var record = CreateDraftRecord();

        record.Activate();

        record.Status.Should().Be(RecordStatus.Active);
    }

    [Fact]
    public void Activate_FromActive_ShouldThrow()
    {
        var record = CreateDraftRecord();
        record.Activate();

        var act = () => record.Activate();

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void Close_FromActive_ShouldSucceed()
    {
        var record = CreateDraftRecord();
        record.Activate();

        record.Close();

        record.Status.Should().Be(RecordStatus.Closed);
    }

    [Fact]
    public void Close_FromDraft_ShouldThrow()
    {
        var record = CreateDraftRecord();

        var act = () => record.Close();

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void Archive_FromClosed_ShouldSucceed()
    {
        var record = CreateDraftRecord();
        record.Activate();
        record.Close();

        record.Archive();

        record.Status.Should().Be(RecordStatus.Archived);
    }

    private static DomainRecord CreateDraftRecord()
    {
        var code = new ConsecutiveCode("EMP", 1);
        return DomainRecord.Create(Guid.NewGuid(), code, "Test Record");
    }
}
