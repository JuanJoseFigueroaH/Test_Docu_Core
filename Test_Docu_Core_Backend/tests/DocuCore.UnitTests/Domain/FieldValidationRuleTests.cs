using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using DocuCore.Domain.Rules;
using FluentAssertions;

namespace DocuCore.UnitTests.Domain;

public sealed class FieldValidationRuleTests
{
    [Fact]
    public void ValidateText_RequiredFieldWithNull_ShouldThrow()
    {
        var field = CreateField("name", "Name", FieldType.Text, true);

        var act = () => FieldValidationRule.ValidateText(field, null);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void ValidateText_OptionalFieldWithNull_ShouldNotThrow()
    {
        var field = CreateField("name", "Name", FieldType.Text, false);

        var act = () => FieldValidationRule.ValidateText(field, null);

        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateNumber_RequiredWithNull_ShouldThrow()
    {
        var field = CreateField("amount", "Amount", FieldType.Number, true);

        var act = () => FieldValidationRule.ValidateNumber(field, null);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void ValidateNumber_RequiredWithValue_ShouldNotThrow()
    {
        var field = CreateField("amount", "Amount", FieldType.Number, true);

        var act = () => FieldValidationRule.ValidateNumber(field, 123.45m);

        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateDate_RequiredWithNull_ShouldThrow()
    {
        var field = CreateField("start_date", "Start Date", FieldType.Date, true);

        var act = () => FieldValidationRule.ValidateDate(field, null);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void ValidateBoolean_RequiredWithNull_ShouldThrow()
    {
        var field = CreateField("active", "Active", FieldType.Boolean, true);

        var act = () => FieldValidationRule.ValidateBoolean(field, null);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void ValidateList_RequiredWithNull_ShouldThrow()
    {
        var field = CreateListField("department", "Department", true, ["IT", "HR", "Sales"]);

        var act = () => FieldValidationRule.ValidateList(field, null);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void ValidateList_WithInvalidOption_ShouldThrow()
    {
        var field = CreateListField("department", "Department", true, ["IT", "HR", "Sales"]);

        var act = () => FieldValidationRule.ValidateList(field, Guid.NewGuid());

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void ValidateList_WithValidOption_ShouldNotThrow()
    {
        var field = CreateListField("department", "Department", true, ["IT", "HR"]);
        var validOptionId = field.Options.First().Id;

        var act = () => FieldValidationRule.ValidateList(field, validOptionId);

        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateText_WithPatternMismatch_ShouldThrow()
    {
        var field = FieldDefinition.Create(
            Guid.NewGuid(), "code", "Code", "Code", FieldType.Text, true, 1,
            validationPattern: "^[A-Z]{3}$");

        var act = () => FieldValidationRule.ValidateText(field, "abc123");

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void ValidateText_WithPatternMatch_ShouldNotThrow()
    {
        var field = FieldDefinition.Create(
            Guid.NewGuid(), "code", "Code", "Code", FieldType.Text, true, 1,
            validationPattern: "^[A-Z]{3}$");

        var act = () => FieldValidationRule.ValidateText(field, "ABC");

        act.Should().NotThrow();
    }

    private static FieldDefinition CreateField(string key, string label, FieldType type, bool required)
    {
        return FieldDefinition.Create(Guid.NewGuid(), key, key, label, type, required, 1);
    }

    private static FieldDefinition CreateListField(string key, string label, bool required, List<string> options)
    {
        var field = FieldDefinition.Create(Guid.NewGuid(), key, key, label, FieldType.List, required, 1);
        int order = 1;
        foreach (string opt in options)
        {
            field.AddOption(opt, order++);
        }
        return field;
    }
}
