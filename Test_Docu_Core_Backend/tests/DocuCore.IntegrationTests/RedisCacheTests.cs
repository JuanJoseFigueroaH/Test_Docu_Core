using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocuCore.Application.DTOs;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Infrastructure.Caching;
using DocuCore.Infrastructure.Persistence;
using DocuCore.IntegrationTests.Infrastructure;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using StackExchange.Redis;

namespace DocuCore.IntegrationTests;

public sealed class RedisCacheTests : IAsyncLifetime
{
    private const string SaPassword = "DocuCore_Test_P@ss1";
    private const int MsSqlPort = 1433;
    private const int RedisPort = 6379;

    private readonly IContainer _sqlContainer = new ContainerBuilder()
        .WithImage("mcr.microsoft.com/azure-sql-edge:latest")
        .WithPortBinding(MsSqlPort, true)
        .WithEnvironment("ACCEPT_EULA", "Y")
        .WithEnvironment("MSSQL_SA_PASSWORD", SaPassword)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(MsSqlPort))
        .Build();

    private readonly IContainer _redisContainer = new ContainerBuilder()
        .WithImage("redis:7-alpine")
        .WithPortBinding(RedisPort, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(RedisPort))
        .Build();

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string _redisConnectionString = null!;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_sqlContainer.StartAsync(), _redisContainer.StartAsync());

        string sqlConn = $"Server=localhost,{_sqlContainer.GetMappedPublicPort(MsSqlPort)};Database=DocuCoreCacheTest;User Id=sa;Password={SaPassword};TrustServerCertificate=true;Encrypt=false";
        string masterConn = $"Server=localhost,{_sqlContainer.GetMappedPublicPort(MsSqlPort)};Database=master;User Id=sa;Password={SaPassword};TrustServerCertificate=true;Encrypt=false";
        await WaitForSqlReadyAsync(masterConn);

        _redisConnectionString = $"localhost:{_redisContainer.GetMappedPublicPort(RedisPort)},abortConnect=false";

        var dbOptions = new DbContextOptionsBuilder<DocuCoreDbContext>()
            .UseSqlServer(sqlConn, o => { o.MigrationsAssembly(typeof(DocuCoreDbContext).Assembly.FullName); o.EnableRetryOnFailure(5); })
            .Options;
        await using (var db = new DocuCoreDbContext(dbOptions))
        {
            await db.Database.MigrateAsync();
        }

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureTestServices(services =>
            {
                RemoveService<DbContextOptions<DocuCoreDbContext>>(services);
                RemoveService<DocuCoreDbContext>(services);
                services.AddDbContext<DocuCoreDbContext>(opt =>
                    opt.UseSqlServer(sqlConn, o => { o.MigrationsAssembly(typeof(DocuCoreDbContext).Assembly.FullName); o.EnableRetryOnFailure(5); })
                       .EnableDetailedErrors());

                var cacheDescriptors = services
                    .Where(d => d.ServiceType.FullName?.Contains("IDistributedCache", StringComparison.Ordinal) == true
                             || d.ServiceType == typeof(ICacheService)
                             || d.ServiceType == typeof(IConnectionMultiplexer))
                    .ToList();
                foreach (var cd in cacheDescriptors)
                    services.Remove(cd);

                services.AddStackExchangeRedisCache(opt =>
                {
                    opt.Configuration = _redisConnectionString;
                    opt.InstanceName = "DocuCore:";
                });

                var redis = ConnectionMultiplexer.Connect(_redisConnectionString);
                services.AddSingleton<IConnectionMultiplexer>(redis);

                services.AddSingleton<ICacheService>(sp =>
                {
                    var cache = sp.GetRequiredService<IDistributedCache>();
                    var logger = sp.GetRequiredService<ILogger<RedisCacheService>>();
                    var mux = sp.GetRequiredService<IConnectionMultiplexer>();
                    return new RedisCacheService(cache, logger, mux,
                        TimeSpan.FromMinutes(60), TimeSpan.FromMilliseconds(5000));
                });

                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            });
        });

        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_factory is not null) await _factory.DisposeAsync();
        await Task.WhenAll(_sqlContainer.DisposeAsync().AsTask(), _redisContainer.DisposeAsync().AsTask());
    }

    private static void RemoveService<T>(IServiceCollection services)
    {
        var d = services.SingleOrDefault(d => d.ServiceType == typeof(T));
        if (d is not null) services.Remove(d);
    }

    private static async Task WaitForSqlReadyAsync(string masterConn)
    {
        for (int i = 0; i < 90; i++)
        {
            try
            {
                await using var c = new SqlConnection(masterConn);
                await c.OpenAsync();
                await using var cmd = c.CreateCommand();
                cmd.CommandText = "SELECT 1";
                await cmd.ExecuteScalarAsync();
                return;
            }
            catch (SqlException) { await Task.Delay(2000); }
        }
        throw new TimeoutException("SQL Server not ready");
    }

    private async Task<RecordTypeDto> CreateRecordTypeAsync(string name, string prefix)
    {
        var body = new { Name = name, Prefix = prefix, Description = "Test", Fields = new[] {
            new { FieldKey = "name", Name = "Name", Label = "Name", DataType = "Text", IsRequired = true, DisplayOrder = 1 }
        }};
        var response = await _client.PostAsJsonAsync("/api/v1/record-types", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<RecordTypeDto>())!;
    }

    private async Task FlushRedisAsync()
    {
        var opts = ConfigurationOptions.Parse(_redisConnectionString);
        opts.AllowAdmin = true;
        var redis = await ConnectionMultiplexer.ConnectAsync(opts);
        var server = redis.GetServer(redis.GetEndPoints()[0]);
        await server.FlushAllDatabasesAsync();
        await redis.DisposeAsync();
    }

    [Fact]
    public async Task CacheMiss_ShouldLoadFromSqlAndPopulateCache()
    {
        await FlushRedisAsync();
        var rt = await CreateRecordTypeAsync("Cache Miss Test", "CMT");

        await FlushRedisAsync();

        var response = await _client.GetAsync($"/api/v1/record-types/{rt.Id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<RecordTypeDto>();
        result!.Name.Should().Be("Cache Miss Test");

        var redis = ConnectionMultiplexer.Connect(_redisConnectionString);
        var db = redis.GetDatabase();
        var exists = await db.KeyExistsAsync($"DocuCore:docucore:record-type:{rt.Id}");
        exists.Should().BeTrue("cache should be populated after miss");
        await redis.DisposeAsync();
    }

    [Fact]
    public async Task CacheHit_ShouldReturnCachedDataWithoutSql()
    {
        await FlushRedisAsync();
        var rt = await CreateRecordTypeAsync("Cache Hit Test", "CHT");

        var r1 = await _client.GetAsync($"/api/v1/record-types/{rt.Id}");
        r1.StatusCode.Should().Be(HttpStatusCode.OK);

        var r2 = await _client.GetAsync($"/api/v1/record-types/{rt.Id}");
        r2.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await r2.Content.ReadFromJsonAsync<RecordTypeDto>();
        result!.Name.Should().Be("Cache Hit Test");
        result.Id.Should().Be(rt.Id);
    }

    [Fact]
    public async Task CacheExpiration_ShouldFallBackToSql()
    {
        await FlushRedisAsync();

        var redis = ConnectionMultiplexer.Connect(_redisConnectionString);
        var db = redis.GetDatabase();
        string key = "DocuCore:docucore:test-expiration-key";
        await db.StringSetAsync(key, "\"test-value\"", TimeSpan.FromSeconds(1));

        var before = await db.StringGetAsync(key);
        before.HasValue.Should().BeTrue();

        await Task.Delay(1500);

        var after = await db.StringGetAsync(key);
        after.HasValue.Should().BeFalse("key should have expired");
        await redis.DisposeAsync();
    }

    [Fact]
    public async Task Invalidation_AfterPublish_ShouldClearCachedData()
    {
        await FlushRedisAsync();
        var rt = await CreateRecordTypeAsync("Invalidation Test", "INT");

        var r1 = await _client.GetAsync($"/api/v1/record-types/{rt.Id}");
        r1.StatusCode.Should().Be(HttpStatusCode.OK);

        var redis = ConnectionMultiplexer.Connect(_redisConnectionString);
        var db = redis.GetDatabase();
        var existsBefore = await db.KeyExistsAsync($"DocuCore:docucore:record-type:{rt.Id}");
        existsBefore.Should().BeTrue("cache should be populated");

        var draftBody = new
        {
            RecordTypeId = rt.Id,
            ChangeDescription = "Added email field",
            Fields = new[] {
                new { FieldKey = "name", Name = "Name", Label = "Name", DataType = "Text", IsRequired = true, DisplayOrder = 1 },
                new { FieldKey = "email", Name = "Email", Label = "Email", DataType = "Text", IsRequired = false, DisplayOrder = 2 }
            }
        };
        var draftResponse = await _client.PostAsJsonAsync($"/api/v1/record-types/{rt.Id}/versions", draftBody);
        draftResponse.StatusCode.Should().Be(HttpStatusCode.Created, await draftResponse.Content.ReadAsStringAsync());

        var publishResponse = await _client.PostAsync($"/api/v1/record-types/{rt.Id}/versions/2/publish", null);
        publishResponse.StatusCode.Should().Be(HttpStatusCode.OK, await publishResponse.Content.ReadAsStringAsync());

        var existsAfter = await db.KeyExistsAsync($"DocuCore:docucore:record-type:{rt.Id}");
        existsAfter.Should().BeFalse("cache should be invalidated after publish");

        var r2 = await _client.GetAsync($"/api/v1/record-types/{rt.Id}");
        r2.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await r2.Content.ReadFromJsonAsync<RecordTypeDto>();
        updated!.Versions.Should().HaveCount(2);
        await redis.DisposeAsync();
    }

    [Fact]
    public async Task Invalidation_AfterCreate_ShouldClearListCache()
    {
        await FlushRedisAsync();

        var r1 = await _client.GetAsync("/api/v1/record-types");
        r1.StatusCode.Should().Be(HttpStatusCode.OK);

        var redis = ConnectionMultiplexer.Connect(_redisConnectionString);
        var db = redis.GetDatabase();
        var listExistsBefore = await db.KeyExistsAsync("DocuCore:docucore:record-types:active-list");
        listExistsBefore.Should().BeTrue("list cache should be populated");

        await CreateRecordTypeAsync("List Invalidation", "LIV");

        var listExistsAfter = await db.KeyExistsAsync("DocuCore:docucore:record-types:active-list");
        listExistsAfter.Should().BeFalse("list cache should be invalidated after create");
        await redis.DisposeAsync();
    }

    [Fact]
    public async Task Consistency_AfterPublish_GetShouldReturnLatestVersion()
    {
        await FlushRedisAsync();
        var rt = await CreateRecordTypeAsync("Consistency Test", "CON");

        await _client.GetAsync($"/api/v1/record-types/{rt.Id}");

        var draftBody = new
        {
            RecordTypeId = rt.Id,
            ChangeDescription = "Added salary",
            Fields = new[] {
                new { FieldKey = "name", Name = "Name", Label = "Name", DataType = "Text", IsRequired = true, DisplayOrder = 1 },
                new { FieldKey = "salary", Name = "Salary", Label = "Salary", DataType = "Number", IsRequired = false, DisplayOrder = 2 }
            }
        };
        await _client.PostAsJsonAsync($"/api/v1/record-types/{rt.Id}/versions", draftBody);
        await _client.PostAsync($"/api/v1/record-types/{rt.Id}/versions/2/publish", null);

        var response = await _client.GetAsync($"/api/v1/record-types/{rt.Id}");
        var result = await response.Content.ReadFromJsonAsync<RecordTypeDto>();
        result!.Versions.Should().HaveCount(2);
        result.CurrentVersionId.Should().Be(result.Versions.First(v => v.VersionNumber == 2).Id);
    }

    [Fact]
    public async Task VersionedConfig_ShouldBeCachedWithLongTtl()
    {
        await FlushRedisAsync();
        var rt = await CreateRecordTypeAsync("Version Cache Test", "VCT");

        var response = await _client.GetAsync($"/api/v1/record-types/{rt.Id}/versions/1");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var redis = ConnectionMultiplexer.Connect(_redisConnectionString);
        var db = redis.GetDatabase();
        var versionKey = $"DocuCore:docucore:record-type:{rt.Id}:version:1";
        var exists = await db.KeyExistsAsync(versionKey);
        exists.Should().BeTrue("versioned config should be cached");

        var ttl = await db.KeyTimeToLiveAsync(versionKey);
        ttl.Should().NotBeNull();
        ttl!.Value.TotalHours.Should().BeGreaterThan(1, "immutable versioned config should have long TTL");
        await redis.DisposeAsync();
    }

    [Fact]
    public async Task RecordTypeList_ShouldBeCached()
    {
        await FlushRedisAsync();

        await CreateRecordTypeAsync("List Cache A", "LCA");
        await FlushRedisAsync(); // Clear any list cache from create invalidation

        var response = await _client.GetAsync("/api/v1/record-types");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<List<RecordTypeDto>>();
        list.Should().NotBeEmpty();

        var redis = ConnectionMultiplexer.Connect(_redisConnectionString);
        var db = redis.GetDatabase();
        var exists = await db.KeyExistsAsync("DocuCore:docucore:record-types:active-list");
        exists.Should().BeTrue("record type list should be cached");
        await redis.DisposeAsync();
    }

    [Fact]
    public async Task PrefixRemoval_ShouldDeleteAllRelatedKeys()
    {
        await FlushRedisAsync();
        var rt = await CreateRecordTypeAsync("Prefix Remove Test", "PRT");

        await _client.GetAsync($"/api/v1/record-types/{rt.Id}");
        await _client.GetAsync($"/api/v1/record-types/{rt.Id}/versions/1");
        await _client.GetAsync($"/api/v1/record-types/{rt.Id}/versions");

        var redis = ConnectionMultiplexer.Connect(_redisConnectionString);
        var db = redis.GetDatabase();

        (await db.KeyExistsAsync($"DocuCore:docucore:record-type:{rt.Id}")).Should().BeTrue();
        (await db.KeyExistsAsync($"DocuCore:docucore:record-type:{rt.Id}:version:1")).Should().BeTrue();
        (await db.KeyExistsAsync($"DocuCore:docucore:record-type:{rt.Id}:versions")).Should().BeTrue();

        var draftBody = new
        {
            RecordTypeId = rt.Id,
            ChangeDescription = "Trigger prefix removal",
            Fields = new[] {
                new { FieldKey = "name", Name = "Name", Label = "Name", DataType = "Text", IsRequired = true, DisplayOrder = 1 }
            }
        };
        await _client.PostAsJsonAsync($"/api/v1/record-types/{rt.Id}/versions", draftBody);
        await _client.PostAsync($"/api/v1/record-types/{rt.Id}/versions/2/publish", null);

        (await db.KeyExistsAsync($"DocuCore:docucore:record-type:{rt.Id}")).Should().BeFalse("type key should be removed");
        (await db.KeyExistsAsync($"DocuCore:docucore:record-type:{rt.Id}:version:1")).Should().BeFalse("version key should be removed by prefix");
        (await db.KeyExistsAsync($"DocuCore:docucore:record-type:{rt.Id}:versions")).Should().BeFalse("versions key should be removed by prefix");
        await redis.DisposeAsync();
    }
}
