using System.Net;
using System.Net.Http.Json;
using DocuCore.Application.Commands;
using DocuCore.Application.DTOs;
using DocuCore.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace DocuCore.IntegrationTests;

[Collection("Database")]
public sealed class RecordTypesApiTests(DocuCoreWebApplicationFactory factory) : IClassFixture<DocuCoreWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CreateRecordTypeCommand CreateValidCommand(
        string name = "Employee History",
        string prefix = "EMP") => new(
        name,
        prefix,
        "Test record type",
        [
            new CreateFieldDefinitionDto("employee_name", "EmployeeName", "Employee Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("salary", "Salary", "Salary", "Number", true, 2, null, null, null),
            new CreateFieldDefinitionDto("hire_date", "HireDate", "Hire Date", "Date", false, 3, null, null, null),
            new CreateFieldDefinitionDto("is_active", "IsActive", "Is Active", "Boolean", false, 4, null, null, null),
            new CreateFieldDefinitionDto("department", "Department", "Department", "List", true, 5, null, null,
                [new FieldOptionInputDto("IT", 1), new FieldOptionInputDto("HR", 2), new FieldOptionInputDto("Finance", 3)])
        ]);

    [Fact]
    public async Task CreateRecordType_ValidRequest_ShouldReturn201WithData()
    {
        var command = CreateValidCommand(prefix: "CT1");
        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content.ReadFromJsonAsync<RecordTypeDto>();
        result.Should().NotBeNull();
        result!.Name.Should().Be("Employee History");
        result.Prefix.Should().Be("CT1");
        result.IsActive.Should().BeTrue();
        result.CurrentVersionId.Should().NotBeNull();
        result.Versions.Should().HaveCount(1);

        var version = result.Versions[0];
        version.VersionNumber.Should().Be(1);
        version.IsActive.Should().BeTrue();
        version.FieldDefinitions.Should().HaveCount(5);

        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().Contain(result.Id.ToString());
    }

    [Fact]
    public async Task CreateRecordType_WithListFieldOptions_ShouldPersistOptions()
    {
        var command = CreateValidCommand(name: "With Options", prefix: "OPT");
        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content.ReadFromJsonAsync<RecordTypeDto>();
        var listField = result!.Versions[0].FieldDefinitions
            .First(f => f.FieldKey == "department");
        listField.DataType.Should().Be("List");
        listField.Options.Should().HaveCount(3);
        listField.Options.Select(o => o.Value).Should().Contain("IT");
    }

    [Fact]
    public async Task CreateRecordType_EmptyName_ShouldReturn400()
    {
        var command = new CreateRecordTypeCommand("", "TST", null,
            [new CreateFieldDefinitionDto("field", "Field", "Field", "Text", true, 1, null, null, null)]);

        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"Name\"");
    }

    [Fact]
    public async Task CreateRecordType_InvalidPrefix_ShouldReturn400()
    {
        var command = new CreateRecordTypeCommand("Test", "123", null,
            [new CreateFieldDefinitionDto("field", "Field", "Field", "Text", true, 1, null, null, null)]);

        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateRecordType_EmptyFields_ShouldReturn400()
    {
        var command = new CreateRecordTypeCommand("Test", "TST", null, []);

        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateRecordType_DuplicatePrefix_ShouldReturn422()
    {
        var command1 = CreateValidCommand(name: "First Type", prefix: "DUP");
        await _client.PostAsJsonAsync("/api/v1/record-types", command1);

        var command2 = CreateValidCommand(name: "Second Type", prefix: "DUP");
        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command2);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CreateRecordType_DuplicateName_ShouldReturn422()
    {
        var command1 = CreateValidCommand(name: "Unique Name Test", prefix: "UN1");
        await _client.PostAsJsonAsync("/api/v1/record-types", command1);

        var command2 = CreateValidCommand(name: "Unique Name Test", prefix: "UN2");
        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command2);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CreateRecordType_ListFieldWithoutOptions_ShouldReturn400()
    {
        var command = new CreateRecordTypeCommand("Test", "LST", null,
            [new CreateFieldDefinitionDto("dept", "Department", "Department", "List", true, 1, null, null, null)]);

        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateRecordType_NonListFieldWithOptions_ShouldReturn400()
    {
        var command = new CreateRecordTypeCommand("Test", "NLO", null,
            [new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null,
                [new FieldOptionInputDto("Option1", 1)])]);

        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateRecordType_DuplicateFieldKeys_ShouldReturn400()
    {
        var command = new CreateRecordTypeCommand("Test", "DFK", null,
        [
            new CreateFieldDefinitionDto("name", "Name1", "Name 1", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("name", "Name2", "Name 2", "Text", true, 2, null, null, null)
        ]);

        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateRecordType_InvalidDataType_ShouldReturn400()
    {
        var command = new CreateRecordTypeCommand("Test", "IDT", null,
            [new CreateFieldDefinitionDto("field", "Field", "Field", "Invalid", true, 1, null, null, null)]);

        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetAll_ShouldReturnCreatedTypes()
    {
        await _client.PostAsJsonAsync("/api/v1/record-types",
            CreateValidCommand(name: "GetAll Test 1", prefix: "GA1"));
        await _client.PostAsJsonAsync("/api/v1/record-types",
            CreateValidCommand(name: "GetAll Test 2", prefix: "GA2"));

        var response = await _client.GetAsync("/api/v1/record-types");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<RecordTypeDto>>();
        result.Should().NotBeNull();
        result!.Count.Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task GetById_ExistingType_ShouldReturn200()
    {
        var createResponse = await _client.PostAsJsonAsync("/api/v1/record-types",
            CreateValidCommand(name: "GetById Test", prefix: "GBI"));
        var created = await createResponse.Content.ReadFromJsonAsync<RecordTypeDto>();

        var response = await _client.GetAsync($"/api/v1/record-types/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<RecordTypeDto>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(created.Id);
        result.Versions.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetById_NonExistingType_ShouldReturn404()
    {
        var response = await _client.GetAsync($"/api/v1/record-types/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetVersions_ExistingType_ShouldReturnVersions()
    {
        var createResponse = await _client.PostAsJsonAsync("/api/v1/record-types",
            CreateValidCommand(name: "Versions Test", prefix: "VER"));
        var created = await createResponse.Content.ReadFromJsonAsync<RecordTypeDto>();

        var response = await _client.GetAsync($"/api/v1/record-types/{created!.Id}/versions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<RecordTypeVersionDto>>();
        result.Should().NotBeNull();
        result!.Should().HaveCount(1);
        result![0].VersionNumber.Should().Be(1);
    }

    [Fact]
    public async Task GetVersions_NonExistingType_ShouldReturn404()
    {
        var response = await _client.GetAsync($"/api/v1/record-types/{Guid.NewGuid()}/versions");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetVersionByNumber_ExistingVersion_ShouldReturn200()
    {
        var createResponse = await _client.PostAsJsonAsync("/api/v1/record-types",
            CreateValidCommand(name: "Version By Number", prefix: "VBN"));
        var created = await createResponse.Content.ReadFromJsonAsync<RecordTypeDto>();

        var response = await _client.GetAsync($"/api/v1/record-types/{created!.Id}/versions/1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<RecordTypeVersionDto>();
        result.Should().NotBeNull();
        result!.VersionNumber.Should().Be(1);
        result.FieldDefinitions.Should().HaveCount(5);
    }

    [Fact]
    public async Task GetVersionByNumber_NonExistingVersion_ShouldReturn404()
    {
        var createResponse = await _client.PostAsJsonAsync("/api/v1/record-types",
            CreateValidCommand(name: "Non Existing Version", prefix: "NEV"));
        var created = await createResponse.Content.ReadFromJsonAsync<RecordTypeDto>();

        var response = await _client.GetAsync($"/api/v1/record-types/{created!.Id}/versions/99");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Evolve_ShouldCreateNewVersionAndDeactivatePrevious()
    {
        var createResponse = await _client.PostAsJsonAsync("/api/v1/record-types",
            CreateValidCommand(name: "Evolve Test", prefix: "EVO"));
        var created = await createResponse.Content.ReadFromJsonAsync<RecordTypeDto>();

        var evolveFields = new List<CreateFieldDefinitionDto>
        {
            new("employee_name", "EmployeeName", "Employee Name", "Text", true, 1, null, null, null),
            new("salary", "Salary", "Salary", "Number", true, 2, null, null, null),
            new("email", "Email", "Email Address", "Text", true, 3, null, null, null)
        };

        var response = await _client.PostAsJsonAsync(
            $"/api/v1/record-types/{created!.Id}/evolve",
            new { Fields = evolveFields });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<RecordTypeDto>();
        result.Should().NotBeNull();
        result!.Versions.Should().HaveCount(2);

        var v1 = result.Versions.First(v => v.VersionNumber == 1);
        var v2 = result.Versions.First(v => v.VersionNumber == 2);
        v1.IsActive.Should().BeFalse();
        v2.IsActive.Should().BeTrue();
        v2.FieldDefinitions.Should().HaveCount(3);
        result.CurrentVersionId.Should().Be(v2.Id);
    }

    [Fact]
    public async Task CreateRecordType_ShouldCreateVersionAndCounterAtomically()
    {
        var command = CreateValidCommand(name: "Atomic Test", prefix: "ATM");
        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<RecordTypeDto>();

        result!.Versions.Should().HaveCount(1);
        result.CurrentVersionId.Should().NotBeNull();

        var getResponse = await _client.GetAsync($"/api/v1/record-types/{result.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<RecordTypeDto>();
        fetched!.Versions.Should().HaveCount(1);
        fetched.CurrentVersionId.Should().Be(result.CurrentVersionId);
    }
}
