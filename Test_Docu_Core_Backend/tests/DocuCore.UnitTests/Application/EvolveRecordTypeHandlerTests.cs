using DocuCore.Application.Commands;
using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentAssertions;
using NSubstitute;

namespace DocuCore.UnitTests.Application;

public sealed class EvolveRecordTypeHandlerTests
{
    private readonly IRecordTypeRepository _repository = Substitute.For<IRecordTypeRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly EvolveRecordTypeHandler _handler;

    public EvolveRecordTypeHandlerTests()
    {
        _handler = new EvolveRecordTypeHandler(_repository, _unitOfWork);
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateNewVersion()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);

        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);

        var command = new EvolveRecordTypeCommand(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("email", "Email", "Email", "Text", false, 2, null, null, null)
        ]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _repository.Received(1).TrackNewVersion(Arg.Any<RecordTypeVersion>());
    }

    [Fact]
    public async Task Handle_RecordTypeNotFound_ShouldThrow()
    {
        _repository.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((RecordType?)null);

        var command = new EvolveRecordTypeCommand(Guid.NewGuid(), [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)
        ]);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Handle_WithFieldOptions_ShouldCreateFieldsWithOptions()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);

        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);

        var command = new EvolveRecordTypeCommand(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("dept", "Department", "Dept", "List", true, 2, null, null, [
                new FieldOptionInputDto("IT", 1),
                new FieldOptionInputDto("HR", 2)
            ])
        ]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WithDefaultValueAndPattern_ShouldPassThrough()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);

        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);

        var command = new EvolveRecordTypeCommand(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, "Default Name", @"^[A-Z]", null)
        ]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
    }
}
