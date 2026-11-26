using DocuCore.Infrastructure.Persistence;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace DocuCore.IntegrationTests.Infrastructure;

public sealed class DocuCoreWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string SaPassword = "DocuCore_Test_P@ss1";
    private const int MsSqlPort = 1433;

    private readonly IContainer _sqlContainer = new ContainerBuilder()
        .WithImage("mcr.microsoft.com/azure-sql-edge:latest")
        .WithPortBinding(MsSqlPort, true)
        .WithEnvironment("ACCEPT_EULA", "Y")
        .WithEnvironment("MSSQL_SA_PASSWORD", SaPassword)
        .WithWaitStrategy(Wait.ForUnixContainer()
            .UntilPortIsAvailable(MsSqlPort))
        .Build();

    private string MasterConnectionString =>
        $"Server=localhost,{_sqlContainer.GetMappedPublicPort(MsSqlPort)};Database=master;User Id=sa;Password={SaPassword};TrustServerCertificate=true;Encrypt=false";

    public string ConnectionString =>
        $"Server=localhost,{_sqlContainer.GetMappedPublicPort(MsSqlPort)};Database=DocuCoreTest;User Id=sa;Password={SaPassword};TrustServerCertificate=true;Encrypt=false";

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.UseSerilog((_, loggerConfig) =>
        {
            loggerConfig.MinimumLevel.Warning()
                .WriteTo.Console(formatProvider: System.Globalization.CultureInfo.InvariantCulture);
        });

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<DocuCoreDbContext>));
            if (descriptor is not null)
                services.Remove(descriptor);

            var dbContextDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DocuCoreDbContext));
            if (dbContextDescriptor is not null)
                services.Remove(dbContextDescriptor);

            services.AddDbContext<DocuCoreDbContext>(options =>
            {
                options.UseSqlServer(ConnectionString, sqlOptions =>
                {
                    sqlOptions.MigrationsAssembly(typeof(DocuCoreDbContext).Assembly.FullName);
                    sqlOptions.EnableRetryOnFailure(maxRetryCount: 5);
                });
                options.EnableDetailedErrors();
            });

            var cacheDescriptors = services
                .Where(d => d.ServiceType.FullName?.Contains("IDistributedCache", StringComparison.Ordinal) == true)
                .ToList();
            foreach (var cd in cacheDescriptors)
                services.Remove(cd);
            services.AddDistributedMemoryCache();

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }

    public async Task InitializeAsync()
    {
        await _sqlContainer.StartAsync();

        await WaitForSqlServerReadyAsync();

        var options = new DbContextOptionsBuilder<DocuCoreDbContext>()
            .UseSqlServer(ConnectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(DocuCoreDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 5);
            })
            .Options;

        await using var dbContext = new DocuCoreDbContext(options);
        await dbContext.Database.MigrateAsync();
    }

    private async Task WaitForSqlServerReadyAsync()
    {
        const int maxAttempts = 90;
        const int delaySeconds = 2;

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
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
            }
        }

        throw new TimeoutException(
            $"SQL Server did not become ready after {maxAttempts * delaySeconds} seconds");
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _sqlContainer.DisposeAsync();
    }
}
