using DocuCore.Application.Ports.Outbound;
using Microsoft.Extensions.Logging;
using UglyToad.PdfPig;

namespace DocuCore.Infrastructure.Storage;

internal static partial class PdfValidatorLogMessages
{
    [LoggerMessage(Level = LogLevel.Debug, Message = "PDF validation passed: {PageCount} page(s), version {Version}")]
    public static partial void PdfValidationPassed(ILogger logger, int pageCount, double version);

    [LoggerMessage(Level = LogLevel.Warning, Message = "PDF structural validation failed")]
    public static partial void PdfValidationFailed(ILogger logger, Exception ex);
}

public sealed class PdfContentValidator(ILogger<PdfContentValidator> logger) : IPdfValidator
{
    private static readonly byte[] PdfMagicBytes = "%PDF-"u8.ToArray();

    public PdfValidationResult Validate(Stream stream)
    {
        if (stream is null || !stream.CanRead)
            return PdfValidationResult.Invalid("Stream is null or not readable.");

        if (stream.CanSeek && stream.Length == 0)
            return PdfValidationResult.Invalid("File is empty.");

        try
        {
            if (stream.CanSeek)
                stream.Position = 0;

            byte[] header = new byte[5];
            int bytesRead = stream.Read(header, 0, 5);
            if (bytesRead < 5 || !header.AsSpan().SequenceEqual(PdfMagicBytes))
            {
                return PdfValidationResult.Invalid(
                    "File does not have a valid PDF header (%PDF-). " +
                    "The file may have been renamed to .pdf but is not actually a PDF document.");
            }

            if (stream.CanSeek)
                stream.Position = 0;

            using var document = PdfDocument.Open(stream);

            if (document.NumberOfPages < 1)
                return PdfValidationResult.Invalid("PDF document contains no pages.");

            PdfValidatorLogMessages.PdfValidationPassed(logger, document.NumberOfPages, document.Version);

            if (stream.CanSeek)
                stream.Position = 0;

            return PdfValidationResult.Valid();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            PdfValidatorLogMessages.PdfValidationFailed(logger, ex);

            if (stream.CanSeek)
                stream.Position = 0;

            return PdfValidationResult.Invalid(
                $"PDF structural validation failed: {ex.Message}. " +
                "The file may be corrupted or not a valid PDF document.");
        }
    }
}
