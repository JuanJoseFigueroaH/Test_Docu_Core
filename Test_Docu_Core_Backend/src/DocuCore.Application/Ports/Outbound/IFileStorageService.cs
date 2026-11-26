namespace DocuCore.Application.Ports.Outbound;

public interface IFileStorageService
{
    Task<string> SaveToTempAsync(Stream fileStream, CancellationToken cancellationToken = default);

    Task<string> PublishAsync(string tempKey, CancellationToken cancellationToken = default);

    Task<Stream> GetAsync(string storageKey, CancellationToken cancellationToken = default);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);

    Task DeleteTempAsync(string tempKey, CancellationToken cancellationToken = default);
}
