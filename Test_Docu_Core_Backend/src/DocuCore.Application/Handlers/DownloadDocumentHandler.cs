using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class DownloadDocumentHandler(
    IRecordRepository recordRepository,
    IDocumentRepository documentRepository,
    IFileStorageService fileStorageService) : IRequestHandler<DownloadDocumentQuery, DocumentDownloadResult>
{
    public async Task<DocumentDownloadResult> Handle(DownloadDocumentQuery request, CancellationToken cancellationToken)
    {
        _ = await recordRepository.GetByIdAsync(request.RecordId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Record), request.RecordId);

        var document = await documentRepository.GetByIdAsync(request.DocumentId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Document), request.DocumentId);

        if (document.RecordId != request.RecordId)
            throw new EntityNotFoundException(nameof(Document), request.DocumentId);

        if (document.StorageStatus != StorageStatus.Available)
            throw new BusinessRuleViolationException(
                "Document is not available for download. Current storage status: " + document.StorageStatus);

        var stream = await fileStorageService.GetAsync(document.StorageKey, cancellationToken);

        string safeFileName = SanitizeForContentDisposition(document.FileName);

        return new DocumentDownloadResult(
            stream,
            document.ContentType,
            safeFileName,
            document.FileSizeBytes);
    }

    private static string SanitizeForContentDisposition(string fileName)
    {
        string safe = new(fileName.Where(c =>
            !char.IsControl(c) && c != '"' && c != '\\' && c != '/').ToArray());

        return string.IsNullOrWhiteSpace(safe) ? "document.pdf" : safe;
    }
}
