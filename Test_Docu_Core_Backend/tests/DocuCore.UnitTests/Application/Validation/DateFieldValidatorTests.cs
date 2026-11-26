using DocuCore.Application.Validation;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using FluentAssertions;

namespace DocuCore.UnitTests.Application.Validation;

public sealed class DateFieldValidatorTests
{
    private readonly DateFieldValidator _validator = new();

    private static FieldDefinition CreateField(bool required)
        => FieldDefinition.Create(Guid.NewGuid(), "start_date", "StartDate", "Start Date", FieldType.Date, required, 1);

    [Fact]
    public void Required_WithValue_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(true),
            new FieldValueRawInput("start_date", null, null, new DateTime(2024, 6, 15), null));
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Required_WithNull_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true), null);
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Fact]
    public void Required_WithNullDate_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true),
            new FieldValueRawInput("start_date", null, null, null, null));
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Fact]
    public void Optional_WithNull_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(false), null);
        errors.Should().BeEmpty();
    }

    [Theory]
    [InlineData(2024, 1, 1)]
    [InlineData(2000, 12, 31)]
    [InlineData(1990, 6, 15)]
    public void ValidDates_ShouldPass(int year, int month, int day)
    {
        var errors = _validator.Validate(CreateField(true),
            new FieldValueRawInput("start_date", null, null, new DateTime(year, month, day), null));
        errors.Should().BeEmpty();
    }
}
