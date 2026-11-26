using DocuCore.Application.DTOs;
using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentAssertions;
using NSubstitute;

namespace DocuCore.UnitTests.Application;

public sealed class PreviewRecordTypeChangesHandlerTests
{
    private readonly IRecordTypeRepository _repository = Substitute.For<IRecordTypeRepository>();
    private readonly PreviewRecordTypeChangesHandler _handler;

    public PreviewRecordTypeChangesHandlerTests()
    {
        _handler = new PreviewRecordTypeChangesHandler(_repository);
    }

    private static RecordType CreateRecordTypeWithDraft()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, true, 2)
        ]);
        rt.AddDraftVersion(2, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, true, 2),
            FieldDefinition.Create(Guid.Empty, "department", "Department", "Department", FieldType.Text, true, 3)
        ], "Added required department field");
        return rt;
    }

    [Fact]
    public async Task Handle_WithDraft_ShouldReturnPreviewWithChanges()
    {
        var rt = CreateRecordTypeWithDraft();
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _repository.CountRecordsByRecordTypeIdAsync(rt.Id, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, int> { [rt.GetVersionByNumber(1)!.Id] = 500 });

        var result = await _handler.Handle(new PreviewRecordTypeChangesQuery(rt.Id), CancellationToken.None);

        result.Should().NotBeNull();
        result.Comparison.HasBreakingChanges.Should().BeTrue();
        result.Comparison.FromVersion.Should().Be(1);
        result.Comparison.ToVersion.Should().Be(2);
        result.Comparison.Changes.Should().ContainSingle(c =>
            c.FieldKey == "department" && c.IsBreaking);
        result.Impact.TotalRecordsOnCurrentVersion.Should().Be(500);
        result.Impact.TotalRecordsAcrossAllVersions.Should().Be(500);
        result.Impact.VersionsWithRecords.Should().Be(1);
    }

    [Fact]
    public async Task Handle_NoDraft_ShouldThrow()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);

        var act = () => _handler.Handle(new PreviewRecordTypeChangesQuery(rt.Id), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*No draft version*");
    }

    [Fact]
    public async Task Handle_RecordTypeNotFound_ShouldThrow()
    {
        _repository.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((RecordType?)null);

        var act = () => _handler.Handle(
            new PreviewRecordTypeChangesQuery(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Handle_NoRecords_ShouldReturnSafeRecommendation()
    {
        var rt = CreateRecordTypeWithDraft();
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _repository.CountRecordsByRecordTypeIdAsync(rt.Id, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, int>());

        var result = await _handler.Handle(new PreviewRecordTypeChangesQuery(rt.Id), CancellationToken.None);

        result.Impact.TotalRecordsAcrossAllVersions.Should().Be(0);
        result.Impact.Recommendation.Should().Contain("No existing records");
    }

    [Fact]
    public async Task Handle_CompatibleChanges_ShouldShowNoBreaking()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);
        rt.AddDraftVersion(2, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "email", "Email", "Email", FieldType.Text, false, 2)
        ]);
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _repository.CountRecordsByRecordTypeIdAsync(rt.Id, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, int> { [rt.GetVersionByNumber(1)!.Id] = 100 });

        var result = await _handler.Handle(new PreviewRecordTypeChangesQuery(rt.Id), CancellationToken.None);

        result.Comparison.HasBreakingChanges.Should().BeFalse();
        result.Impact.Recommendation.Should().Contain("compatible");
    }
}
