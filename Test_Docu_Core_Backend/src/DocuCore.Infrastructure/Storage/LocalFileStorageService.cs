using System.Globalization;
using DocuCore.Application.Ports.Outbound;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DocuCore.Infrastructure.Storage;

internal static partial class LocalFileStorageLogMessages
{
    [LoggerMessage(Level = LogLevel.Debug, Message = "Saved temp file: {TempFileName}")]
    public static partial void SavedTempFile(ILogger logger, string tempFileName);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Published file: {TempKey} to {PermanentKey}")]
    public static partial void PublishedFile(ILogger logger, string tempKey, string permanentKey);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Deleted published file: {StorageKey}")]
    public static partial void DeletedPublishedFile(ILogger logger, string storageKey);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Deleted temp file: {TempKey}")]
    public static partial void DeletedTempFile(ILogger logger, string tempKey);
}

public sealed class LocalFileStorageService(
    IConfiguration configuration,
    ILogger<LocalFileStorageService> logger) : IFileStorageService
{
    private string BasePath => configuration["FileStorage:BasePath"]
        ?? Path.Combine(Directory.GetCurrentDirectory(), "uploads");

    private string TempPath => Path.Combine(BasePath, "temp");
    private string PublishedPath => Path.Combine(BasePath, "published");

    public async Task<string> SaveToTempAsync(Stream fileStream, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(TempPath);

        string tempFileName = $"{Guid.NewGuid():N}.pdf";
        string fullPath = Path.Combine(TempPath, tempFileName);

        await using var outputStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None,
            bufferSize: 81920, useAsync: true);
        await fileStream.CopyToAsync(outputStream, cancellationToken);

        LocalFileStorageLogMessages.SavedTempFile(logger, tempFileName);
        return tempFileName;
    }

    public Task<string> PublishAsync(string tempKey, CancellationToken cancellationToken = default)
    {
        ValidateKeyIsSafe(tempKey);

        string tempFullPath = Path.Combine(TempPath, tempKey);
        if (!File.Exists(tempFullPath))
            throw new FileNotFoundException($"Temp file not found: {tempKey}");

        string datePath = DateTime.UtcNow.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
        string publishDir = Path.Combine(PublishedPath, datePath);
        Directory.CreateDirectory(publishDir);

        string permanentKey = Path.Combine(datePath, tempKey).Replace('\\', '/');
        string permanentFullPath = Path.Combine(PublishedPath, permanentKey);

        File.Move(tempFullPath, permanentFullPath);
        LocalFileStorageLogMessages.PublishedFile(logger, tempKey, permanentKey);

        return Task.FromResult(permanentKey);
    }

    public Task<Stream> GetAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        ValidateKeyIsSafe(storageKey);

        string fullPath = Path.Combine(PublishedPath, storageKey);

        string resolvedPath = Path.GetFullPath(fullPath);
        string resolvedPublished = Path.GetFullPath(PublishedPath);
        if (!resolvedPath.StartsWith(resolvedPublished, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Access denied: path traversal detected.");

        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"File not found: {storageKey}");

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 81920, useAsync: true);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        ValidateKeyIsSafe(storageKey);

        string fullPath = Path.Combine(PublishedPath, storageKey);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            LocalFileStorageLogMessages.DeletedPublishedFile(logger, storageKey);
        }

        return Task.CompletedTask;
    }

    public Task DeleteTempAsync(string tempKey, CancellationToken cancellationToken = default)
    {
        ValidateKeyIsSafe(tempKey);

        string fullPath = Path.Combine(TempPath, tempKey);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            LocalFileStorageLogMessages.DeletedTempFile(logger, tempKey);
        }

        return Task.CompletedTask;
    }

    private static void ValidateKeyIsSafe(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Storage key cannot be empty.");

        if (key.Contains("..") || key.Contains(':') || key.StartsWith('/') || key.StartsWith('\\'))
            throw new UnauthorizedAccessException("Access denied: invalid storage key.");
    }
}
