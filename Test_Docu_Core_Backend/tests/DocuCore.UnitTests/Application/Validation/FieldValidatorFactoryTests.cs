using DocuCore.Application.Validation;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using FluentAssertions;

namespace DocuCore.UnitTests.Application.Validation;

public sealed class FieldValidatorFactoryTests
{
    private readonly FieldValidatorFactory _factory;

    public FieldValidatorFactoryTests()
    {
        var keyed = new List<KeyedFieldValidator>
        {
            new(FieldType.Text, new TextFieldValidator()),
            new(FieldType.Number, new NumberFieldValidator()),
            new(FieldType.Date, new DateFieldValidator()),
            new(FieldType.Boolean, new BooleanFieldValidator()),
            new(FieldType.List, new ListFieldValidator())
        };
        _factory = new FieldValidatorFactory(keyed);
    }

    [Theory]
    [InlineData(FieldType.Text)]
    [InlineData(FieldType.Number)]
    [InlineData(FieldType.Date)]
    [InlineData(FieldType.Boolean)]
    [InlineData(FieldType.List)]
    public void GetValidator_AllFieldTypes_ShouldReturnCorrectValidator(FieldType fieldType)
    {
        var validator = _factory.GetValidator(fieldType);
        validator.Should().NotBeNull();
    }

    [Fact]
    public void ValidateAll_UnknownField_ShouldReturnError()
    {
        var version = CreateVersion(
            CreateFieldDef("name", "Name", FieldType.Text, true));

        var inputs = new Dictionary<string, FieldValueRawInput>(StringComparer.OrdinalIgnoreCase)
        {
            ["unknown_field"] = new("unknown_field", "value", null, null, null)
        };

        var errors = _factory.ValidateAll(version, inputs);
        errors.Should().ContainKey("unknown_field");
        errors["unknown_field"].Should().Contain(e => e.Contains("Unknown field"));
    }

    [Fact]
    public void ValidateAll_MissingRequiredField_ShouldReturnError()
    {
        var version = CreateVersion(
            CreateFieldDef("name", "Name", FieldType.Text, true));

        var inputs = new Dictionary<string, FieldValueRawInput>(StringComparer.OrdinalIgnoreCase);

        var errors = _factory.ValidateAll(version, inputs);
        errors.Should().ContainKey("name");
        errors["name"].Should().Contain(e => e.Contains("required"));
    }

    [Fact]
    public void ValidateAll_AllFieldsValid_ShouldReturnEmpty()
    {
        var version = CreateVersion(
            CreateFieldDef("name", "Name", FieldType.Text, true),
            CreateFieldDef("salary", "Salary", FieldType.Number, false));

        var inputs = new Dictionary<string, FieldValueRawInput>(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = new("name", "John Doe", null, null, null),
            ["salary"] = new("salary", null, 50000m, null, null)
        };

        var errors = _factory.ValidateAll(version, inputs);
        errors.Should().BeEmpty();
    }

    [Fact]
    public void ValidateAll_OptionalMissing_ShouldPass()
    {
        var version = CreateVersion(
            CreateFieldDef("name", "Name", FieldType.Text, true),
            CreateFieldDef("notes", "Notes", FieldType.Text, false));

        var inputs = new Dictionary<string, FieldValueRawInput>(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = new("name", "John", null, null, null)
        };

        var errors = _factory.ValidateAll(version, inputs);
        errors.Should().BeEmpty();
    }

    [Fact]
    public void ValidateAll_MultipleErrors_ShouldReturnAll()
    {
        var version = CreateVersion(
            CreateFieldDef("name", "Name", FieldType.Text, true),
            CreateFieldDef("salary", "Salary", FieldType.Number, true));

        var inputs = new Dictionary<string, FieldValueRawInput>(StringComparer.OrdinalIgnoreCase)
        {
            ["unknown"] = new("unknown", "value", null, null, null)
        };

        var errors = _factory.ValidateAll(version, inputs);
        errors.Should().HaveCountGreaterThanOrEqualTo(3); // unknown + 2 missing required
    }

    private static FieldDefinition CreateFieldDef(string key, string label, FieldType type, bool required)
        => FieldDefinition.Create(Guid.NewGuid(), key, key, label, type, required, 1);

    private static RecordTypeVersion CreateVersion(params FieldDefinition[] fields)
    {
        var rt = RecordType.Create("Test", "TST", null);
        return rt.AddVersion(1, fields.ToList());
    }
}
