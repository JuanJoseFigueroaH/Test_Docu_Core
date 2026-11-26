using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using DocuCore.Domain.Rules;
using FluentAssertions;

namespace DocuCore.UnitTests.Domain;

public sealed class FieldDefinitionTests
{
    [Fact]
    public void Create_WithValidInputs_ShouldSucceed()
    {
        var field = FieldDefinition.Create(
            Guid.NewGuid(), "employee_name", "EmployeeName", "Employee Name",
            FieldType.Text, true, 1);

        field.FieldKey.Should().Be("employee_name");
        field.Name.Should().Be("EmployeeName");
        field.Label.Should().Be("Employee Name");
        field.DataType.Should().Be(FieldType.Text);
        field.IsRequired.Should().BeTrue();
        field.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Create_WithEmptyFieldKey_ShouldThrow()
    {
        var act = () => FieldDefinition.Create(
            Guid.NewGuid(), "", "Name", "Name", FieldType.Text, true, 1);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void Create_WithEmptyName_ShouldThrow()
    {
        var act = () => FieldDefinition.Create(
            Guid.NewGuid(), "key", "", "Label", FieldType.Text, true, 1);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void Create_WithEmptyLabel_ShouldThrow()
    {
        var act = () => FieldDefinition.Create(
            Guid.NewGuid(), "key", "Name", "", FieldType.Text, true, 1);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void Create_WithZeroDisplayOrder_ShouldThrow()
    {
        var act = () => FieldDefinition.Create(
            Guid.NewGuid(), "key", "Name", "Label", FieldType.Text, true, 0);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void Create_WithFieldKeyExceedingMaxLength_ShouldThrow()
    {
        string longKey = new('a', DomainConstants.MaxFieldKeyLength + 1);
        var act = () => FieldDefinition.Create(
            Guid.NewGuid(), longKey, "Name", "Label", FieldType.Text, true, 1);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void AddOption_ToListField_ShouldSucceed()
    {
        var field = FieldDefinition.Create(
            Guid.NewGuid(), "dept", "Department", "Department", FieldType.List, true, 1);

        field.AddOption("IT", 1);
        field.AddOption("HR", 2);

        field.Options.Should().HaveCount(2);
    }

    [Fact]
    public void AddOption_ToNonListField_ShouldThrow()
    {
        var field = FieldDefinition.Create(
            Guid.NewGuid(), "name", "Name", "Name", FieldType.Text, true, 1);

        var act = () => field.AddOption("Option1", 1);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void AddOption_DuplicateValue_ShouldThrow()
    {
        var field = FieldDefinition.Create(
            Guid.NewGuid(), "dept", "Department", "Department", FieldType.List, true, 1);
        field.AddOption("IT", 1);

        var act = () => field.AddOption("IT", 2);

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*Duplicate option*");
    }

    [Fact]
    public void AddOption_DuplicateValue_CaseInsensitive_ShouldThrow()
    {
        var field = FieldDefinition.Create(
            Guid.NewGuid(), "dept", "Department", "Department", FieldType.List, true, 1);
        field.AddOption("IT", 1);

        var act = () => field.AddOption("it", 2);

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*Duplicate option*");
    }

    [Fact]
    public void AddOption_ExceedingMaxOptions_ShouldThrow()
    {
        var field = FieldDefinition.Create(
            Guid.NewGuid(), "dept", "Department", "Department", FieldType.List, true, 1);
        for (int i = 0; i < DomainConstants.MaxOptionsPerField; i++)
            field.AddOption($"Option{i}", i + 1);

        var act = () => field.AddOption("OneMore", DomainConstants.MaxOptionsPerField + 1);

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage($"*{DomainConstants.MaxOptionsPerField}*");
    }

    [Fact]
    public void SoftDelete_ShouldSetIsDeleted()
    {
        var field = FieldDefinition.Create(
            Guid.NewGuid(), "name", "Name", "Name", FieldType.Text, true, 1);

        field.SoftDelete();

        field.IsDeleted.Should().BeTrue();
    }
}
