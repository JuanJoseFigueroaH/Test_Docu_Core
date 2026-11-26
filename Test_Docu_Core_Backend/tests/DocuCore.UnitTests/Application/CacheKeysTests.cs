using DocuCore.Application.Constants;
using FluentAssertions;

namespace DocuCore.UnitTests.Application;

public sealed class CacheKeysTests
{
    [Fact]
    public void RecordType_ShouldReturnCorrectKey()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        CacheKeys.RecordType(id).Should().Be("docucore:record-type:11111111-1111-1111-1111-111111111111");
    }

    [Fact]
    public void RecordTypeList_ShouldReturnCorrectKey()
    {
        CacheKeys.RecordTypeList().Should().Be("docucore:record-types:active-list");
    }

    [Fact]
    public void RecordTypePrefix_ShouldReturnCorrectKey()
    {
        CacheKeys.RecordTypePrefix().Should().Be("docucore:record-type:");
    }

    [Fact]
    public void RecordTypeListPrefix_ShouldReturnCorrectKey()
    {
        CacheKeys.RecordTypeListPrefix().Should().Be("docucore:record-types:");
    }

    [Fact]
    public void RecordTypeVersion_ShouldReturnCorrectKey()
    {
        var id = Guid.Parse("22222222-2222-2222-2222-222222222222");
        CacheKeys.RecordTypeVersion(id, 3).Should().Be("docucore:record-type:22222222-2222-2222-2222-222222222222:version:3");
    }

    [Fact]
    public void RecordTypeVersions_ShouldReturnCorrectKey()
    {
        var id = Guid.Parse("33333333-3333-3333-3333-333333333333");
        CacheKeys.RecordTypeVersions(id).Should().Be("docucore:record-type:33333333-3333-3333-3333-333333333333:versions");
    }

    [Fact]
    public void FieldDefinitions_ShouldReturnCorrectKey()
    {
        var id = Guid.Parse("44444444-4444-4444-4444-444444444444");
        CacheKeys.FieldDefinitions(id, 2).Should().Be("docucore:record-type:44444444-4444-4444-4444-444444444444:fields:2");
    }

    [Fact]
    public void FieldOptions_ShouldReturnCorrectKey()
    {
        var id = Guid.Parse("55555555-5555-5555-5555-555555555555");
        CacheKeys.FieldOptions(id).Should().Be("docucore:field:55555555-5555-5555-5555-555555555555:options");
    }

    [Fact]
    public void RecordTypeAllKeysPrefix_ShouldReturnCorrectKey()
    {
        var id = Guid.Parse("66666666-6666-6666-6666-666666666666");
        CacheKeys.RecordTypeAllKeysPrefix(id).Should().Be("docucore:record-type:66666666-6666-6666-6666-666666666666");
    }
}
