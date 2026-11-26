using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class GetDocumentByIdHandler(
    IRecordRepository recordRepository,
    IDocumentRepository documentRepository) : IRequestHandler<GetDocumentByIdQuery, DocumentDto?>
{
    public async Task<DocumentDto?> Handle(GetDocumentByIdQuery request, CancellationToken cancellationToken)
    {
        _ = await recordRepository.GetByIdAsync(request.RecordId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Record), request.RecordId);

        var document = await documentRepository.GetByIdAsync(request.DocumentId, cancellationToken);

        if (document is null || document.RecordId != request.RecordId)
            return null;

        if (document.StorageStatus != StorageStatus.Available)
            return null;

        return DocumentMapper.ToDto(document);
    }
}
