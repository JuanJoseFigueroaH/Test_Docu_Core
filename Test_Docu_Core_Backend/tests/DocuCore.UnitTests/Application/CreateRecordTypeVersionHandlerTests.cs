using DocuCore.Application.Commands;
using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentAssertions;
using NSubstitute;

namespace DocuCore.UnitTests.Application;

public sealed class CreateRecordTypeVersionHandlerTests
{
    private readonly IRecordTypeRepository _repository = Substitute.For<IRecordTypeRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateRecordTypeVersionHandler _handler;

    public CreateRecordTypeVersionHandlerTests()
    {
        _handler = new CreateRecordTypeVersionHandler(_repository, _unitOfWork);
    }

    private static RecordType CreateRecordTypeWithV1()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, true, 2)
        ]);
        rt.InitializeCounter();
        return rt;
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateDraftVersion()
    {
        var rt = CreateRecordTypeWithV1();
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var command = new CreateRecordTypeVersionCommand(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("salary", "Salary", "Salary", "Number", true, 2, null, null, null),
            new CreateFieldDefinitionDto("department", "Department", "Department", "Text", true, 3, null, null, null)
        ], "Added department field");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.VersionNumber.Should().Be(2);
        result.Status.Should().Be("Draft");
        result.ChangeDescription.Should().Be("Added department field");
        result.FieldDefinitions.Should().HaveCount(3);

        _repository.Received(1).TrackNewVersion(Arg.Any<RecordTypeVersion>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RecordTypeNotFound_ShouldThrow()
    {
        _repository.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((RecordType?)null);

        var command = new CreateRecordTypeVersionCommand(Guid.NewGuid(), [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)
        ], null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Handle_DraftAlreadyExists_ShouldThrow()
    {
        var rt = CreateRecordTypeWithV1();
        rt.AddDraftVersion(2, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        ]);
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);

        var command = new CreateRecordTypeVersionCommand(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)
        ], null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*draft version already exists*");
    }

    [Fact]
    public async Task Handle_WithListField_ShouldCreateOptions()
    {
        var rt = CreateRecordTypeWithV1();
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var command = new CreateRecordTypeVersionCommand(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("dept", "Department", "Department", "List", true, 2, null, null, [
                new FieldOptionInputDto("IT", 1),
                new FieldOptionInputDto("HR", 2)
            ])
        ], "Changed to list");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.FieldDefinitions.Should().HaveCount(2);
        var deptField = result.FieldDefinitions.First(f => f.FieldKey == "dept");
        deptField.DataType.Should().Be("List");
        deptField.Options.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_DoesNotChangCurrentVersionId()
    {
        var rt = CreateRecordTypeWithV1();
        var originalCurrentVersionId = rt.CurrentVersionId;
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var command = new CreateRecordTypeVersionCommand(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)
        ], null);

        await _handler.Handle(command, CancellationToken.None);

        rt.CurrentVersionId.Should().Be(originalCurrentVersionId,
            "Creating a draft must not change CurrentVersionId");
    }
}
