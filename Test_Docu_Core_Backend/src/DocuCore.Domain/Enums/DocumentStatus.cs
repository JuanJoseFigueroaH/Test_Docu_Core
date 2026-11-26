namespace DocuCore.Domain.Enums;

public enum DocumentStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public enum StorageStatus
{
    Uploading = 1,
    Available = 2,
    Failed = 3,
    Orphaned = 4
}
