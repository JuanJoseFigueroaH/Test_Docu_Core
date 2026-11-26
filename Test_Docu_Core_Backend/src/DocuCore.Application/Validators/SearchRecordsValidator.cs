using DocuCore.Application.Queries;
using FluentValidation;

namespace DocuCore.Application.Validators;

public sealed class SearchRecordsValidator : AbstractValidator<SearchRecordsQuery>
{
    private static readonly HashSet<string> ValidOperators = new(StringComparer.OrdinalIgnoreCase)
    {
        "eq", "ne", "gt", "gte", "lt", "lte", "contains", "in", "between"
    };

    private static readonly HashSet<string> ValidSortDirections = new(StringComparer.OrdinalIgnoreCase)
    {
        "asc", "desc"
    };

    public SearchRecordsValidator()
    {
        RuleFor(x => x.RecordTypeId)
            .NotEmpty().WithMessage("RecordTypeId is required.");

        RuleFor(x => x.Page)
            .GreaterThan(0).WithMessage("Page must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("Page size must be between 1 and 100.");

        RuleFor(x => x.Filters)
            .Must(f => f is null || f.Count <= 10)
            .WithMessage("Maximum 10 filters allowed.");

        RuleForEach(x => x.Filters).ChildRules(filter =>
        {
            filter.RuleFor(f => f.FieldKey)
                .NotEmpty().WithMessage("Filter FieldKey is required.");

            filter.RuleFor(f => f.Operator)
                .NotEmpty().WithMessage("Filter Operator is required.")
                .Must(op => ValidOperators.Contains(op))
                .WithMessage(f => $"Invalid operator '{f.Operator}'. Allowed: {string.Join(", ", ValidOperators)}.");

            filter.RuleFor(f => f.Value)
                .NotNull().When(f => f.Operator != "between")
                .WithMessage("Filter Value is required.");

            filter.RuleFor(f => f.ValueTo)
                .NotNull().When(f => string.Equals(f.Operator, "between", StringComparison.OrdinalIgnoreCase))
                .WithMessage("ValueTo is required for 'between' operator.");
        });

        When(x => x.Sort is not null, () =>
        {
            RuleFor(x => x.Sort!.FieldKey)
                .NotEmpty().WithMessage("Sort FieldKey is required.");

            RuleFor(x => x.Sort!.Direction)
                .Must(d => ValidSortDirections.Contains(d))
                .WithMessage("Sort direction must be 'asc' or 'desc'.");
        });
    }
}
