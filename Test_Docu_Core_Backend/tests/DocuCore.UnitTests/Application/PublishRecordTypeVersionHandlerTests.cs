using DocuCore.Application.Commands;
using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentAssertions;
using NSubstitute;

namespace DocuCore.UnitTests.Application;

public sealed class PublishRecordTypeVersionHandlerTests
{
    private readonly IRecordTypeRepository _repository = Substitute.For<IRecordTypeRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICacheService _cacheService = Substitute.For<ICacheService>();
    private readonly PublishRecordTypeVersionHandler _handler;

    public PublishRecordTypeVersionHandlerTests()
    {
        _handler = new PublishRecordTypeVersionHandler(_repository, _unitOfWork, _cacheService);
    }

    private static RecordType CreateRecordTypeWithDraft()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);
        rt.AddDraftVersion(2, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "email", "Email", "Email", FieldType.Text, false, 2)
        ], "Added email");
        return rt;
    }

    [Fact]
    public async Task Handle_ValidDraft_ShouldPublishAndSupersedePrevious()
    {
        var rt = CreateRecordTypeWithDraft();
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var command = new PublishRecordTypeVersionCommand(rt.Id, 2);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.PublishedVersionNumber.Should().Be(2);
        result.SupersededVersionNumber.Should().Be(1);
        result.PublishedAtUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        result.Version.Status.Should().Be("Published");
        result.Version.FieldDefinitions.Should().HaveCount(2);

        rt.GetVersionByNumber(1)!.Status.Should().Be(VersionStatus.Superseded);
        rt.CurrentVersionId.Should().Be(rt.GetVersionByNumber(2)!.Id);

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldInvalidateCache()
    {
        var rt = CreateRecordTypeWithDraft();
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        await _handler.Handle(new PublishRecordTypeVersionCommand(rt.Id, 2), CancellationToken.None);

        await _cacheService.Received(1).RemoveAsync(
            Arg.Is<string>(s => s.Contains(rt.Id.ToString())), Arg.Any<CancellationToken>());
        await _cacheService.Received(1).RemoveAsync(
            Arg.Is<string>(s => s.Contains("active-list")), Arg.Any<CancellationToken>());
        await _cacheService.Received(1).RemoveByPrefixAsync(
            Arg.Is<string>(s => s.Contains(rt.Id.ToString())), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RecordTypeNotFound_ShouldThrow()
    {
        _repository.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((RecordType?)null);

        var act = () => _handler.Handle(
            new PublishRecordTypeVersionCommand(Guid.NewGuid(), 2), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Handle_NonDraftVersion_ShouldThrow()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);

        var act = () => _handler.Handle(
            new PublishRecordTypeVersionCommand(rt.Id, 1), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*not in Draft status*");
    }

    [Fact]
    public async Task Handle_ConcurrencyConflict_ShouldThrowConcurrencyException()
    {
        var rt = CreateRecordTypeWithDraft();
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns<int>(_ => throw new ConcurrencyException("Simulated conflict"));

        var act = () => _handler.Handle(
            new PublishRecordTypeVersionCommand(rt.Id, 2), CancellationToken.None);

        await act.Should().ThrowAsync<ConcurrencyException>();
    }

    [Fact]
    public async Task Handle_FirstVersionPublish_SupersededVersionNumberShouldBeNull()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddDraftVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var result = await _handler.Handle(
            new PublishRecordTypeVersionCommand(rt.Id, 1), CancellationToken.None);

        result.SupersededVersionNumber.Should().BeNull();
        result.PublishedVersionNumber.Should().Be(1);
    }
}
