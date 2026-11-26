using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DocuCore.Infrastructure.Persistence;

public sealed class UnitOfWork(DocuCoreDbContext context) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException(
                "A concurrency conflict occurred. The entity was modified by another operation. " +
                $"Details: {ex.Message}");
        }
    }
}
