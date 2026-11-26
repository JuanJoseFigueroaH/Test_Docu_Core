using System.Data;
using System.Globalization;
using System.Text;
using System.Text.Json;
using DocuCore.Application.Common;
using DocuCore.Application.DTOs;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DocuCore.Infrastructure.Repositories;

public sealed class RecordRepository(DocuCoreDbContext context) : IRecordRepository
{
    private static readonly Dictionary<string, HashSet<string>> TextOperators = new()
    {
        ["Text"] = new(StringComparer.OrdinalIgnoreCase) { "eq", "ne", "contains" },
        ["Number"] = new(StringComparer.OrdinalIgnoreCase) { "eq", "ne", "gt", "gte", "lt", "lte", "between" },
        ["Date"] = new(StringComparer.OrdinalIgnoreCase) { "eq", "ne", "gt", "gte", "lt", "lte", "between" },
        ["Boolean"] = new(StringComparer.OrdinalIgnoreCase) { "eq", "ne" },
        ["List"] = new(StringComparer.OrdinalIgnoreCase) { "eq", "ne", "in" }
    };

    private static readonly Dictionary<string, string> SqlOperatorMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["eq"] = "=", ["ne"] = "<>", ["gt"] = ">", ["gte"] = ">=", ["lt"] = "<", ["lte"] = "<="
    };
    public async Task<Record?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Records.FindAsync([id], cancellationToken);
    }

    public async Task<Record?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Records
            .Include(r => r.FieldValues)
            .Include(r => r.Documents)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<Record?> GetByCodeWithDetailsAsync(string code, CancellationToken cancellationToken = default)
    {
        return await context.Records
            .Include(r => r.FieldValues)
            .Include(r => r.Documents)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Code == code, cancellationToken);
    }

    public async Task AddAsync(Record record, CancellationToken cancellationToken = default)
    {
        await context.Records.AddAsync(record, cancellationToken);
    }

    public Task UpdateAsync(Record record, CancellationToken cancellationToken = default)
    {
        context.Records.Update(record);
        return Task.CompletedTask;
    }

    public async Task<int> GetNextConsecutiveAsync(Guid recordTypeId, CancellationToken cancellationToken = default)
    {
        var counter = await context.RecordCounters
            .FromSqlInterpolated($"SELECT * FROM RecordCounters WITH (UPDLOCK, ROWLOCK) WHERE RecordTypeId = {recordTypeId}")
            .FirstOrDefaultAsync(cancellationToken);

        if (counter is null)
        {
            counter = RecordCounter.Create(recordTypeId);
            int nextNumber = counter.GetNextNumber();
            await context.RecordCounters.AddAsync(counter, cancellationToken);
            return nextNumber;
        }

        return counter.GetNextNumber();
    }

    public async Task<PagedResult<RecordSummaryDto>> GetAllAsync(
        Guid? recordTypeId,
        string? status,
        string? sortBy,
        bool sortDescending,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = from r in context.Records.AsNoTracking()
                    join v in context.RecordTypeVersions.AsNoTracking() on r.RecordTypeVersionId equals v.Id
                    join rt in context.RecordTypes.AsNoTracking() on v.RecordTypeId equals rt.Id
                    select new { Record = r, RecordTypeName = rt.Name, Prefix = rt.Prefix, RecordTypeId = rt.Id };

        if (recordTypeId.HasValue)
            query = query.Where(x => x.RecordTypeId == recordTypeId.Value);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<RecordStatus>(status, true, out var statusEnum))
            query = query.Where(x => x.Record.Status == statusEnum);

        int totalCount = await query.CountAsync(cancellationToken);

        query = sortBy?.ToUpperInvariant() switch
        {
            "TITLE" => sortDescending ? query.OrderByDescending(x => x.Record.Title) : query.OrderBy(x => x.Record.Title),
            "CODE" => sortDescending ? query.OrderByDescending(x => x.Record.Code) : query.OrderBy(x => x.Record.Code),
            "SEQUENCENUMBER" => sortDescending ? query.OrderByDescending(x => x.Record.SequenceNumber) : query.OrderBy(x => x.Record.SequenceNumber),
            _ => sortDescending ? query.OrderByDescending(x => x.Record.CreatedAtUtc) : query.OrderBy(x => x.Record.CreatedAtUtc)
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new RecordSummaryDto(
                x.Record.Id,
                x.Record.Code,
                x.Record.SequenceNumber,
                x.Record.Title,
                x.Record.Status.ToString(),
                x.RecordTypeName,
                x.Prefix,
                x.Record.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<RecordSummaryDto>(items, totalCount, page, pageSize);
    }

    public async Task<PagedResult<RecordSummaryDto>> SearchAsync(
        RecordSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        var query = context.Records
            .Include(r => r.FieldValues)
            .AsNoTracking()
            .AsQueryable();

        if (criteria.RecordTypeId.HasValue)
        {
            var versionIds = await context.RecordTypeVersions
                .Where(v => v.RecordTypeId == criteria.RecordTypeId.Value)
                .Select(v => v.Id)
                .ToListAsync(cancellationToken);
            query = query.Where(r => versionIds.Contains(r.RecordTypeVersionId));
        }

        if (!string.IsNullOrWhiteSpace(criteria.Title))
            query = query.Where(r => r.Title.Contains(criteria.Title));

        if (!string.IsNullOrWhiteSpace(criteria.Code))
            query = query.Where(r => r.Code.Contains(criteria.Code));

        if (!string.IsNullOrWhiteSpace(criteria.Status) && Enum.TryParse<RecordStatus>(criteria.Status, true, out var status))
            query = query.Where(r => r.Status == status);

        if (criteria.DynamicFilters is not null)
        {
            foreach (var filter in criteria.DynamicFilters)
            {
                var fieldDefIds = await context.FieldDefinitions
                    .Where(fd => fd.FieldKey == filter.FieldKey && !fd.IsDeleted)
                    .Select(fd => fd.Id)
                    .ToListAsync(cancellationToken);

                if (fieldDefIds.Count == 0) continue;

                if (filter.TextValue is not null)
                {
                    string textVal = filter.TextValue;
                    query = query.Where(r => r.FieldValues.Any(fv =>
                        fieldDefIds.Contains(fv.FieldDefinitionId) &&
                        fv.TextValue != null && fv.TextValue.Contains(textVal)));
                }
                else if (filter.NumberValue.HasValue)
                {
                    decimal numVal = filter.NumberValue.Value;
                    query = filter.Operator switch
                    {
                        "gt" => query.Where(r => r.FieldValues.Any(fv =>
                            fieldDefIds.Contains(fv.FieldDefinitionId) && fv.NumberValue > numVal)),
                        "lt" => query.Where(r => r.FieldValues.Any(fv =>
                            fieldDefIds.Contains(fv.FieldDefinitionId) && fv.NumberValue < numVal)),
                        "gte" => query.Where(r => r.FieldValues.Any(fv =>
                            fieldDefIds.Contains(fv.FieldDefinitionId) && fv.NumberValue >= numVal)),
                        "lte" => query.Where(r => r.FieldValues.Any(fv =>
                            fieldDefIds.Contains(fv.FieldDefinitionId) && fv.NumberValue <= numVal)),
                        _ => query.Where(r => r.FieldValues.Any(fv =>
                            fieldDefIds.Contains(fv.FieldDefinitionId) && fv.NumberValue == numVal))
                    };
                }
                else if (filter.DateValue.HasValue)
                {
                    DateTime dateVal = filter.DateValue.Value;
                    query = query.Where(r => r.FieldValues.Any(fv =>
                        fieldDefIds.Contains(fv.FieldDefinitionId) && fv.DateValue == dateVal));
                }
                else if (filter.OptionId.HasValue)
                {
                    Guid optId = filter.OptionId.Value;
                    query = query.Where(r => r.FieldValues.Any(fv =>
                        fieldDefIds.Contains(fv.FieldDefinitionId) && fv.OptionId == optId));
                }
            }
        }

        int totalCount = await query.CountAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(criteria.SortByFieldKey))
        {
            var sortFieldIds = await context.FieldDefinitions
                .Where(fd => fd.FieldKey == criteria.SortByFieldKey && !fd.IsDeleted)
                .Select(fd => fd.Id)
                .ToListAsync(cancellationToken);

            query = criteria.SortDescending
                ? query.OrderByDescending(r => r.FieldValues
                    .Where(fv => sortFieldIds.Contains(fv.FieldDefinitionId))
                    .Select(fv => fv.NumberValue ?? 0m)
                    .FirstOrDefault())
                : query.OrderBy(r => r.FieldValues
                    .Where(fv => sortFieldIds.Contains(fv.FieldDefinitionId))
                    .Select(fv => fv.NumberValue ?? 0m)
                    .FirstOrDefault());
        }
        else
        {
            query = criteria.SortBy?.ToUpperInvariant() switch
            {
                "TITLE" => criteria.SortDescending ? query.OrderByDescending(r => r.Title) : query.OrderBy(r => r.Title),
                "CODE" => criteria.SortDescending ? query.OrderByDescending(r => r.Code) : query.OrderBy(r => r.Code),
                "SEQUENCENUMBER" => criteria.SortDescending ? query.OrderByDescending(r => r.SequenceNumber) : query.OrderBy(r => r.SequenceNumber),
                _ => criteria.SortDescending ? query.OrderByDescending(r => r.CreatedAtUtc) : query.OrderBy(r => r.CreatedAtUtc)
            };
        }

        var records = await query
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .Select(r => new RecordSummaryDto(
                r.Id,
                r.Code,
                r.SequenceNumber,
                r.Title,
                r.Status.ToString(),
                string.Empty,
                string.Empty,
                r.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<RecordSummaryDto>(records, totalCount, criteria.Page, criteria.PageSize);
    }

    public async Task<PagedResult<RecordSummaryDto>> AdvancedSearchAsync(
        SearchRecordsQuery query, CancellationToken cancellationToken = default)
    {
        var connection = context.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        var parameters = new List<SqlParameter>();
        var whereClauses = new List<string>();

        whereClauses.Add("rt.Id = @RecordTypeId");
        parameters.Add(new SqlParameter("@RecordTypeId", SqlDbType.UniqueIdentifier) { Value = query.RecordTypeId });

        var referencedFieldKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (query.Filters is not null)
            foreach (var f in query.Filters)
                referencedFieldKeys.Add(f.FieldKey);
        if (query.Sort is not null && !IsStaticSortField(query.Sort.FieldKey))
            referencedFieldKeys.Add(query.Sort.FieldKey);

        var fieldMetadata = referencedFieldKeys.Count > 0
            ? await LoadFieldMetadataAsync(query.RecordTypeId, referencedFieldKeys, cancellationToken)
            : new Dictionary<string, FieldMeta>();

        if (query.Filters is not null)
        {
            for (int i = 0; i < query.Filters.Count; i++)
            {
                var filter = query.Filters[i];
                if (!fieldMetadata.TryGetValue(filter.FieldKey, out var meta))
                {
                    whereClauses.Add("1 = 0");
                    continue;
                }

                string? clause = BuildFilterClause(filter, meta, i, parameters);
                if (clause is not null)
                    whereClauses.Add(clause);
            }
        }

        string whereStr = string.Join(" AND ", whereClauses);

        string sortClause;
        string sortJoin = "";
        bool isDynamicSort = query.Sort is not null && !IsStaticSortField(query.Sort.FieldKey);

        if (isDynamicSort && fieldMetadata.TryGetValue(query.Sort!.FieldKey, out var sortMeta))
        {
            string sortDir = string.Equals(query.Sort.Direction, "desc", StringComparison.OrdinalIgnoreCase) ? "DESC" : "ASC";
            string nullsOrder = string.Equals(query.Sort.Direction, "desc", StringComparison.OrdinalIgnoreCase) ? "1" : "0";
            string sortColumn = GetSortColumn(sortMeta.DataType);

            if (sortMeta.FieldDefinitionIds.Count == 1)
            {
                string sortFdParam = "@SortFieldDefId";
                parameters.Add(new SqlParameter(sortFdParam, SqlDbType.UniqueIdentifier) { Value = sortMeta.FieldDefinitionIds[0] });
                sortJoin = $"LEFT JOIN RecordFieldValues sort_fv ON sort_fv.RecordId = r.Id AND sort_fv.FieldDefinitionId = {sortFdParam}";
            }
            else
            {
                var sortFdParams = new List<string>();
                for (int j = 0; j < sortMeta.FieldDefinitionIds.Count; j++)
                {
                    string p = $"@SortFieldDefId{j}";
                    parameters.Add(new SqlParameter(p, SqlDbType.UniqueIdentifier) { Value = sortMeta.FieldDefinitionIds[j] });
                    sortFdParams.Add(p);
                }
                sortJoin = $"LEFT JOIN RecordFieldValues sort_fv ON sort_fv.RecordId = r.Id AND sort_fv.FieldDefinitionId IN ({string.Join(", ", sortFdParams)})";
            }

            sortClause = $"ORDER BY CASE WHEN sort_fv.{sortColumn} IS NULL THEN {nullsOrder} ELSE {(nullsOrder == "1" ? "0" : "1")} END, sort_fv.{sortColumn} {sortDir}, r.Id ASC";
        }
        else if (query.Sort is not null)
        {
            string sortDir = string.Equals(query.Sort.Direction, "desc", StringComparison.OrdinalIgnoreCase) ? "DESC" : "ASC";
            string staticCol = GetStaticSortColumn(query.Sort.FieldKey);
            sortClause = $"ORDER BY r.{staticCol} {sortDir}, r.Id ASC";
        }
        else
        {
            sortClause = "ORDER BY r.CreatedAtUtc DESC, r.Id ASC";
        }

        const string baseFrom = """
            Records r
            INNER JOIN RecordTypeVersions rtv ON rtv.Id = r.RecordTypeVersionId
            INNER JOIN RecordTypes rt ON rt.Id = rtv.RecordTypeId
            """;

        int offset = (query.Page - 1) * query.PageSize;
        parameters.Add(new SqlParameter("@Offset", SqlDbType.Int) { Value = offset });
        parameters.Add(new SqlParameter("@PageSize", SqlDbType.Int) { Value = query.PageSize });

        string combinedSql = $"""
            SELECT COUNT(*)
            FROM {baseFrom}
            WHERE {whereStr};

            SELECT r.Id AS RecordId, r.Code, r.SequenceNumber, r.Title, r.Status,
                   rt.Name AS RecordTypeName, rt.Prefix, r.CreatedAtUtc
            FROM {baseFrom}
            {sortJoin}
            WHERE {whereStr}
            {sortClause}
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            """;

        await using var command = (SqlCommand)connection.CreateCommand();
        command.CommandText = combinedSql;
        command.CommandTimeout = 30;

        var currentTx = context.Database.CurrentTransaction;
        if (currentTx is not null)
            command.Transaction = (SqlTransaction)currentTx.GetDbTransaction();

        foreach (var p in parameters)
            command.Parameters.Add(p);

        var items = new List<RecordSummaryDto>();
        int totalCount = 0;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (await reader.ReadAsync(cancellationToken))
            totalCount = reader.GetInt32(0);

        await reader.NextResultAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new RecordSummaryDto(
                reader.GetGuid(0),     // RecordId
                reader.GetString(1),   // Code
                reader.GetInt32(2),    // SequenceNumber
                reader.GetString(3),   // Title
                reader.GetString(4),   // Status
                reader.GetString(5),   // RecordTypeName
                reader.GetString(6),   // Prefix
                reader.GetDateTime(7)  // CreatedAtUtc
            ));
        }

        return new PagedResult<RecordSummaryDto>(items, totalCount, query.Page, query.PageSize);
    }

    private static bool IsStaticSortField(string fieldKey) =>
        fieldKey.Equals("title", StringComparison.OrdinalIgnoreCase) ||
        fieldKey.Equals("code", StringComparison.OrdinalIgnoreCase) ||
        fieldKey.Equals("sequenceNumber", StringComparison.OrdinalIgnoreCase) ||
        fieldKey.Equals("createdAtUtc", StringComparison.OrdinalIgnoreCase);

    private static string GetStaticSortColumn(string fieldKey) =>
        fieldKey.ToUpperInvariant() switch
        {
            "TITLE" => "Title",
            "CODE" => "Code",
            "SEQUENCENUMBER" => "SequenceNumber",
            "CREATEDATUTC" => "CreatedAtUtc",
            _ => "CreatedAtUtc"
        };

    private static string GetSortColumn(string dataType) =>
        dataType.ToUpperInvariant() switch
        {
            "NUMBER" => "NumberValue",
            "DATE" => "DateValue",
            "TEXT" or "BOOLEAN" => "TextValue",
            "LIST" => "OptionId",
            _ => "TextValue"
        };

    private static string GetFilterColumn(string dataType) =>
        dataType.ToUpperInvariant() switch
        {
            "NUMBER" => "NumberValue",
            "DATE" => "DateValue",
            "TEXT" or "BOOLEAN" => "TextValue",
            "LIST" => "OptionId",
            _ => "TextValue"
        };

    private static string? BuildFilterClause(SearchFilter filter, FieldMeta meta, int index, List<SqlParameter> parameters)
    {
        string paramPrefix = $"@fv{index}";

        string column = GetFilterColumn(meta.DataType);
        string op = filter.Operator.ToLowerInvariant();

        if (TextOperators.TryGetValue(meta.DataType, out var allowed) && !allowed.Contains(op))
            return null;

        string fdPredicate = BuildFieldDefinitionPredicate(meta, index, parameters);

        if (op == "contains" && meta.DataType.Equals("Text", StringComparison.OrdinalIgnoreCase))
        {
            string valParam = $"{paramPrefix}_val";
            string textVal = ConvertFilterValue<string>(filter.Value) ?? "";
            parameters.Add(new SqlParameter(valParam, SqlDbType.NVarChar, 4000) { Value = textVal });

            return $"""
                EXISTS (SELECT 1 FROM RecordFieldValues fv{index}
                        WHERE fv{index}.RecordId = r.Id
                          AND {fdPredicate.Replace("FD_ALIAS", $"fv{index}")}
                          AND fv{index}.TextValue LIKE '%' + {valParam} + '%')
                """;
        }

        if (op == "between")
        {
            string valFromParam = $"{paramPrefix}_from";
            string valToParam = $"{paramPrefix}_to";

            AddTypedParameter(parameters, valFromParam, meta.DataType, filter.Value);
            AddTypedParameter(parameters, valToParam, meta.DataType, filter.ValueTo);

            return $"""
                EXISTS (SELECT 1 FROM RecordFieldValues fv{index}
                        WHERE fv{index}.RecordId = r.Id
                          AND {fdPredicate.Replace("FD_ALIAS", $"fv{index}")}
                          AND fv{index}.{column} >= {valFromParam} AND fv{index}.{column} <= {valToParam})
                """;
        }

        if (op == "in" && meta.DataType.Equals("List", StringComparison.OrdinalIgnoreCase))
        {
            var values = ParseInValues(filter.Value);
            if (values.Count == 0) return null;

            var resolvedIds = new List<string>();
            if (meta.OptionMap is not null)
            {
                for (int j = 0; j < values.Count; j++)
                {
                    if (meta.OptionMap.TryGetValue(values[j], out var optId))
                    {
                        string inParam = $"{paramPrefix}_in{j}";
                        parameters.Add(new SqlParameter(inParam, SqlDbType.UniqueIdentifier) { Value = optId });
                        resolvedIds.Add(inParam);
                    }
                }
            }
            if (resolvedIds.Count == 0) return "1 = 0"; // No matching options

            return $"""
                EXISTS (SELECT 1 FROM RecordFieldValues fv{index}
                        WHERE fv{index}.RecordId = r.Id
                          AND {fdPredicate.Replace("FD_ALIAS", $"fv{index}")}
                          AND fv{index}.OptionId IN ({string.Join(", ", resolvedIds)}))
                """;
        }

        if (!SqlOperatorMap.TryGetValue(op, out string? sqlOp))
            return null;

        string standardValParam = $"{paramPrefix}_val";

        if (meta.DataType.Equals("List", StringComparison.OrdinalIgnoreCase))
        {
            string optionVal = ConvertFilterValue<string>(filter.Value) ?? "";
            if (meta.OptionMap is not null && meta.OptionMap.TryGetValue(optionVal, out var resolvedOptionId))
            {
                parameters.Add(new SqlParameter(standardValParam, SqlDbType.UniqueIdentifier) { Value = resolvedOptionId });
                return $"""
                    EXISTS (SELECT 1 FROM RecordFieldValues fv{index}
                            WHERE fv{index}.RecordId = r.Id
                              AND {fdPredicate.Replace("FD_ALIAS", $"fv{index}")}
                              AND fv{index}.OptionId {sqlOp} {standardValParam})
                    """;
            }
            return op == "eq" ? "1 = 0" : null;
        }

        AddTypedParameter(parameters, standardValParam, meta.DataType, filter.Value);

        return $"""
            EXISTS (SELECT 1 FROM RecordFieldValues fv{index}
                    WHERE fv{index}.RecordId = r.Id
                      AND {fdPredicate.Replace("FD_ALIAS", $"fv{index}")}
                      AND fv{index}.{column} {sqlOp} {standardValParam})
            """;
    }

    private static string BuildFieldDefinitionPredicate(FieldMeta meta, int index, List<SqlParameter> parameters)
    {
        if (meta.FieldDefinitionIds.Count == 1)
        {
            string param = $"@fdid{index}";
            parameters.Add(new SqlParameter(param, SqlDbType.UniqueIdentifier) { Value = meta.FieldDefinitionIds[0] });
            return $"FD_ALIAS.FieldDefinitionId = {param}";
        }

        var fdParams = new List<string>();
        for (int j = 0; j < meta.FieldDefinitionIds.Count; j++)
        {
            string param = $"@fdid{index}_{j}";
            parameters.Add(new SqlParameter(param, SqlDbType.UniqueIdentifier) { Value = meta.FieldDefinitionIds[j] });
            fdParams.Add(param);
        }
        return $"FD_ALIAS.FieldDefinitionId IN ({string.Join(", ", fdParams)})";
    }

    private static void AddTypedParameter(List<SqlParameter> parameters, string name, string dataType, object? value)
    {
        switch (dataType.ToUpperInvariant())
        {
            case "NUMBER":
                decimal numVal = ConvertToDecimal(value);
                parameters.Add(new SqlParameter(name, SqlDbType.Decimal) { Value = numVal, Precision = 18, Scale = 6 });
                break;
            case "DATE":
                DateTime dateVal = ConvertToDateTime(value);
                parameters.Add(new SqlParameter(name, SqlDbType.Date) { Value = dateVal });
                break;
            case "BOOLEAN":
                string boolStr = ConvertFilterValue<string>(value) ?? "false";
                parameters.Add(new SqlParameter(name, SqlDbType.NVarChar, 4000) { Value = boolStr });
                break;
            default:
                string textVal = ConvertFilterValue<string>(value) ?? "";
                parameters.Add(new SqlParameter(name, SqlDbType.NVarChar, 4000) { Value = textVal });
                break;
        }
    }

    private static decimal ConvertToDecimal(object? value)
    {
        if (value is decimal d) return d;
        if (value is JsonElement je)
        {
            if (je.ValueKind == JsonValueKind.Number) return je.GetDecimal();
            if (je.ValueKind == JsonValueKind.String && decimal.TryParse(je.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                return parsed;
        }
        if (value is double dbl) return (decimal)dbl;
        if (value is int i) return i;
        if (value is long l) return l;
        if (value is string s && decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var pd))
            return pd;
        return 0m;
    }

    private static DateTime ConvertToDateTime(object? value)
    {
        if (value is DateTime dt) return dt;
        if (value is JsonElement je && je.ValueKind == JsonValueKind.String)
        {
            if (DateTime.TryParse(je.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                return parsed;
        }
        if (value is string s && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var pd))
            return pd;
        return DateTime.MinValue;
    }

    private static T? ConvertFilterValue<T>(object? value)
    {
        if (value is T t) return t;
        if (value is JsonElement je)
        {
            if (typeof(T) == typeof(string)) return (T)(object)(je.GetString() ?? "");
            if (typeof(T) == typeof(decimal) && je.TryGetDecimal(out var d)) return (T)(object)d;
        }
        if (value is not null) return (T)Convert.ChangeType(value, typeof(T), CultureInfo.InvariantCulture);
        return default;
    }

    private static List<string> ParseInValues(object? value)
    {
        if (value is JsonElement je && je.ValueKind == JsonValueKind.Array)
        {
            return je.EnumerateArray()
                .Select(e => e.GetString() ?? "")
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList();
        }
        if (value is IEnumerable<string> strings) return strings.ToList();
        if (value is string s) return [s];
        return [];
    }

    private sealed record FieldMeta(string DataType, List<Guid> FieldDefinitionIds, Dictionary<string, Guid>? OptionMap = null);

    private async Task<Dictionary<string, FieldMeta>> LoadFieldMetadataAsync(
        Guid recordTypeId, HashSet<string> fieldKeys, CancellationToken ct)
    {
        var versionIds = await context.RecordTypeVersions
            .Where(v => v.RecordTypeId == recordTypeId)
            .Select(v => v.Id)
            .ToListAsync(ct);

        var fields = await context.FieldDefinitions
            .Where(fd => versionIds.Contains(fd.RecordTypeVersionId)
                      && fieldKeys.Contains(fd.FieldKey)
                      && !fd.IsDeleted)
            .Select(fd => new { fd.FieldKey, fd.DataType, fd.Id })
            .ToListAsync(ct);

        var result = new Dictionary<string, FieldMeta>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in fields.GroupBy(f => f.FieldKey, StringComparer.OrdinalIgnoreCase))
        {
            var dataType = group.First().DataType.ToString();
            var ids = group.Select(f => f.Id).ToList();
            result[group.Key] = new FieldMeta(dataType, ids);
        }

        var listFieldIds = result
            .Where(kv => kv.Value.DataType.Equals("List", StringComparison.OrdinalIgnoreCase))
            .SelectMany(kv => kv.Value.FieldDefinitionIds)
            .Distinct()
            .ToList();

        if (listFieldIds.Count > 0)
        {
            var options = await context.FieldOptions
                .Where(fo => listFieldIds.Contains(fo.FieldDefinitionId))
                .Select(fo => new { fo.FieldDefinitionId, fo.Value, fo.Id })
                .ToListAsync(ct);

            foreach (var kv in result.Where(kv => kv.Value.DataType.Equals("List", StringComparison.OrdinalIgnoreCase)))
            {
                var optionMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
                foreach (var opt in options.Where(o => kv.Value.FieldDefinitionIds.Contains(o.FieldDefinitionId)))
                {
                    optionMap.TryAdd(opt.Value, opt.Id);
                }
                result[kv.Key] = kv.Value with { OptionMap = optionMap };
            }
        }

        return result;
    }
}
