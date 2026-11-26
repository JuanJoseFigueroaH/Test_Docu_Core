using DocuCore.Api.Configuration;
using FluentAssertions;

namespace DocuCore.UnitTests.Api;

public sealed class ConfigurationTests
{
    [Fact]
    public void CacheOptions_DefaultValues_AreCorrect()
    {
        var options = new CacheOptions();

        CacheOptions.SectionName.Should().Be("Cache");
        options.DefaultTtlMinutes.Should().Be(60);
        options.VersionedConfigTtlMinutes.Should().Be(1440);
        options.RecordTypeListTtlMinutes.Should().Be(30);
        options.OperationTimeoutMs.Should().Be(2000);
        options.KeyPrefix.Should().Be("docucore:");
    }

    [Fact]
    public void CacheOptions_CanSetProperties()
    {
        var options = new CacheOptions
        {
            DefaultTtlMinutes = 120,
            VersionedConfigTtlMinutes = 2880,
            RecordTypeListTtlMinutes = 60,
            OperationTimeoutMs = 5000,
            KeyPrefix = "test:"
        };

        options.DefaultTtlMinutes.Should().Be(120);
        options.VersionedConfigTtlMinutes.Should().Be(2880);
        options.RecordTypeListTtlMinutes.Should().Be(60);
        options.OperationTimeoutMs.Should().Be(5000);
        options.KeyPrefix.Should().Be("test:");
    }

    [Fact]
    public void FileStorageOptions_DefaultValues_AreCorrect()
    {
        var options = new FileStorageOptions();

        options.BasePath.Should().Be("uploads");
        options.MaxFileSizeBytes.Should().Be(50 * 1024 * 1024);
        options.AllowedExtensions.Should().Contain(".pdf");
        options.AllowedExtensions.Should().HaveCount(8);
    }

    [Fact]
    public void FileStorageOptions_CanSetProperties()
    {
        var options = new FileStorageOptions
        {
            BasePath = "/custom/path",
            MaxFileSizeBytes = 100 * 1024 * 1024,
            AllowedExtensions = [".pdf", ".txt"]
        };

        options.BasePath.Should().Be("/custom/path");
        options.MaxFileSizeBytes.Should().Be(100 * 1024 * 1024);
        options.AllowedExtensions.Should().HaveCount(2);
    }

    [Fact]
    public void JwtOptions_DefaultValues_AreCorrect()
    {
        var options = new JwtOptions();

        options.Secret.Should().Contain("DocuCore");
        options.Issuer.Should().Be("DocuCore");
        options.Audience.Should().Be("DocuCore.Api");
        options.ExpirationMinutes.Should().Be(480);
    }

    [Fact]
    public void JwtOptions_CanSetProperties()
    {
        var options = new JwtOptions
        {
            Secret = "CustomSecret_Min32Chars_For_Testing!!",
            Issuer = "CustomIssuer",
            Audience = "CustomAudience",
            ExpirationMinutes = 120
        };

        options.Secret.Should().Be("CustomSecret_Min32Chars_For_Testing!!");
        options.Issuer.Should().Be("CustomIssuer");
        options.Audience.Should().Be("CustomAudience");
        options.ExpirationMinutes.Should().Be(120);
    }
}
