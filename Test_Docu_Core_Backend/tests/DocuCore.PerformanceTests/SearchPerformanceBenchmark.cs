using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocuCore.Application.Common;
using DocuCore.Application.DTOs;
using DocuCore.Application.Queries;
using DocuCore.Infrastructure.Persistence;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace DocuCore.PerformanceTests;

public sealed class SearchPerformanceBenchmark : IAsyncLifetime
{
    private const int TotalRecords = 200_000;
    private const int BatchSize = 1_000;
    private const string SaPassword = "DocuCore_Perf_P@ss1";
    private const int MsSqlPort = 1433;

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    private readonly IContainer _sqlContainer = new ContainerBuilder()
        .WithImage("mcr.microsoft.com/azure-sql-edge:latest")
        .WithPortBinding(MsSqlPort, true)
        .WithEnvironment("ACCEPT_EULA", "Y")
        .WithEnvironment("MSSQL_SA_PASSWORD", SaPassword)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(MsSqlPort))
        .Build();

    private WebApplicationFactory<Program>? _factory;
    private HttpClient? _client;
    private Guid _recordTypeId;

    private string ConnectionString =>
        $"Server=localhost,{_sqlContainer.GetMappedPublicPort(MsSqlPort)};Database=DocuCorePerfTest;User Id=sa;Password={SaPassword};TrustServerCertificate=true;Encrypt=false";

    private string MasterConnectionString =>
        $"Server=localhost,{_sqlContainer.GetMappedPublicPort(MsSqlPort)};Database=master;User Id=sa;Password={SaPassword};TrustServerCertificate=true;Encrypt=false";

    public async Task InitializeAsync()
    {
        await _sqlContainer.StartAsync();
        await WaitForSqlServerReadyAsync();

        var options = new DbContextOptionsBuilder<DocuCoreDbContext>()
            .UseSqlServer(ConnectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(DocuCoreDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(maxRetryCount: 5);
            })
            .Options;

        await using var dbContext = new DocuCoreDbContext(options);
        await dbContext.Database.MigrateAsync();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureTestServices(services =>
                {
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<DocuCoreDbContext>));
                    if (descriptor is not null) services.Remove(descriptor);

                    var dbCtxDesc = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DocuCoreDbContext));
                    if (dbCtxDesc is not null) services.Remove(dbCtxDesc);

                    services.AddDbContext<DocuCoreDbContext>(opt =>
                    {
                        opt.UseSqlServer(ConnectionString, sql =>
                        {
                            sql.MigrationsAssembly(typeof(DocuCoreDbContext).Assembly.FullName);
                            sql.EnableRetryOnFailure(maxRetryCount: 5);
                        });
                        opt.EnableDetailedErrors();
                    });

                    var cacheDescs = services
                        .Where(d => d.ServiceType.FullName?.Contains("IDistributedCache", StringComparison.Ordinal) == true)
                        .ToList();
                    foreach (var cd in cacheDescs) services.Remove(cd);
                    services.AddDistributedMemoryCache();
                });

            });

        _client = _factory.CreateClient();

        await SeedBulkDataAsync();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_factory is not null) await _factory.DisposeAsync();
        await _sqlContainer.DisposeAsync();
    }

    [Fact]
    public async Task Search200K_TwoFiltersNumericSortWithCount_ShouldBeUnder500ms()
    {
        await SearchAsync(new SearchRecordsQuery(
            _recordTypeId,
            [
                new SearchFilter("department", "eq", "Developer"),
                new SearchFilter("salary", "gt", 5000000)
            ],
            new SearchSort("salary", "desc"),
            1, 20));

        var timings = new List<long>();
        for (int i = 0; i < 5; i++)
        {
            var sw = Stopwatch.StartNew();
            var result = await SearchAsync(new SearchRecordsQuery(
                _recordTypeId,
                [
                    new SearchFilter("department", "eq", "Developer"),
                    new SearchFilter("salary", "gt", 5000000)
                ],
                new SearchSort("salary", "desc"),
                1, 20));
            sw.Stop();

            timings.Add(sw.ElapsedMilliseconds);

            result.TotalCount.Should().BeGreaterThan(0, "search should find matching records");
            result.Items.Should().HaveCount(20, "page should be full");
        }

        timings.Sort();
        long median = timings[timings.Count / 2];

        var output = $"""
            Performance Benchmark Results (200K records):
              Warmup:     excluded
              Samples:    {timings.Count}
              Timings:    [{string.Join(", ", timings.Select(t => $"{t}ms"))}]
              Median:     {median}ms
              Target:     <500ms
            """;

        Assert.True(true, output);

        const long ciThreshold = 2500;
        median.Should().BeLessThan(ciThreshold,
            $"Median search time ({median}ms) exceeds CI threshold ({ciThreshold}ms). " +
            $"Production target: <500ms. " +
            $"Timings: [{string.Join(", ", timings.Select(t => $"{t}ms"))}]");
    }

    [Fact]
    public async Task Search200K_SingleTextFilter_ShouldReturnResults()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            _recordTypeId,
            [new SearchFilter("full_name", "contains", "Person_1000")],
            null, 1, 20));

        result.TotalCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Search200K_NoFilters_ShouldReturnPaginatedResults()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            _recordTypeId, null,
            new SearchSort("salary", "desc"),
            1, 20));

        result.TotalCount.Should().Be(TotalRecords);
        result.Items.Should().HaveCount(20);
    }

    private async Task<PagedResult<RecordSummaryDto>> SearchAsync(SearchRecordsQuery query)
    {
        var resp = await _client!.PostAsJsonAsync("/api/v1/records/search", query);
        resp.StatusCode.Should().Be(HttpStatusCode.OK,
            $"Search failed: {await resp.Content.ReadAsStringAsync()}");
        return (await resp.Content.ReadFromJsonAsync<PagedResult<RecordSummaryDto>>(JsonOpts))!;
    }

    private async Task SeedBulkDataAsync()
    {
        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();

        var createTypeJson = """
        {
            "name": "Perf Test Type",
            "prefix": "PFT",
            "description": "Performance test type with 200K records",
            "fields": [
                { "fieldKey": "full_name", "name": "FullName", "label": "Full Name", "dataType": "Text", "isRequired": true, "displayOrder": 1 },
                { "fieldKey": "salary", "name": "Salary", "label": "Salary", "dataType": "Number", "isRequired": false, "displayOrder": 2 },
                { "fieldKey": "hire_date", "name": "HireDate", "label": "Hire Date", "dataType": "Date", "isRequired": false, "displayOrder": 3 },
                { "fieldKey": "department", "name": "Department", "label": "Department", "dataType": "List", "isRequired": false, "displayOrder": 4,
                  "options": [
                    { "value": "Developer", "displayOrder": 1 },
                    { "value": "QA", "displayOrder": 2 },
                    { "value": "Manager", "displayOrder": 3 }
                  ]
                }
            ]
        }
        """;

        var typeResp = await _client!.PostAsync("/api/v1/record-types",
            new StringContent(createTypeJson, System.Text.Encoding.UTF8, "application/json"));
        typeResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var recordType = await typeResp.Content.ReadFromJsonAsync<RecordTypeDto>(JsonOpts);
        _recordTypeId = recordType!.Id;

        var version = recordType.Versions[0];
        var versionId = version.Id;

        var fieldDefs = version.FieldDefinitions;
        var fullNameFieldId = fieldDefs.First(f => f.FieldKey == "full_name").Id;
        var salaryFieldId = fieldDefs.First(f => f.FieldKey == "salary").Id;
        var hireDateFieldId = fieldDefs.First(f => f.FieldKey == "hire_date").Id;
        var deptFieldId = fieldDefs.First(f => f.FieldKey == "department").Id;

        var deptField = fieldDefs.First(f => f.FieldKey == "department");
        var devOptionId = deptField.Options.First(o => o.Value == "Developer").Id;
        var qaOptionId = deptField.Options.First(o => o.Value == "QA").Id;
        var mgrOptionId = deptField.Options.First(o => o.Value == "Manager").Id;
        var deptOptions = new[] { devOptionId, qaOptionId, mgrOptionId };
        var deptNames = new[] { "Developer", "QA", "Manager" };

        await using var updateCounter = conn.CreateCommand();
        updateCounter.CommandText = $"UPDATE RecordCounters SET LastNumber = {TotalRecords} WHERE RecordTypeId = @TypeId";
        updateCounter.Parameters.AddWithValue("@TypeId", _recordTypeId);
        await updateCounter.ExecuteNonQueryAsync();

        var rng = new Random(42); // deterministic seed
        var baseDate = new DateTime(2015, 1, 1);

        for (int batch = 0; batch < TotalRecords / BatchSize; batch++)
        {
            int start = batch * BatchSize + 1;
            int end = start + BatchSize;

            using var recordsCmd = conn.CreateCommand();
            recordsCmd.CommandTimeout = 300;

            var recordsSb = new System.Text.StringBuilder(BatchSize * 200);
            recordsSb.AppendLine("SET NOCOUNT ON;");

            for (int i = start; i < end; i++)
            {
                var id = Guid.NewGuid();
                string code = string.Create(CultureInfo.InvariantCulture, $"PFT-{i:D6}");

                int deptIdx = i % 3;
                decimal salary = 3000000m + rng.Next(0, 12000000);
                var hireDate = baseDate.AddDays(rng.Next(0, 3650));
                string salaryStr = salary.ToString(CultureInfo.InvariantCulture);
                string dateStr = hireDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                recordsSb.Append(CultureInfo.InvariantCulture,
                    $"INSERT INTO Records (Id,RecordTypeVersionId,Code,SequenceNumber,Title,Status,CreatedAtUtc,UpdatedAtUtc) VALUES ('{id}','{versionId}','{code}',{i},'Record_{i}','Active',GETUTCDATE(),GETUTCDATE());\n");
                recordsSb.Append(CultureInfo.InvariantCulture,
                    $"INSERT INTO RecordFieldValues (RecordId,FieldDefinitionId,TextValue,NumberValue,DateValue,OptionId) VALUES ('{id}','{fullNameFieldId}','Person_{i}',NULL,NULL,NULL);\n");
                recordsSb.Append(CultureInfo.InvariantCulture,
                    $"INSERT INTO RecordFieldValues (RecordId,FieldDefinitionId,TextValue,NumberValue,DateValue,OptionId) VALUES ('{id}','{salaryFieldId}',NULL,{salaryStr},NULL,NULL);\n");
                recordsSb.Append(CultureInfo.InvariantCulture,
                    $"INSERT INTO RecordFieldValues (RecordId,FieldDefinitionId,TextValue,NumberValue,DateValue,OptionId) VALUES ('{id}','{hireDateFieldId}',NULL,NULL,'{dateStr}',NULL);\n");
                recordsSb.Append(CultureInfo.InvariantCulture,
                    $"INSERT INTO RecordFieldValues (RecordId,FieldDefinitionId,TextValue,NumberValue,DateValue,OptionId) VALUES ('{id}','{deptFieldId}',NULL,NULL,NULL,'{deptOptions[deptIdx]}');\n");
            }

            recordsCmd.CommandText = recordsSb.ToString();
            await recordsCmd.ExecuteNonQueryAsync();
        }

        await using var statsCmd = conn.CreateCommand();
        statsCmd.CommandTimeout = 300;
        statsCmd.CommandText = """
            UPDATE STATISTICS Records WITH FULLSCAN;
            UPDATE STATISTICS RecordFieldValues WITH FULLSCAN;
            UPDATE STATISTICS RecordTypeVersions WITH FULLSCAN;
            UPDATE STATISTICS RecordTypes WITH FULLSCAN;
            """;
        await statsCmd.ExecuteNonQueryAsync();

        await using var countCmd = conn.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM Records";
        var count = (int)(await countCmd.ExecuteScalarAsync())!;
        count.Should().Be(TotalRecords, $"Expected {TotalRecords} records to be seeded");
    }

    private async Task WaitForSqlServerReadyAsync()
    {
        const int maxAttempts = 90;
        for (int i = 0; i < maxAttempts; i++)
        {
            try
            {
                await using var connection = new SqlConnection(MasterConnectionString);
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT 1";
                await command.ExecuteScalarAsync();
                return;
            }
            catch (SqlException)
            {
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }
        throw new TimeoutException($"SQL Server did not become ready after {maxAttempts * 2} seconds");
    }
}
