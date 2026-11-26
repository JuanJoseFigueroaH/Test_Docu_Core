using DocuCore.Application.DTOs;
using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentAssertions;
using NSubstitute;

namespace DocuCore.UnitTests.Application;

public sealed class RecordTypeQueryHandlerTests
{
    private readonly IRecordTypeRepository _repository = Substitute.For<IRecordTypeRepository>();
    private readonly ICacheService _cacheService = Substitute.For<ICacheService>();

    public RecordTypeQueryHandlerTests()
    {
        _cacheService.GetOrSetAsync(
            Arg.Any<string>(),
            Arg.Any<Func<CancellationToken, Task<List<RecordTypeDto>>>>(),
            Arg.Any<TimeSpan?>(),
            Arg.Any<CancellationToken>())
            .Returns(ci => ci.ArgAt<Func<CancellationToken, Task<List<RecordTypeDto>>>>(1)(ci.ArgAt<CancellationToken>(3)));

        _cacheService.GetOrSetAsync(
            Arg.Any<string>(),
            Arg.Any<Func<CancellationToken, Task<List<RecordTypeVersionDto>>>>(),
            Arg.Any<TimeSpan?>(),
            Arg.Any<CancellationToken>())
            .Returns(ci => ci.ArgAt<Func<CancellationToken, Task<List<RecordTypeVersionDto>>>>(1)(ci.ArgAt<CancellationToken>(3)));
    }

    private static RecordType CreateTestRecordType()
    {
        var rt = RecordType.Create("Employee History", "EMP", "Test description");
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, false, 2)
        };
        rt.AddVersion(1, fields);
        rt.InitializeCounter();
        return rt;
    }

    [Fact]
    public async Task GetById_ExistingId_ShouldReturnDto()
    {
        var rt = CreateTestRecordType();
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);

        var handler = new GetRecordTypeByIdHandler(_repository, _cacheService);
        var result = await handler.Handle(new GetRecordTypeByIdQuery(rt.Id), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Name.Should().Be("Employee History");
        result.Prefix.Should().Be("EMP");
        result.Versions.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetById_NonExistingId_ShouldReturnNull()
    {
        _repository.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((RecordType?)null);

        var handler = new GetRecordTypeByIdHandler(_repository, _cacheService);
        var result = await handler.Handle(new GetRecordTypeByIdQuery(Guid.NewGuid()), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAll_ShouldReturnAllActiveTypes()
    {
        var rt1 = CreateTestRecordType();
        var rt2 = RecordType.Create("Real Estate Sales", "VEN", null);
        var venField = FieldDefinition.Create(Guid.Empty, "address", "Address", "Address", FieldType.Text, true, 1);
        rt2.AddVersion(1, [venField]);

        _repository.GetAllActiveAsync(Arg.Any<CancellationToken>()).Returns([rt1, rt2]);

        var handler = new GetAllRecordTypesHandler(_repository, _cacheService);
        var result = await handler.Handle(new GetAllRecordTypesQuery(), CancellationToken.None);

        result.Should().HaveCount(2);
        result[0].Prefix.Should().Be("EMP");
        result[1].Prefix.Should().Be("VEN");
    }

    [Fact]
    public async Task GetAll_NoTypes_ShouldReturnEmptyList()
    {
        _repository.GetAllActiveAsync(Arg.Any<CancellationToken>()).Returns([]);

        var handler = new GetAllRecordTypesHandler(_repository, _cacheService);
        var result = await handler.Handle(new GetAllRecordTypesQuery(), CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetVersions_ExistingType_ShouldReturnVersionsDescending()
    {
        var rt = CreateTestRecordType();
        var v2Fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, true, 2),
            FieldDefinition.Create(Guid.Empty, "department", "Department", "Dept", FieldType.Text, false, 3)
        };
        rt.AddVersion(2, v2Fields);

        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);

        var handler = new GetRecordTypeVersionsHandler(_repository, _cacheService);
        var result = await handler.Handle(new GetRecordTypeVersionsQuery(rt.Id), CancellationToken.None);

        result.Should().HaveCount(2);
        result[0].VersionNumber.Should().Be(2);
        result[1].VersionNumber.Should().Be(1);
    }

    [Fact]
    public async Task GetVersions_NonExistingType_ShouldThrowNotFound()
    {
        _repository.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((RecordType?)null);

        var handler = new GetRecordTypeVersionsHandler(_repository, _cacheService);
        var act = () => handler.Handle(new GetRecordTypeVersionsQuery(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetVersionById_ExistingVersion_ShouldReturnDto()
    {
        var rt = CreateTestRecordType();
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);

        var handler = new GetRecordTypeVersionByIdHandler(_repository, _cacheService);
        var result = await handler.Handle(new GetRecordTypeVersionByIdQuery(rt.Id, 1), CancellationToken.None);

        result.Should().NotBeNull();
        result!.VersionNumber.Should().Be(1);
        result.FieldDefinitions.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetVersionById_NonExistingVersion_ShouldReturnNull()
    {
        var rt = CreateTestRecordType();
        _repository.GetByIdWithVersionsAsync(rt.Id, Arg.Any<CancellationToken>()).Returns(rt);

        var handler = new GetRecordTypeVersionByIdHandler(_repository, _cacheService);
        var result = await handler.Handle(new GetRecordTypeVersionByIdQuery(rt.Id, 99), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetVersionById_NonExistingType_ShouldThrowNotFound()
    {
        _repository.GetByIdWithVersionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((RecordType?)null);

        var handler = new GetRecordTypeVersionByIdHandler(_repository, _cacheService);
        var act = () => handler.Handle(new GetRecordTypeVersionByIdQuery(Guid.NewGuid(), 1), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }
}
