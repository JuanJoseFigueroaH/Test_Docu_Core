namespace DocuCore.Application.Constants;

public static class CacheKeys
{
    private const string Prefix = "docucore:";

    public static string RecordType(Guid id) =>
        $"{Prefix}record-type:{id}";

    public static string RecordTypeList() =>
        $"{Prefix}record-types:active-list";

    public static string RecordTypePrefix() =>
        $"{Prefix}record-type:";

    public static string RecordTypeListPrefix() =>
        $"{Prefix}record-types:";

    public static string RecordTypeVersion(Guid recordTypeId, int versionNumber) =>
        $"{Prefix}record-type:{recordTypeId}:version:{versionNumber}";

    public static string RecordTypeVersions(Guid recordTypeId) =>
        $"{Prefix}record-type:{recordTypeId}:versions";

    public static string FieldDefinitions(Guid recordTypeId, int versionNumber) =>
        $"{Prefix}record-type:{recordTypeId}:fields:{versionNumber}";

    public static string FieldOptions(Guid fieldDefinitionId) =>
        $"{Prefix}field:{fieldDefinitionId}:options";

    public static string RecordTypeAllKeysPrefix(Guid recordTypeId) =>
        $"{Prefix}record-type:{recordTypeId}";
}
