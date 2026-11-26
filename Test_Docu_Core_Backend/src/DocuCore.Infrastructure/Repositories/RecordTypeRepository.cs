using System.Diagnostics.CodeAnalysis;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DocuCore.Infrastructure.Repositories;

[SuppressMessage("Performance", "CA1862:Use the 'StringComparison' method overloads to perform case-insensitive string comparisons", Justification = "EF Core LINQ-to-SQL does not support StringComparison overloads.")]
public sealed class RecordTypeRepository(DocuCoreDbContext context) : IRecordTypeRepository
{
    public async Task<RecordType?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.RecordTypes.FindAsync([id], cancellationToken);
    }

    public async Task<RecordType?> GetByIdWithVersionsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.RecordTypes
            .Include(rt => rt.Versions)
                .ThenInclude(v => v.FieldDefinitions)
                    .ThenInclude(fd => fd.Options)
            .Include(rt => rt.Counter)
            .FirstOrDefaultAsync(rt => rt.Id == id, cancellationToken);
    }

    public async Task<RecordType?> GetByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        string normalizedPrefix = prefix.ToUpperInvariant();
        return await context.RecordTypes
            .Include(rt => rt.Versions)
                .ThenInclude(v => v.FieldDefinitions)
                    .ThenInclude(fd => fd.Options)
            .Include(rt => rt.Counter)
            .FirstOrDefaultAsync(rt => rt.Prefix == normalizedPrefix, cancellationToken);
    }

    public async Task<List<RecordType>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        return await context.RecordTypes
            .Include(rt => rt.Versions.Where(v => v.IsActive))
                .ThenInclude(v => v.FieldDefinitions.Where(f => !f.IsDeleted))
                    .ThenInclude(fd => fd.Options.Where(o => o.IsActive))
            .Include(rt => rt.Counter)
            .Where(rt => rt.IsActive)
            .OrderBy(rt => rt.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(RecordType recordType, CancellationToken cancellationToken = default)
    {
        await context.RecordTypes.AddAsync(recordType, cancellationToken);
    }

    public Task UpdateAsync(RecordType recordType, CancellationToken cancellationToken = default)
    {
        context.RecordTypes.Update(recordType);
        return Task.CompletedTask;
    }

    public void TrackNewVersion(RecordTypeVersion version)
    {
        context.Entry(version).State = EntityState.Added;
        foreach (var field in version.FieldDefinitions)
        {
            context.Entry(field).State = EntityState.Added;
            foreach (var option in field.Options)
            {
                context.Entry(option).State = EntityState.Added;
            }
        }
    }

    public async Task<RecordType?> GetByVersionIdAsync(Guid versionId, CancellationToken cancellationToken = default)
    {
        var version = await context.RecordTypeVersions
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == versionId, cancellationToken);

        if (version is null) return null;

        return await context.RecordTypes
            .Include(rt => rt.Versions)
                .ThenInclude(v => v.FieldDefinitions)
                    .ThenInclude(fd => fd.Options)
            .Include(rt => rt.Counter)
            .AsNoTracking()
            .FirstOrDefaultAsync(rt => rt.Id == version.RecordTypeId, cancellationToken);
    }

    public async Task<bool> ExistsByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        string normalizedPrefix = prefix.ToUpperInvariant();
        return await context.RecordTypes
            .AnyAsync(rt => rt.Prefix == normalizedPrefix, cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        string normalizedName = name.Trim();
        return await context.RecordTypes
            .AnyAsync(rt => rt.Name == normalizedName, cancellationToken);
    }

    public async Task<int> CountRecordsByVersionIdAsync(Guid versionId, CancellationToken cancellationToken = default)
    {
        return await context.Records
            .CountAsync(r => r.RecordTypeVersionId == versionId, cancellationToken);
    }

    public async Task<Dictionary<Guid, int>> CountRecordsByRecordTypeIdAsync(Guid recordTypeId, CancellationToken cancellationToken = default)
    {
        var versionIds = await context.RecordTypeVersions
            .Where(v => v.RecordTypeId == recordTypeId)
            .Select(v => v.Id)
            .ToListAsync(cancellationToken);

        if (versionIds.Count == 0)
            return [];

        return await context.Records
            .Where(r => versionIds.Contains(r.RecordTypeVersionId))
            .GroupBy(r => r.RecordTypeVersionId)
            .Select(g => new { VersionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.VersionId, x => x.Count, cancellationToken);
    }
}
