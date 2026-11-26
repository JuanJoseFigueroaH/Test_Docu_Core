namespace DocuCore.Application.DTOs;

public sealed class RecordSearchCriteria
{
    public Guid? RecordTypeId { get; init; }
    public string? Title { get; init; }
    public string? Code { get; init; }
    public string? Status { get; init; }
    public List<DynamicFieldFilter>? DynamicFilters { get; init; }
    public string? SortBy { get; init; }
    public string? SortByFieldKey { get; init; }
    public bool SortDescending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed class DynamicFieldFilter
{
    public string FieldKey { get; init; } = default!;
    public string? TextValue { get; init; }
    public decimal? NumberValue { get; init; }
    public DateTime? DateValue { get; init; }
    public Guid? OptionId { get; init; }
    public string Operator { get; init; } = "eq";
}
