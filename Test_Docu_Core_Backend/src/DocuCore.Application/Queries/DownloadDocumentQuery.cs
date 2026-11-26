using MediatR;

namespace DocuCore.Application.Queries;

public sealed record DownloadDocumentQuery(Guid RecordId, Guid DocumentId) : IRequest<DocumentDownloadResult>;

public sealed record DocumentDownloadResult(
    Stream FileStream,
    string ContentType,
    string FileName,
    long FileSizeBytes);
