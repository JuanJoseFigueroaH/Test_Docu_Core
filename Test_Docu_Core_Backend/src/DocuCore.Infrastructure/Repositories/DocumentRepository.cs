using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DocuCore.Infrastructure.Repositories;

public sealed class DocumentRepository(DocuCoreDbContext context) : IDocumentRepository
{
    public async Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Documents.FindAsync([id], cancellationToken);
    }

    public async Task<List<Document>> GetByRecordIdAsync(Guid recordId, CancellationToken cancellationToken = default)
    {
        return await context.Documents
            .Where(d => d.RecordId == recordId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Document document, CancellationToken cancellationToken = default)
    {
        await context.Documents.AddAsync(document, cancellationToken);
    }

    public Task UpdateAsync(Document document, CancellationToken cancellationToken = default)
    {
        context.Documents.Update(document);
        return Task.CompletedTask;
    }
}
