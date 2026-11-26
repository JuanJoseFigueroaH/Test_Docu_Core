using DocuCore.Application.DTOs;
using FluentAssertions;

namespace DocuCore.UnitTests.Application;

public sealed class RecordSearchCriteriaTests
{
    [Fact]
    public void RecordSearchCriteria_DefaultValues_AreCorrect()
    {
        var criteria = new RecordSearchCriteria();

        criteria.RecordTypeId.Should().BeNull();
        criteria.Title.Should().BeNull();
        criteria.Code.Should().BeNull();
        criteria.Status.Should().BeNull();
        criteria.DynamicFilters.Should().BeNull();
        criteria.SortBy.Should().BeNull();
        criteria.SortByFieldKey.Should().BeNull();
        criteria.SortDescending.Should().BeFalse();
        criteria.Page.Should().Be(1);
        criteria.PageSize.Should().Be(20);
    }

    [Fact]
    public void RecordSearchCriteria_CanSetAllProperties()
    {
        var typeId = Guid.NewGuid();
        var criteria = new RecordSearchCriteria
        {
            RecordTypeId = typeId,
            Title = "Test",
            Code = "EMP-001",
            Status = "Active",
            SortBy = "CreatedAt",
            SortByFieldKey = "name",
            SortDescending = true,
            Page = 3,
            PageSize = 50,
            DynamicFilters =
            [
                new DynamicFieldFilter { FieldKey = "salary", NumberValue = 50000m, Operator = "gte" }
            ]
        };

        criteria.RecordTypeId.Should().Be(typeId);
        criteria.Title.Should().Be("Test");
        criteria.Code.Should().Be("EMP-001");
        criteria.Status.Should().Be("Active");
        criteria.SortBy.Should().Be("CreatedAt");
        criteria.SortByFieldKey.Should().Be("name");
        criteria.SortDescending.Should().BeTrue();
        criteria.Page.Should().Be(3);
        criteria.PageSize.Should().Be(50);
        criteria.DynamicFilters.Should().HaveCount(1);
    }

    [Fact]
    public void DynamicFieldFilter_DefaultValues_AreCorrect()
    {
        var filter = new DynamicFieldFilter();

        filter.TextValue.Should().BeNull();
        filter.NumberValue.Should().BeNull();
        filter.DateValue.Should().BeNull();
        filter.OptionId.Should().BeNull();
        filter.Operator.Should().Be("eq");
    }

    [Fact]
    public void DynamicFieldFilter_CanSetAllProperties()
    {
        var optionId = Guid.NewGuid();
        var date = DateTime.UtcNow;
        var filter = new DynamicFieldFilter
        {
            FieldKey = "test_field",
            TextValue = "hello",
            NumberValue = 123.45m,
            DateValue = date,
            OptionId = optionId,
            Operator = "contains"
        };

        filter.FieldKey.Should().Be("test_field");
        filter.TextValue.Should().Be("hello");
        filter.NumberValue.Should().Be(123.45m);
        filter.DateValue.Should().Be(date);
        filter.OptionId.Should().Be(optionId);
        filter.Operator.Should().Be("contains");
    }
}
