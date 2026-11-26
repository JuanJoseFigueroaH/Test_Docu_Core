using DocuCore.Domain.Entities;

namespace DocuCore.Application.Ports.Outbound;

public interface IRecordTypeRepository
{
    Task<RecordType?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<RecordType?> GetByIdWithVersionsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<RecordType?> GetByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
    Task<List<RecordType>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task AddAsync(RecordType recordType, CancellationToken cancellationToken = default);
    Task UpdateAsync(RecordType recordType, CancellationToken cancellationToken = default);
    Task<bool> ExistsByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default);

    Task<RecordType?> GetByVersionIdAsync(Guid versionId, CancellationToken cancellationToken = default);

    void TrackNewVersion(RecordTypeVersion version);

    Task<int> CountRecordsByVersionIdAsync(Guid versionId, CancellationToken cancellationToken = default);

    Task<Dictionary<Guid, int>> CountRecordsByRecordTypeIdAsync(Guid recordTypeId, CancellationToken cancellationToken = default);
}
