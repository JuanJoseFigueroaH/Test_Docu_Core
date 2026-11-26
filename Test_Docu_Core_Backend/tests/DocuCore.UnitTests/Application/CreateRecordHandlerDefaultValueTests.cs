using DocuCore.Application.Commands;
using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Validation;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using DocuCore.Domain.ValueObjects;
using FluentAssertions;
using NSubstitute;
using DomainRecord = DocuCore.Domain.Entities.Record;

namespace DocuCore.UnitTests.Application;

public sealed class CreateRecordHandlerDefaultValueTests
{
    private readonly IRecordTypeRepository _recordTypeRepo = Substitute.For<IRecordTypeRepository>();
    private readonly IRecordRepository _recordRepo = Substitute.For<IRecordRepository>();
    private readonly ITransactionalRecordCreator _transactionalCreator = Substitute.For<ITransactionalRecordCreator>();
    private readonly FieldValidatorFactory _validatorFactory;
    private readonly CreateRecordHandler _handler;

    public CreateRecordHandlerDefaultValueTests()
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

    private static RecordType CreateRecordTypeWithDefaults()
    {
        var rt = RecordType.Create("WithDefaults", "DEF", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "text_field", "TextField", "Text", FieldType.Text, false, 1, "Default Text"),
            FieldDefinition.Create(Guid.Empty, "num_field", "NumField", "Number", FieldType.Number, false, 2, "42.5"),
            FieldDefinition.Create(Guid.Empty, "date_field", "DateField", "Date", FieldType.Date, false, 3, "2024-01-15"),
            FieldDefinition.Create(Guid.Empty, "bool_field", "BoolField", "Bool", FieldType.Boolean, false, 4, "true"),
        };

        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        return rt;
    }

    private void SetupRecordType(RecordType rt)
    {
        _recordTypeRepo.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(rt);
        _transactionalCreator.CreateRecordAtomicallyAsync(
            Arg.Any<DomainRecord>(), Arg.Any<List<RecordFieldValue>>(),
            Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns((1, "DEF-000001"));
        _recordRepo.GetByIdWithDetailsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var code = new ConsecutiveCode("DEF", 1);
                return DomainRecord.Create(rt.GetCurrentVersion()!.Id, code, "Test");
            });
        _recordTypeRepo.GetByVersionIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(rt);
    }

    [Fact]
    public async Task Handle_FieldsWithDefaults_ShouldUseDefaults_WhenNoInputProvided()
    {
        var rt = CreateRecordTypeWithDefaults();
        SetupRecordType(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Default Values", []);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        await _transactionalCreator.Received(1).CreateRecordAtomicallyAsync(
            Arg.Any<DomainRecord>(),
            Arg.Is<List<RecordFieldValue>>(fv => fv.Count == 4),
            Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_FieldWithInvalidNumberDefault_ShouldSkipDefault()
    {
        var rt = RecordType.Create("BadDefault", "BAD", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "num_field", "NumField", "Number", FieldType.Number, false, 1, "not_a_number"),
        };
        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        SetupRecordType(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Bad Default", []);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        await _transactionalCreator.Received(1).CreateRecordAtomicallyAsync(
            Arg.Any<DomainRecord>(),
            Arg.Is<List<RecordFieldValue>>(fv => fv.Count == 0),
            Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_FieldWithInvalidDateDefault_ShouldSkipDefault()
    {
        var rt = RecordType.Create("BadDate", "BDT", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "date_field", "DateField", "Date", FieldType.Date, false, 1, "not_a_date"),
        };
        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        SetupRecordType(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Bad Date", []);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        await _transactionalCreator.Received(1).CreateRecordAtomicallyAsync(
            Arg.Any<DomainRecord>(),
            Arg.Is<List<RecordFieldValue>>(fv => fv.Count == 0),
            Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_FieldWithInvalidBoolDefault_ShouldSkipDefault()
    {
        var rt = RecordType.Create("BadBool", "BBL", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "bool_field", "BoolField", "Bool", FieldType.Boolean, false, 1, "not_a_bool"),
        };
        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        SetupRecordType(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Bad Bool", []);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        await _transactionalCreator.Received(1).CreateRecordAtomicallyAsync(
            Arg.Any<DomainRecord>(),
            Arg.Is<List<RecordFieldValue>>(fv => fv.Count == 0),
            Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_BooleanFieldWithTrue_ShouldParseCorrectly()
    {
        var rt = RecordType.Create("BoolTest", "BLT", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "active", "Active", "Active", FieldType.Boolean, false, 1),
        };
        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        SetupRecordType(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Bool",
        [
            new FieldValueInput("active", "true", null, null, null)
        ]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_BooleanFieldWithFalse_ShouldParseCorrectly()
    {
        var rt = RecordType.Create("BoolTest2", "BL2", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "active", "Active", "Active", FieldType.Boolean, false, 1),
        };
        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        SetupRecordType(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Bool False",
        [
            new FieldValueInput("active", "false", null, null, null)
        ]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_BooleanFieldWithNull_ShouldReturnNull()
    {
        var rt = RecordType.Create("BoolTest3", "BL3", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "active", "Active", "Active", FieldType.Boolean, false, 1),
        };
        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        SetupRecordType(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Bool Null",
        [
            new FieldValueInput("active", null, null, null, null)
        ]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_BooleanFieldWithInvalidString_ShouldThrowValidation()
    {
        var rt = RecordType.Create("BoolTest4", "BL4", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "active", "Active", "Active", FieldType.Boolean, false, 1),
        };
        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        SetupRecordType(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Bool Invalid",
        [
            new FieldValueInput("active", "maybe", null, null, null)
        ]);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
    }

    [Fact]
    public async Task Handle_NoActiveVersion_ShouldThrow()
    {
        var rt = RecordType.Create("NoVersion", "NV", null);
        _recordTypeRepo.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test", []);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*no active version*");
    }

    [Fact]
    public async Task Handle_DateField_ShouldCreateDate()
    {
        var rt = RecordType.Create("DateTest", "DTE", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "hire_date", "HireDate", "Hire Date", FieldType.Date, false, 1),
        };
        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        SetupRecordType(rt);

        var command = new CreateRecordCommand(Guid.NewGuid(), "Test Date",
        [
            new FieldValueInput("hire_date", null, null, new DateTime(2024, 6, 15), null)
        ]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
    }
}
