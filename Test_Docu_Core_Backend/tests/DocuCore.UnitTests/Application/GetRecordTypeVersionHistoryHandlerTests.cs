using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentAssertions;
using NSubstitute;

namespace DocuCore.UnitTests.Application;

public sealed class GetRecordTypeVersionHistoryHandlerTests
{
    private readonly IRecordTypeRepository _repository = Substitute.For<IRecordTypeRepository>();
    private readonly GetRecordTypeVersionHistoryHandler _handler;

    public GetRecordTypeVersionHistoryHandlerTests()
    {
        _handler = new GetRecordTypeVersionHistoryHandler(_repository);
    }

    [Fact]
    public async Task Handle_ShouldReturnAllVersionsWithRecordCounts()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);
        rt.AddDraftVersion(2, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "email", "Email", "Email", FieldType.Text, false, 2)
        ], "Added email");
        rt.PublishVersion(2);

        var v1Id = rt.GetVersionByNumber(1)!.Id;
        var v2Id = rt.GetVersionByNumber(2)!.Id;

        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _repository.CountRecordsByRecordTypeIdAsync(rt.Id, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, int> { [v1Id] = 500, [v2Id] = 25 });

        var result = await _handler.Handle(
            new GetRecordTypeVersionHistoryQuery(rt.Id), CancellationToken.None);

        result.Should().HaveCount(2);

        result[0].VersionNumber.Should().Be(2);
        result[0].Status.Should().Be("Published");
        result[0].RecordCount.Should().Be(25);
        result[0].ChangeDescription.Should().Be("Added email");
        result[0].FieldDefinitions.Should().HaveCount(2);

        result[1].VersionNumber.Should().Be(1);
        result[1].Status.Should().Be("Superseded");
        result[1].RecordCount.Should().Be(500);
    }

    [Fact]
    public async Task Handle_RecordTypeNotFound_ShouldThrow()
    {
        _repository.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((RecordType?)null);

        var act = () => _handler.Handle(
            new GetRecordTypeVersionHistoryQuery(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Handle_IncludesDraftVersions()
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
            .Returns(new Dictionary<Guid, int>());

        var result = await _handler.Handle(
            new GetRecordTypeVersionHistoryQuery(rt.Id), CancellationToken.None);

        result.Should().HaveCount(2);
        result[0].VersionNumber.Should().Be(2);
        result[0].Status.Should().Be("Draft");
        result[0].RecordCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_VersionsWithNoRecords_ShouldReturnZeroCounts()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);

        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _repository.CountRecordsByRecordTypeIdAsync(rt.Id, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, int>());

        var result = await _handler.Handle(
            new GetRecordTypeVersionHistoryQuery(rt.Id), CancellationToken.None);

        result.Should().ContainSingle();
        result[0].RecordCount.Should().Be(0);
    }
}
