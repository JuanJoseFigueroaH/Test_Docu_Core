using System.Security.Cryptography;
using DocuCore.Application.Commands;
using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DocuCore.Application.Handlers;

internal static partial class UploadDocumentLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Document {DocumentId} published successfully for record {RecordId}")]
    public static partial void DocumentPublished(ILogger logger, Guid documentId, Guid recordId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to publish document {DocumentId} from temp to permanent storage. Document remains in Uploading state for retry.")]
    public static partial void PublishFailed(ILogger logger, Exception ex, Guid documentId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to clean up temp file {TempKey} after upload failure")]
    public static partial void TempCleanupFailed(ILogger logger, Exception ex, string tempKey);
}

public sealed class UploadDocumentHandler(
    IRecordRepository recordRepository,
    IDocumentRepository documentRepository,
    IFileStorageService fileStorageService,
    IPdfValidator pdfValidator,
    IUnitOfWork unitOfWork,
    ILogger<UploadDocumentHandler> logger) : IRequestHandler<UploadDocumentCommand, DocumentDto>
{
    private const long MaxFileSizeBytes = 20 * 1024 * 1024; // 20 MiB

    public async Task<DocumentDto> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        var record = await recordRepository.GetByIdAsync(request.RecordId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Record), request.RecordId);

        if (request.FileStream is null || request.FileSizeBytes <= 0)
            throw new BusinessRuleViolationException("Uploaded file is empty.");

        if (request.FileSizeBytes > MaxFileSizeBytes)
            throw new BusinessRuleViolationException(
                $"File size ({request.FileSizeBytes:N0} bytes) exceeds the maximum allowed size ({MaxFileSizeBytes:N0} bytes / 20 MiB).");

        var validationResult = pdfValidator.Validate(request.FileStream);
        if (!validationResult.IsValid)
            throw new BusinessRuleViolationException($"Invalid PDF file: {validationResult.ErrorMessage}");

        request.FileStream.Position = 0;

        string tempKey = await fileStorageService.SaveToTempAsync(request.FileStream, cancellationToken);

        try
        {
            string sha256 = await ComputeSha256Async(request.FileStream, cancellationToken);

            string sanitizedFileName = SanitizeFileName(request.FileName);

            var document = Document.Create(
                record.Id,
                sanitizedFileName,
                "application/pdf",
                request.FileSizeBytes,
                tempKey,
                sha256,
                request.Description);

            await documentRepository.AddAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            try
            {
                string permanentKey = await fileStorageService.PublishAsync(tempKey, cancellationToken);
                document.MarkAvailable(permanentKey);
                await unitOfWork.SaveChangesAsync(cancellationToken);

                UploadDocumentLogMessages.DocumentPublished(logger, document.Id, record.Id);
            }
            catch (Exception ex)
            {
                UploadDocumentLogMessages.PublishFailed(logger, ex, document.Id);
                document.MarkFailed();
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return DocumentMapper.ToDto(document);
        }
        catch (Exception)
        {
            try
            {
                await fileStorageService.DeleteTempAsync(tempKey, cancellationToken);
            }
            catch (Exception cleanupEx)
            {
                UploadDocumentLogMessages.TempCleanupFailed(logger, cleanupEx, tempKey);
            }
            throw;
        }
    }

    private static async Task<string> ComputeSha256Async(Stream stream, CancellationToken cancellationToken)
    {
        stream.Position = 0;
        byte[] hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    internal static string SanitizeFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return $"document_{Guid.NewGuid():N}.pdf";

        string name = Path.GetFileName(fileName);

        char[] invalidChars = Path.GetInvalidFileNameChars();
        name = new string(name.Where(c => !invalidChars.Contains(c)).ToArray());

        name = name.Trim().Trim('.');

        if (string.IsNullOrWhiteSpace(name))
            return $"document_{Guid.NewGuid():N}.pdf";

        if (name.Length > 200)
            name = name[..200];

        return name;
    }
}
