using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Commands;

public sealed record UploadDocumentCommand(
    Guid RecordId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    Stream FileStream,
    string? Description) : IRequest<DocumentDto>;
