using System.Net;
using System.Net.Http.Json;
using DocuCore.Application.Commands;
using DocuCore.Application.Common;
using DocuCore.Application.DTOs;
using DocuCore.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace DocuCore.IntegrationTests;

[Collection("Database")]
public sealed class RecordsApiTests(DocuCoreWebApplicationFactory factory) : IClassFixture<DocuCoreWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<RecordTypeDto> CreateRecordTypeAsync(string name, string prefix)
    {
        var command = new CreateRecordTypeCommand(name, prefix, "Test type",
        [
            new CreateFieldDefinitionDto("employee_name", "EmployeeName", "Employee Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("salary", "Salary", "Salary", "Number", true, 2, null, null, null),
            new CreateFieldDefinitionDto("hire_date", "HireDate", "Hire Date", "Date", false, 3, null, null, null),
            new CreateFieldDefinitionDto("is_active", "IsActive", "Is Active", "Boolean", false, 4, null, null, null),
            new CreateFieldDefinitionDto("department", "Department", "Department", "List", true, 5, null, null,
                [new FieldOptionInputDto("IT", 1), new FieldOptionInputDto("HR", 2), new FieldOptionInputDto("Finance", 3)])
        ]);

        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<RecordTypeDto>())!;
    }

    private static CreateRecordCommand BuildRecordCommand(RecordTypeDto recordType, string title = "Test Record")
    {
        var version = recordType.Versions.First(v => v.IsActive);
        var deptField = version.FieldDefinitions.First(f => f.FieldKey == "department");
        var itOption = deptField.Options.First(o => o.Value == "IT");

        return new CreateRecordCommand(recordType.Id, title,
        [
            new FieldValueInput("employee_name", "John Doe", null, null, null),
            new FieldValueInput("salary", null, 50000m, null, null),
            new FieldValueInput("hire_date", null, null, new DateTime(2024, 1, 15), null),
            new FieldValueInput("is_active", "true", null, null, null),
            new FieldValueInput("department", null, null, null, itOption.Id)
        ]);
    }

    [Fact]
    public async Task CreateRecord_ValidRequest_ShouldReturn201WithFullDto()
    {
        var rt = await CreateRecordTypeAsync("Record Create Test", "RCT");
        var command = BuildRecordCommand(rt);

        var response = await _client.PostAsJsonAsync("/api/v1/records", command);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content.ReadFromJsonAsync<RecordDto>();
        result.Should().NotBeNull();
        result!.Code.Should().StartWith("RCT-");
        result.SequenceNumber.Should().Be(1);
        result.Title.Should().Be("Test Record");
        result.Status.Should().Be("Draft");
        result.RecordType.Should().NotBeNull();
        result.RecordType.Name.Should().Be("Record Create Test");
        result.RecordType.Prefix.Should().Be("RCT");
        result.Version.Should().NotBeNull();
        result.Version.VersionNumber.Should().Be(1);
        result.FieldValues.Should().HaveCountGreaterThanOrEqualTo(4);
        result.Documents.Should().BeEmpty();

        var nameField = result.FieldValues.FirstOrDefault(f => f.FieldKey == "employee_name");
        nameField.Should().NotBeNull();
        nameField!.TextValue.Should().Be("John Doe");
        nameField.DataType.Should().Be("Text");

        var salaryField = result.FieldValues.FirstOrDefault(f => f.FieldKey == "salary");
        salaryField.Should().NotBeNull();
        salaryField!.NumberValue.Should().Be(50000m);

        var deptField = result.FieldValues.FirstOrDefault(f => f.FieldKey == "department");
        deptField.Should().NotBeNull();
        deptField!.OptionId.Should().NotBeNull();
        deptField.OptionValue.Should().Be("IT");

        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().Contain(result.Id.ToString());
    }

    [Fact]
    public async Task CreateRecord_SecondRecord_ShouldHaveSequence2()
    {
        var rt = await CreateRecordTypeAsync("Seq Test", "SEQ");
        var cmd1 = BuildRecordCommand(rt, "First");
        var cmd2 = BuildRecordCommand(rt, "Second");

        var r1 = await _client.PostAsJsonAsync("/api/v1/records", cmd1);
        r1.StatusCode.Should().Be(HttpStatusCode.Created);
        var record1 = await r1.Content.ReadFromJsonAsync<RecordDto>();

        var r2 = await _client.PostAsJsonAsync("/api/v1/records", cmd2);
        r2.StatusCode.Should().Be(HttpStatusCode.Created);
        var record2 = await r2.Content.ReadFromJsonAsync<RecordDto>();

        record1!.SequenceNumber.Should().Be(1);
        record1.Code.Should().Be("SEQ-000001");
        record2!.SequenceNumber.Should().Be(2);
        record2.Code.Should().Be("SEQ-000002");
    }

    [Fact]
    public async Task CreateRecord_MissingRequiredField_ShouldReturn400()
    {
        var rt = await CreateRecordTypeAsync("Missing Field Test", "MFT");

        var command = new CreateRecordCommand(rt.Id, "Test",
        [
            new FieldValueInput("employee_name", "John", null, null, null)
        ]);

        var response = await _client.PostAsJsonAsync("/api/v1/records", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("required");
    }

    [Fact]
    public async Task CreateRecord_UnknownField_ShouldReturn400()
    {
        var rt = await CreateRecordTypeAsync("Unknown Field Test", "UFT");
        var version = rt.Versions.First(v => v.IsActive);
        var deptField = version.FieldDefinitions.First(f => f.FieldKey == "department");
        var itOption = deptField.Options.First(o => o.Value == "IT");

        var command = new CreateRecordCommand(rt.Id, "Test",
        [
            new FieldValueInput("employee_name", "John", null, null, null),
            new FieldValueInput("salary", null, 50000m, null, null),
            new FieldValueInput("department", null, null, null, itOption.Id),
            new FieldValueInput("nonexistent_field", "value", null, null, null)
        ]);

        var response = await _client.PostAsJsonAsync("/api/v1/records", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("Unknown field");
    }

    [Fact]
    public async Task CreateRecord_DuplicateFieldKeys_ShouldReturn400()
    {
        var rt = await CreateRecordTypeAsync("Duplicate Key Test", "DKT");

        var command = new CreateRecordCommand(rt.Id, "Test",
        [
            new FieldValueInput("employee_name", "John", null, null, null),
            new FieldValueInput("employee_name", "Jane", null, null, null)
        ]);

        var response = await _client.PostAsJsonAsync("/api/v1/records", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("Duplicate");
    }

    [Fact]
    public async Task CreateRecord_InvalidListOption_ShouldReturn400()
    {
        var rt = await CreateRecordTypeAsync("Invalid Option Test", "IOT");

        var command = new CreateRecordCommand(rt.Id, "Test",
        [
            new FieldValueInput("employee_name", "John", null, null, null),
            new FieldValueInput("salary", null, 50000m, null, null),
            new FieldValueInput("department", null, null, null, Guid.NewGuid()) // Invalid option
        ]);

        var response = await _client.PostAsJsonAsync("/api/v1/records", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("invalid option");
    }

    [Fact]
    public async Task CreateRecord_EmptyRequiredText_ShouldReturn400()
    {
        var rt = await CreateRecordTypeAsync("Empty Text Test", "ETT");
        var version = rt.Versions.First(v => v.IsActive);
        var deptField = version.FieldDefinitions.First(f => f.FieldKey == "department");
        var itOption = deptField.Options.First(o => o.Value == "IT");

        var command = new CreateRecordCommand(rt.Id, "Test",
        [
            new FieldValueInput("employee_name", "", null, null, null), // Empty required text
            new FieldValueInput("salary", null, 50000m, null, null),
            new FieldValueInput("department", null, null, null, itOption.Id)
        ]);

        var response = await _client.PostAsJsonAsync("/api/v1/records", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("required");
    }

    [Fact]
    public async Task CreateRecord_NonExistentRecordType_ShouldReturn404()
    {
        var command = new CreateRecordCommand(Guid.NewGuid(), "Test",
        [
            new FieldValueInput("any_field", "value", null, null, null)
        ]);

        var response = await _client.PostAsJsonAsync("/api/v1/records", command);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateRecord_EmptyTitle_ShouldReturn400()
    {
        var rt = await CreateRecordTypeAsync("Empty Title Test", "ETI");

        var command = new CreateRecordCommand(rt.Id, "",
        [
            new FieldValueInput("employee_name", "John", null, null, null)
        ]);

        var response = await _client.PostAsJsonAsync("/api/v1/records", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetById_ExistingRecord_ShouldReturn200WithFullDto()
    {
        var rt = await CreateRecordTypeAsync("Get By Id Test", "GBI");
        var command = BuildRecordCommand(rt);

        var createResponse = await _client.PostAsJsonAsync("/api/v1/records", command);
        var created = await createResponse.Content.ReadFromJsonAsync<RecordDto>();

        var response = await _client.GetAsync($"/api/v1/records/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<RecordDto>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(created.Id);
        result.Code.Should().Be(created.Code);
        result.RecordType.Name.Should().Be("Get By Id Test");
        result.Version.VersionNumber.Should().Be(1);
        result.FieldValues.Should().HaveCountGreaterThanOrEqualTo(4);
    }

    [Fact]
    public async Task GetById_NonExistingRecord_ShouldReturn404()
    {
        var response = await _client.GetAsync($"/api/v1/records/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetByCode_ExistingRecord_ShouldReturn200()
    {
        var rt = await CreateRecordTypeAsync("Get By Code Test", "GBC");
        var command = BuildRecordCommand(rt);

        var createResponse = await _client.PostAsJsonAsync("/api/v1/records", command);
        var created = await createResponse.Content.ReadFromJsonAsync<RecordDto>();

        var response = await _client.GetAsync($"/api/v1/records/by-code/{created!.Code}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<RecordDto>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(created.Id);
        result.Code.Should().Be(created.Code);
    }

    [Fact]
    public async Task GetByCode_NonExistingCode_ShouldReturn404()
    {
        var response = await _client.GetAsync("/api/v1/records/by-code/NONEXISTENT-999999");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAll_ShouldReturnPagedResults()
    {
        var rt = await CreateRecordTypeAsync("Get All Test", "GAL");
        await _client.PostAsJsonAsync("/api/v1/records", BuildRecordCommand(rt, "Record 1"));
        await _client.PostAsJsonAsync("/api/v1/records", BuildRecordCommand(rt, "Record 2"));
        await _client.PostAsJsonAsync("/api/v1/records", BuildRecordCommand(rt, "Record 3"));

        var response = await _client.GetAsync($"/api/v1/records?recordTypeId={rt.Id}&page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResult<RecordSummaryDto>>();
        result.Should().NotBeNull();
        result!.TotalCount.Should().BeGreaterThanOrEqualTo(3);
        result.Items.Should().HaveCountGreaterThanOrEqualTo(3);
        result.Items.Should().AllSatisfy(r =>
        {
            r.RecordTypeName.Should().Be("Get All Test");
            r.Prefix.Should().Be("GAL");
            r.Code.Should().StartWith("GAL-");
        });
    }

    [Fact]
    public async Task GetAll_WithPagination_ShouldRespectPageSize()
    {
        var rt = await CreateRecordTypeAsync("Paging Test", "PGT");
        for (int i = 0; i < 5; i++)
            await _client.PostAsJsonAsync("/api/v1/records", BuildRecordCommand(rt, $"Paging Record {i}"));

        var response = await _client.GetAsync($"/api/v1/records?recordTypeId={rt.Id}&page=1&pageSize=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResult<RecordSummaryDto>>();
        result.Should().NotBeNull();
        result!.Items.Should().HaveCount(2);
        result.TotalCount.Should().BeGreaterThanOrEqualTo(5);
        result.TotalPages.Should().BeGreaterThanOrEqualTo(3);
    }

    [Fact]
    public async Task CreateRecord_ConsecutiveCodesAreGapFree()
    {
        var rt = await CreateRecordTypeAsync("Consecutive Test", "CON");

        var codes = new List<string>();
        for (int i = 0; i < 5; i++)
        {
            var resp = await _client.PostAsJsonAsync("/api/v1/records", BuildRecordCommand(rt, $"Record {i + 1}"));
            resp.StatusCode.Should().Be(HttpStatusCode.Created);
            var record = await resp.Content.ReadFromJsonAsync<RecordDto>();
            codes.Add(record!.Code);
        }

        codes.Should().Equal("CON-000001", "CON-000002", "CON-000003", "CON-000004", "CON-000005");
    }
}
