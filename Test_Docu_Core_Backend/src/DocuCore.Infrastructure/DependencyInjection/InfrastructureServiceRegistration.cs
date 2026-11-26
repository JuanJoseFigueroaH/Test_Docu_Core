using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Validation;
using DocuCore.Domain.Enums;
using DocuCore.Infrastructure.Caching;
using DocuCore.Infrastructure.Persistence;
using DocuCore.Infrastructure.Repositories;
using DocuCore.Infrastructure.Services;
using DocuCore.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace DocuCore.Infrastructure.DependencyInjection;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<DocuCoreDbContext>(options =>
        {
            options.UseSqlServer(
                configuration.GetConnectionString("SqlServer"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsAssembly(typeof(DocuCoreDbContext).Assembly.FullName);
                    sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                    sqlOptions.CommandTimeout(30);
                });
        });

        string? redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "DocuCore:";
            });

            services.AddSingleton<IConnectionMultiplexer>(sp =>
            {
                var configOptions = ConfigurationOptions.Parse(redisConnection);
                configOptions.AbortOnConnectFail = false;
                configOptions.ConnectTimeout = 5000;
                configOptions.SyncTimeout = 2000;
                configOptions.AsyncTimeout = 2000;
                return ConnectionMultiplexer.Connect(configOptions);
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        int defaultTtl = 60;
        int operationTimeout = 2000;
        var cacheSection = configuration.GetSection("Cache");
        if (cacheSection.Exists())
        {
            if (int.TryParse(cacheSection["DefaultTtlMinutes"], out int ttl)) defaultTtl = ttl;
            if (int.TryParse(cacheSection["OperationTimeoutMs"], out int timeout)) operationTimeout = timeout;
        }

        services.AddSingleton<ICacheService>(sp =>
        {
            var cache = sp.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>();
            var logger = sp.GetRequiredService<ILogger<RedisCacheService>>();
            var redis = sp.GetService<IConnectionMultiplexer>();
            return new RedisCacheService(
                cache, logger, redis,
                TimeSpan.FromMinutes(defaultTtl),
                TimeSpan.FromMilliseconds(operationTimeout));
        });

        services.AddScoped<IRecordTypeRepository, RecordTypeRepository>();
        services.AddScoped<IRecordRepository, RecordRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<ITransactionalRecordCreator, TransactionalRecordCreator>();

        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddSingleton<IPdfValidator, Storage.PdfContentValidator>();

        services.AddSingleton(new KeyedFieldValidator(FieldType.Text, new TextFieldValidator()));
        services.AddSingleton(new KeyedFieldValidator(FieldType.Number, new NumberFieldValidator()));
        services.AddSingleton(new KeyedFieldValidator(FieldType.Date, new DateFieldValidator()));
        services.AddSingleton(new KeyedFieldValidator(FieldType.Boolean, new BooleanFieldValidator()));
        services.AddSingleton(new KeyedFieldValidator(FieldType.List, new ListFieldValidator()));
        services.AddSingleton<FieldValidatorFactory>();

        return services;
    }
}
