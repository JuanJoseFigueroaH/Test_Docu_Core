using DocuCore.Application.DTOs;
using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using FluentAssertions;
using NSubstitute;

namespace DocuCore.UnitTests.Application;

public sealed class PreviewRecordTypeChangesHandlerExtendedTests
{
    private readonly IRecordTypeRepository _repository = Substitute.For<IRecordTypeRepository>();
    private readonly PreviewRecordTypeChangesHandler _handler;

    public PreviewRecordTypeChangesHandlerExtendedTests()
    {
        _handler = new PreviewRecordTypeChangesHandler(_repository);
    }

    [Fact]
    public async Task Handle_FirstDraftWithNoCurrentVersion_ShouldShowAllFieldsAsAdded()
    {
        var rt = RecordType.Create("New", "NEW", null);
        rt.AddDraftVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "email", "Email", "Email", FieldType.Text, false, 2)
        ], "Initial version");

        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _repository.CountRecordsByRecordTypeIdAsync(rt.Id, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, int>());

        var result = await _handler.Handle(new PreviewRecordTypeChangesQuery(rt.Id), CancellationToken.None);

        result.Should().NotBeNull();
        result.Comparison.FromVersion.Should().Be(0);
        result.Comparison.ToVersion.Should().Be(1);
        result.Comparison.HasBreakingChanges.Should().BeFalse();
        result.Comparison.Changes.Should().HaveCount(2);
        result.Comparison.Changes.Should().OnlyContain(c => c.ChangeType == VersionChangeType.FieldAdded.ToString());
    }

    [Fact]
    public async Task Handle_WithBreakingChangesAndRecords_ShouldShowWarning()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, true, 2)
        ]);

        rt.AddDraftVersion(2, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, true, 2),
            FieldDefinition.Create(Guid.Empty, "department", "Department", "Dept", FieldType.Text, true, 3)
        ], "Added required department");

        var v1Id = rt.GetVersionByNumber(1)!.Id;
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _repository.CountRecordsByRecordTypeIdAsync(rt.Id, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, int> { [v1Id] = 250 });

        var result = await _handler.Handle(new PreviewRecordTypeChangesQuery(rt.Id), CancellationToken.None);

        result.Impact.Recommendation.Should().Contain("WARNING");
        result.Impact.Recommendation.Should().Contain("breaking");
        result.Impact.TotalRecordsOnCurrentVersion.Should().Be(250);
    }

    [Fact]
    public async Task Handle_WithMultipleVersionsWithRecords_ShouldCountAll()
    {
        var rt = RecordType.Create("Multi", "MLT", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);

        rt.AddVersion(2, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "extra", "Extra", "Extra", FieldType.Text, false, 2)
        ]);

        rt.AddDraftVersion(3, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "extra", "Extra", "Extra", FieldType.Text, false, 2),
            FieldDefinition.Create(Guid.Empty, "third", "Third", "Third", FieldType.Text, false, 3)
        ], "Third version");

        var v1Id = rt.GetVersionByNumber(1)!.Id;
        var v2Id = rt.GetVersionByNumber(2)!.Id;
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _repository.CountRecordsByRecordTypeIdAsync(rt.Id, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, int> { [v1Id] = 100, [v2Id] = 200 });

        var result = await _handler.Handle(new PreviewRecordTypeChangesQuery(rt.Id), CancellationToken.None);

        result.Impact.TotalRecordsAcrossAllVersions.Should().Be(300);
        result.Impact.VersionsWithRecords.Should().Be(2);
        result.AffectedVersions.Should().NotBeEmpty();
    }
}
