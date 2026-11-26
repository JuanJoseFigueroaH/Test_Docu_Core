using DocuCore.Application.Commands;
using FluentValidation;

namespace DocuCore.Application.Validators;

public sealed class CreateRecordValidator : AbstractValidator<CreateRecordCommand>
{
    public CreateRecordValidator()
    {
        RuleFor(x => x.RecordTypeId)
            .NotEmpty().WithMessage("Record type is required.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(500).WithMessage("Title cannot exceed 500 characters.");
    }
}
