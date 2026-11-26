namespace DocuCore.Api.Configuration;

public sealed class CacheOptions
{
    public const string SectionName = "Cache";

    public int DefaultTtlMinutes { get; set; } = 60;

    public int VersionedConfigTtlMinutes { get; set; } = 1440;

    public int RecordTypeListTtlMinutes { get; set; } = 30;

    public int OperationTimeoutMs { get; set; } = 2000;

    public string KeyPrefix { get; set; } = "docucore:";
}
