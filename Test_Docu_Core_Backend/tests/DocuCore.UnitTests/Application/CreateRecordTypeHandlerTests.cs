using DocuCore.Application.Commands;
using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentAssertions;
using NSubstitute;

namespace DocuCore.UnitTests.Application;

public sealed class CreateRecordTypeHandlerTests
{
    private readonly IRecordTypeRepository _repository = Substitute.For<IRecordTypeRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICacheService _cacheService = Substitute.For<ICacheService>();
    private readonly CreateRecordTypeHandler _handler;

    public CreateRecordTypeHandlerTests()
    {
        _handler = new CreateRecordTypeHandler(_repository, _unitOfWork, _cacheService);
    }

    private static CreateRecordTypeCommand ValidCommand() => new(
        "Employee History",
        "EMP",
        "Employee record type",
        [
            new CreateFieldDefinitionDto("employee_name", "EmployeeName", "Employee Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("salary", "Salary", "Salary", "Number", true, 2, null, null, null)
        ]);

    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateRecordTypeWithVersionAndCounter()
    {
        _repository.ExistsByPrefixAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        _repository.ExistsByNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        _repository.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var rt = RecordType.Create("Employee History", "EMP", "Employee record type");
                var fields = new List<FieldDefinition>
                {
                    FieldDefinition.Create(Guid.Empty, "employee_name", "EmployeeName", "Employee Name",
                        FieldType.Text, true, 1),
                    FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary",
                        FieldType.Number, true, 2)
                };
                rt.AddVersion(1, fields);
                rt.InitializeCounter();
                return rt;
            });
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var result = await _handler.Handle(ValidCommand(), CancellationToken.None);

        result.Should().NotBeNull();
        result.Name.Should().Be("Employee History");
        result.Prefix.Should().Be("EMP");
        result.Versions.Should().HaveCount(1);
        result.Versions[0].FieldDefinitions.Should().HaveCount(2);

        await _repository.Received(1).AddAsync(Arg.Any<RecordType>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DuplicatePrefix_ShouldThrowBusinessRuleViolation()
    {
        _repository.ExistsByPrefixAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);

        var act = () => _handler.Handle(ValidCommand(), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*prefix*already exists*");
    }

    [Fact]
    public async Task Handle_DuplicateName_ShouldThrowBusinessRuleViolation()
    {
        _repository.ExistsByPrefixAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        _repository.ExistsByNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);

        var act = () => _handler.Handle(ValidCommand(), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*name*already exists*");
    }

    [Fact]
    public async Task Handle_InvalidDataType_ShouldThrowBusinessRuleViolation()
    {
        _repository.ExistsByPrefixAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        _repository.ExistsByNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);

        var command = new CreateRecordTypeCommand("Test", "TST", null,
            [new CreateFieldDefinitionDto("field", "Field", "Field", "InvalidType", true, 1, null, null, null)]);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*Invalid data type*");
    }

    [Fact]
    public async Task Handle_WithListFieldAndOptions_ShouldCreateSuccessfully()
    {
        _repository.ExistsByPrefixAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        _repository.ExistsByNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        _repository.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var rt = RecordType.Create("Test", "TST", null);
                var field = FieldDefinition.Create(Guid.Empty, "dept", "Department", "Department",
                    FieldType.List, true, 1);
                field.AddOption("IT", 1);
                field.AddOption("HR", 2);
                rt.AddVersion(1, [field]);
                rt.InitializeCounter();
                return rt;
            });
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var command = new CreateRecordTypeCommand("Test", "TST", null,
            [new CreateFieldDefinitionDto("dept", "Department", "Department", "List", true, 1, null, null,
                [new FieldOptionInputDto("IT", 1), new FieldOptionInputDto("HR", 2)])]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.Versions[0].FieldDefinitions[0].Options.Should().HaveCount(2);
    }
}
