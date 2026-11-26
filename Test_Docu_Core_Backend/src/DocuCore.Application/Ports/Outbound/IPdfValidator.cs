namespace DocuCore.Application.Ports.Outbound;

public interface IPdfValidator
{
    PdfValidationResult Validate(Stream stream);
}

public sealed record PdfValidationResult(bool IsValid, string? ErrorMessage = null)
{
    public static PdfValidationResult Valid() => new(true);
    public static PdfValidationResult Invalid(string message) => new(false, message);
}
