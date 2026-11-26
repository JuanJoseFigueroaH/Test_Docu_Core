using DocuCore.Application.Commands;
using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Validation;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using DocuCore.Domain.ValueObjects;
using FluentAssertions;
using FluentValidation;
using NSubstitute;
using DomainRecord = DocuCore.Domain.Entities.Record;

namespace DocuCore.UnitTests.Application;

public sealed class CreateRecordHandlerTests
{
    private readonly IRecordTypeRepository _recordTypeRepo = Substitute.For<IRecordTypeRepository>();
    private readonly IRecordRepository _recordRepo = Substitute.For<IRecordRepository>();
    private readonly ITransactionalRecordCreator _transactionalCreator = Substitute.For<ITransactionalRecordCreator>();
    private readonly FieldValidatorFactory _validatorFactory;
    private readonly CreateRecordHandler _handler;

    public CreateRecordHandlerTests()
    {
        var keyed = new List<KeyedFieldValidator>
        {
            new(FieldType.Text, new TextFieldValidator()),
            new(FieldType.Number, new NumberFieldValidator()),
            new(FieldType.Date, new DateFieldValidator()),
            new(FieldType.Boolean, new BooleanFieldValidator()),
            new(FieldType.List, new ListFieldValidator())
        };
        _validatorFactory = new FieldValidatorFactory(keyed);
        _handler = new CreateRecordHandler(_recordTypeRepo, _recordRepo, _transactionalCreator, _validatorFactory);
    }

    private static RecordType CreateTestRecordType(out Guid listOptionId)
    {
        var rt = RecordType.Create("Employee", "EMP", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "employee_name", "EmployeeName", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, true, 2),
            FieldDefinition.Create(Guid.Empty, "hire_date", "HireDate", "Hire Date", FieldType.Date, false, 3),
            FieldDefinition.Create(Guid.Empty, "is_active", "IsActive", "Active", FieldType.Boolean, false, 4)
        };

        var deptField = FieldDefinition.Create(Guid.Empty, "department", "Department", "Dept", FieldType.List, true, 5);
        var option = deptField.AddOption("IT", 1);
        deptField.AddOption("HR", 2);
        listOptionId = option.Id;
        fields.Add(deptField);

        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        return rt;
    }

    private void SetupValidRecordType(out Guid listOptionId)
    {
        var rt = CreateTestRecordType(out listOptionId);
        _recordTypeRepo.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(rt);

        _transactionalCreator.CreateRecordAtomicallyAsync(
            Arg.Any<DomainRecord>(), Arg.Any<List<RecordFieldValue>>(),
            Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns((1, "EMP-000001"));

        _recordRepo.GetByIdWithDetailsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var code = new ConsecutiveCode("EMP", 1);
                var record = DomainRecord.Create(rt.GetCurrentVersion()!.Id, code, "Test");
                return record;
            });

        _recordTypeRepo.GetByVersionIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(rt);
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateRecord()
    {
        SetupValidRecordType(out var listOptionId);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Record",
        [
            new FieldValueInput("employee_name", "John Doe", null, null, null),
            new FieldValueInput("salary", null, 50000m, null, null),
            new FieldValueInput("department", null, null, null, listOptionId)
        ]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        await _transactionalCreator.Received(1).CreateRecordAtomicallyAsync(
            Arg.Any<DomainRecord>(), Arg.Any<List<RecordFieldValue>>(),
            Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NonExistentRecordType_ShouldThrowNotFound()
    {
        _recordTypeRepo.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((RecordType?)null);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test", []);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Handle_InactiveRecordType_ShouldThrowBusinessRule()
    {
        var rt = RecordType.Create("Test", "TST", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        };
        rt.AddVersion(1, fields);
        rt.Deactivate();
        _recordTypeRepo.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test", []);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*inactive*");
    }

    [Fact]
    public async Task Handle_MissingRequiredField_ShouldThrowValidation()
    {
        SetupValidRecordType(out _);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test", []);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_UnknownField_ShouldThrowValidation()
    {
        SetupValidRecordType(out var listOptionId);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test",
        [
            new FieldValueInput("employee_name", "John", null, null, null),
            new FieldValueInput("salary", null, 50000m, null, null),
            new FieldValueInput("department", null, null, null, listOptionId),
            new FieldValueInput("unknown_field", "value", null, null, null)
        ]);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_DuplicateFieldKeys_ShouldThrowValidation()
    {
        SetupValidRecordType(out _);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test",
        [
            new FieldValueInput("employee_name", "John", null, null, null),
            new FieldValueInput("employee_name", "Jane", null, null, null)
        ]);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_InvalidListOption_ShouldThrowValidation()
    {
        SetupValidRecordType(out _);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test",
        [
            new FieldValueInput("employee_name", "John", null, null, null),
            new FieldValueInput("salary", null, 50000m, null, null),
            new FieldValueInput("department", null, null, null, Guid.NewGuid()) // Invalid option
        ]);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_EmptyRequiredText_ShouldThrowValidation()
    {
        SetupValidRecordType(out var listOptionId);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test",
        [
            new FieldValueInput("employee_name", "", null, null, null), // Empty required text
            new FieldValueInput("salary", null, 50000m, null, null),
            new FieldValueInput("department", null, null, null, listOptionId)
        ]);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_NullRequiredNumber_ShouldThrowValidation()
    {
        SetupValidRecordType(out var listOptionId);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test",
        [
            new FieldValueInput("employee_name", "John", null, null, null),
            new FieldValueInput("salary", null, null, null, null), // Null required number
            new FieldValueInput("department", null, null, null, listOptionId)
        ]);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_IdempotencyKey_ExistingKey_ShouldReturnExistingRecord()
    {
        SetupValidRecordType(out var listOptionId);
        var existingRecordId = Guid.NewGuid();

        _transactionalCreator.GetExistingRecordIdForIdempotencyKeyAsync(
            "test-key-123", Arg.Any<CancellationToken>())
            .Returns(existingRecordId);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Record",
        [
            new FieldValueInput("employee_name", "John Doe", null, null, null),
            new FieldValueInput("salary", null, 50000m, null, null),
            new FieldValueInput("department", null, null, null, listOptionId)
        ], "test-key-123");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        await _transactionalCreator.DidNotReceive().CreateRecordAtomicallyAsync(
            Arg.Any<DomainRecord>(), Arg.Any<List<RecordFieldValue>>(),
            Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }
}
