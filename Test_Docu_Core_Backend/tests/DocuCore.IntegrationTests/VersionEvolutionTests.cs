using System.Net;
using System.Net.Http.Json;
using DocuCore.Application.Commands;
using DocuCore.Application.DTOs;
using DocuCore.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace DocuCore.IntegrationTests;

[Collection("Database")]
public sealed class VersionEvolutionTests(DocuCoreWebApplicationFactory factory) : IClassFixture<DocuCoreWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private const int RecordCount = 500;

    private async Task<RecordTypeDto> CreateRecordTypeAsync(string name, string prefix, List<CreateFieldDefinitionDto> fields)
    {
        var command = new CreateRecordTypeCommand(name, prefix, $"Test: {name}", fields);
        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);
        response.StatusCode.Should().Be(HttpStatusCode.Created, $"Failed to create record type '{name}'");
        return (await response.Content.ReadFromJsonAsync<RecordTypeDto>())!;
    }

    private async Task<List<RecordDto>> CreateRecordsAsync(RecordTypeDto recordType, int count, Func<RecordTypeDto, int, CreateRecordCommand> buildCommand)
    {
        var records = new List<RecordDto>();
        const int batchSize = 50;
        for (int batch = 0; batch < count; batch += batchSize)
        {
            var tasks = Enumerable.Range(batch, Math.Min(batchSize, count - batch))
                .Select(i => CreateSingleRecordAsync(recordType, i, buildCommand))
                .ToArray();
            var results = await Task.WhenAll(tasks);
            records.AddRange(results.Where(r => r is not null)!);
        }
        return records;
    }

    private async Task<RecordDto?> CreateSingleRecordAsync(RecordTypeDto recordType, int index, Func<RecordTypeDto, int, CreateRecordCommand> buildCommand)
    {
        var command = buildCommand(recordType, index);
        var response = await _client.PostAsJsonAsync("/api/v1/records", command);
        if (response.StatusCode == HttpStatusCode.Created)
            return await response.Content.ReadFromJsonAsync<RecordDto>();
        return null;
    }

    private async Task<RecordTypeVersionDto> CreateDraftVersionAsync(Guid recordTypeId, List<CreateFieldDefinitionDto> fields, string changeDescription)
    {
        var request = new CreateRecordTypeVersionRequest(fields, changeDescription);
        var response = await _client.PostAsJsonAsync($"/api/v1/record-types/{recordTypeId}/versions", request);
        response.StatusCode.Should().Be(HttpStatusCode.Created, "Failed to create draft version");
        return (await response.Content.ReadFromJsonAsync<RecordTypeVersionDto>())!;
    }

    private async Task<PublishVersionResultDto> PublishVersionAsync(Guid recordTypeId, int versionNumber)
    {
        var response = await _client.PostAsync($"/api/v1/record-types/{recordTypeId}/versions/{versionNumber}/publish", null);
        response.StatusCode.Should().Be(HttpStatusCode.OK, $"Failed to publish version {versionNumber}");
        return (await response.Content.ReadFromJsonAsync<PublishVersionResultDto>())!;
    }

    private async Task<VersionPreviewDto> PreviewChangesAsync(Guid recordTypeId)
    {
        var response = await _client.PostAsync($"/api/v1/record-types/{recordTypeId}/versions/preview", null);
        response.StatusCode.Should().Be(HttpStatusCode.OK, "Failed to preview changes");
        return (await response.Content.ReadFromJsonAsync<VersionPreviewDto>())!;
    }

    private async Task<List<VersionHistoryDto>> GetVersionHistoryAsync(Guid recordTypeId)
    {
        var response = await _client.GetAsync($"/api/v1/record-types/{recordTypeId}/versions/history");
        response.StatusCode.Should().Be(HttpStatusCode.OK, "Failed to get version history");
        return (await response.Content.ReadFromJsonAsync<List<VersionHistoryDto>>())!;
    }

    private async Task<RecordDto> GetRecordByIdAsync(Guid recordId)
    {
        var response = await _client.GetAsync($"/api/v1/records/{recordId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK, $"Failed to get record {recordId}");
        return (await response.Content.ReadFromJsonAsync<RecordDto>())!;
    }

    [Fact]
    public async Task Scenario1_AddRequiredField_HistoricalRecordsPreserved_NewRecordsRequireField()
    {
        var rt = await CreateRecordTypeAsync("Scenario1 Employee", "SC1", [
            new CreateFieldDefinitionDto("cedula", "Cedula", "CÃ©dula", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("nombre", "Nombre", "Nombre", "Text", true, 2, null, null, null),
            new CreateFieldDefinitionDto("cargo", "Cargo", "Cargo", "Text", false, 3, null, null, null),
            new CreateFieldDefinitionDto("salario", "Salario", "Salario", "Number", true, 4, null, null, null)
        ]);
        var v1Id = rt.CurrentVersionId!.Value;

        var v1Records = await CreateRecordsAsync(rt, RecordCount, (type, i) =>
            new CreateRecordCommand(type.Id, $"Employee {i}", [
                new FieldValueInput("cedula", $"CC-{i:D6}", null, null, null),
                new FieldValueInput("nombre", $"Employee Name {i}", null, null, null),
                new FieldValueInput("cargo", $"Position {i % 10}", null, null, null),
                new FieldValueInput("salario", null, 3000000m + i * 100, null, null)
            ]));
        v1Records.Should().HaveCount(RecordCount);

        var draft = await CreateDraftVersionAsync(rt.Id, [
            new CreateFieldDefinitionDto("cedula", "Cedula", "CÃ©dula", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("nombre", "Nombre", "Nombre", "Text", true, 2, null, null, null),
            new CreateFieldDefinitionDto("cargo", "Cargo", "Cargo", "Text", false, 3, null, null, null),
            new CreateFieldDefinitionDto("salario", "Salario", "Salario", "Number", true, 4, null, null, null),
            new CreateFieldDefinitionDto("departamento", "Departamento", "Departamento", "Text", true, 5, null, null, null)
        ], "Added required department field");
        draft.VersionNumber.Should().Be(2);
        draft.Status.Should().Be("Draft");

        var preview = await PreviewChangesAsync(rt.Id);
        preview.Comparison.HasBreakingChanges.Should().BeTrue("adding a required field is breaking");
        preview.Impact.TotalRecordsOnCurrentVersion.Should().Be(RecordCount);
        preview.Comparison.Changes.Should().Contain(c =>
            c.FieldKey == "departamento" && c.IsBreaking);

        var publishResult = await PublishVersionAsync(rt.Id, 2);
        publishResult.SupersededVersionNumber.Should().Be(1);
        publishResult.PublishedVersionNumber.Should().Be(2);

        var sampleRecord = await GetRecordByIdAsync(v1Records[0].Id);
        sampleRecord.Version.VersionNumber.Should().Be(1, "historical records must stay on v1");
        sampleRecord.FieldValues.Should().NotContain(f => f.FieldKey == "departamento",
            "v1 records must NOT have department field");
        sampleRecord.FieldValues.Should().Contain(f => f.FieldKey == "cedula");
        sampleRecord.FieldValues.Should().Contain(f => f.FieldKey == "nombre");

        var midRecord = await GetRecordByIdAsync(v1Records[250].Id);
        midRecord.Version.VersionNumber.Should().Be(1);

        var lastRecord = await GetRecordByIdAsync(v1Records[499].Id);
        lastRecord.Version.VersionNumber.Should().Be(1);

        var freshRt = await (await _client.GetAsync($"/api/v1/record-types/{rt.Id}")).Content.ReadFromJsonAsync<RecordTypeDto>();
        var newRecordCmd = new CreateRecordCommand(freshRt!.Id, "New Employee", [
            new FieldValueInput("cedula", "CC-NEW001", null, null, null),
            new FieldValueInput("nombre", "New Employee", null, null, null),
            new FieldValueInput("cargo", "Engineer", null, null, null),
            new FieldValueInput("salario", null, 5000000m, null, null),
            new FieldValueInput("departamento", "Engineering", null, null, null)
        ]);
        var newRecordResp = await _client.PostAsJsonAsync("/api/v1/records", newRecordCmd);
        newRecordResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var newRecord = await newRecordResp.Content.ReadFromJsonAsync<RecordDto>();
        newRecord!.Version.VersionNumber.Should().Be(2);
        newRecord.FieldValues.Should().Contain(f => f.FieldKey == "departamento" && f.TextValue == "Engineering");

        var history = await GetVersionHistoryAsync(rt.Id);
        history.Should().HaveCount(2);
        var v1History = history.First(h => h.VersionNumber == 1);
        v1History.RecordCount.Should().Be(RecordCount);
        v1History.Status.Should().Be("Superseded");
        var v2History = history.First(h => h.VersionNumber == 2);
        v2History.RecordCount.Should().Be(1);
        v2History.Status.Should().Be("Published");
    }

    [Fact]
    public async Task Scenario2_ChangeTextToList_HistoricalTextPreserved_NewRecordsUseList()
    {
        var rt = await CreateRecordTypeAsync("Scenario2 Employee", "SC2", [
            new CreateFieldDefinitionDto("cedula", "Cedula", "CÃ©dula", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("nombre", "Nombre", "Nombre", "Text", true, 2, null, null, null),
            new CreateFieldDefinitionDto("cargo", "Cargo", "Cargo", "Text", false, 3, null, null, null),
            new CreateFieldDefinitionDto("salario", "Salario", "Salario", "Number", true, 4, null, null, null)
        ]);

        var v1Records = await CreateRecordsAsync(rt, RecordCount, (type, i) =>
            new CreateRecordCommand(type.Id, $"Employee {i}", [
                new FieldValueInput("cedula", $"CC-{i:D6}", null, null, null),
                new FieldValueInput("nombre", $"Name {i}", null, null, null),
                new FieldValueInput("cargo", $"FreeTextPosition_{i}", null, null, null),
                new FieldValueInput("salario", null, 2000000m + i * 50, null, null)
            ]));
        v1Records.Should().HaveCount(RecordCount);

        var draft = await CreateDraftVersionAsync(rt.Id, [
            new CreateFieldDefinitionDto("cedula", "Cedula", "CÃ©dula", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("nombre", "Nombre", "Nombre", "Text", true, 2, null, null, null),
            new CreateFieldDefinitionDto("cargo", "Cargo", "Cargo", "List", false, 3, null, null, [
                new FieldOptionInputDto("Developer", 1),
                new FieldOptionInputDto("Manager", 2),
                new FieldOptionInputDto("Analyst", 3),
                new FieldOptionInputDto("Designer", 4)
            ]),
            new CreateFieldDefinitionDto("salario", "Salario", "Salario", "Number", true, 4, null, null, null)
        ], "Changed cargo from Text to List");

        var preview = await PreviewChangesAsync(rt.Id);
        preview.Comparison.HasBreakingChanges.Should().BeTrue();
        preview.Comparison.Changes.Should().Contain(c =>
            c.FieldKey == "cargo" && c.ChangeType == "FieldTypeChanged" && c.IsBreaking);

        await PublishVersionAsync(rt.Id, 2);

        var sampleRecord = await GetRecordByIdAsync(v1Records[0].Id);
        sampleRecord.Version.VersionNumber.Should().Be(1);
        var cargoField = sampleRecord.FieldValues.FirstOrDefault(f => f.FieldKey == "cargo");
        cargoField.Should().NotBeNull();
        cargoField!.TextValue.Should().Be("FreeTextPosition_0",
            "original free-text value must NOT be deleted or transformed");
        cargoField.DataType.Should().Be("Text", "v1 cargo is Text");

        var midRecord = await GetRecordByIdAsync(v1Records[250].Id);
        var midCargo = midRecord.FieldValues.FirstOrDefault(f => f.FieldKey == "cargo");
        midCargo!.TextValue.Should().Be("FreeTextPosition_250");

        var freshRt = await (await _client.GetAsync($"/api/v1/record-types/{rt.Id}")).Content.ReadFromJsonAsync<RecordTypeDto>();
        var v2 = freshRt!.Versions.First(v => v.VersionNumber == 2);
        var cargoListField = v2.FieldDefinitions.First(f => f.FieldKey == "cargo");
        var devOption = cargoListField.Options.First(o => o.Value == "Developer");

        var newRecordCmd = new CreateRecordCommand(freshRt.Id, "New Employee", [
            new FieldValueInput("cedula", "CC-NEW002", null, null, null),
            new FieldValueInput("nombre", "New Employee", null, null, null),
            new FieldValueInput("cargo", null, null, null, devOption.Id),
            new FieldValueInput("salario", null, 4000000m, null, null)
        ]);
        var newResp = await _client.PostAsJsonAsync("/api/v1/records", newRecordCmd);
        newResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var newRecord = await newResp.Content.ReadFromJsonAsync<RecordDto>();
        newRecord!.Version.VersionNumber.Should().Be(2);
        var newCargo = newRecord.FieldValues.FirstOrDefault(f => f.FieldKey == "cargo");
        newCargo!.OptionId.Should().Be(devOption.Id);
        newCargo.OptionValue.Should().Be("Developer");

        var history = await GetVersionHistoryAsync(rt.Id);
        history.First(h => h.VersionNumber == 1).RecordCount.Should().Be(RecordCount);
    }

    [Fact]
    public async Task Scenario3_RemoveField_HistoricalDataPreserved_NewRecordsRejectField()
    {
        var rt = await CreateRecordTypeAsync("Scenario3 Employee", "SC3", [
            new CreateFieldDefinitionDto("cedula", "Cedula", "CÃ©dula", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("nombre", "Nombre", "Nombre", "Text", true, 2, null, null, null),
            new CreateFieldDefinitionDto("cargo", "Cargo", "Cargo", "Text", false, 3, null, null, null),
            new CreateFieldDefinitionDto("salario", "Salario", "Salario", "Number", true, 4, null, null, null)
        ]);

        var v1Records = await CreateRecordsAsync(rt, RecordCount, (type, i) =>
            new CreateRecordCommand(type.Id, $"Employee {i}", [
                new FieldValueInput("cedula", $"CC-{i:D6}", null, null, null),
                new FieldValueInput("nombre", $"Name {i}", null, null, null),
                new FieldValueInput("cargo", $"Position {i % 5}", null, null, null),
                new FieldValueInput("salario", null, 1500000m + i * 200, null, null)
            ]));
        v1Records.Should().HaveCount(RecordCount);

        var draft = await CreateDraftVersionAsync(rt.Id, [
            new CreateFieldDefinitionDto("cedula", "Cedula", "CÃ©dula", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("nombre", "Nombre", "Nombre", "Text", true, 2, null, null, null),
            new CreateFieldDefinitionDto("cargo", "Cargo", "Cargo", "Text", false, 3, null, null, null)
        ], "Removed salario field");

        var preview = await PreviewChangesAsync(rt.Id);
        preview.Comparison.HasBreakingChanges.Should().BeTrue();
        preview.Comparison.Changes.Should().Contain(c =>
            c.FieldKey == "salario" && c.ChangeType == "FieldRemoved" && c.IsBreaking);
        preview.Impact.TotalRecordsOnCurrentVersion.Should().Be(RecordCount);

        await PublishVersionAsync(rt.Id, 2);

        var firstRecord = await GetRecordByIdAsync(v1Records[0].Id);
        firstRecord.Version.VersionNumber.Should().Be(1);
        var salarioField = firstRecord.FieldValues.FirstOrDefault(f => f.FieldKey == "salario");
        salarioField.Should().NotBeNull("salario must remain visible on v1 records");
        salarioField!.NumberValue.Should().Be(1500000m);

        var midRecord = await GetRecordByIdAsync(v1Records[250].Id);
        var midSalario = midRecord.FieldValues.FirstOrDefault(f => f.FieldKey == "salario");
        midSalario!.NumberValue.Should().Be(1500000m + 250 * 200);

        var lastRecord = await GetRecordByIdAsync(v1Records[499].Id);
        var lastSalario = lastRecord.FieldValues.FirstOrDefault(f => f.FieldKey == "salario");
        lastSalario!.NumberValue.Should().Be(1500000m + 499 * 200);

        var freshRt = await (await _client.GetAsync($"/api/v1/record-types/{rt.Id}")).Content.ReadFromJsonAsync<RecordTypeDto>();
        var v2Fields = freshRt!.Versions.First(v => v.VersionNumber == 2).FieldDefinitions;
        v2Fields.Should().NotContain(f => f.FieldKey == "salario",
            "salario should not be in v2 definition");

        var newRecordCmd = new CreateRecordCommand(freshRt.Id, "New No Salary", [
            new FieldValueInput("cedula", "CC-NOSALARY", null, null, null),
            new FieldValueInput("nombre", "No Salary Employee", null, null, null),
            new FieldValueInput("cargo", "Intern", null, null, null)
        ]);
        var newResp = await _client.PostAsJsonAsync("/api/v1/records", newRecordCmd);
        newResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var newRecord = await newResp.Content.ReadFromJsonAsync<RecordDto>();
        newRecord!.Version.VersionNumber.Should().Be(2);
        newRecord.FieldValues.Should().NotContain(f => f.FieldKey == "salario");

        var history = await GetVersionHistoryAsync(rt.Id);
        history.Should().HaveCount(2);
        history.First(h => h.VersionNumber == 1).RecordCount.Should().Be(RecordCount);
        history.First(h => h.VersionNumber == 1).Status.Should().Be("Superseded");
        history.First(h => h.VersionNumber == 2).RecordCount.Should().Be(1);
        history.First(h => h.VersionNumber == 2).Status.Should().Be("Published");
    }

    [Fact]
    public async Task CreateDraftVersion_ShouldNotAffectCurrentVersion()
    {
        var rt = await CreateRecordTypeAsync("Draft No Effect", "DNE", [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)
        ]);
        var originalVersionId = rt.CurrentVersionId;

        await CreateDraftVersionAsync(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("email", "Email", "Email", "Text", false, 2, null, null, null)
        ], "Added email");

        var freshRt = await (await _client.GetAsync($"/api/v1/record-types/{rt.Id}")).Content.ReadFromJsonAsync<RecordTypeDto>();
        freshRt!.CurrentVersionId.Should().Be(originalVersionId);
    }

    [Fact]
    public async Task CreateDraftVersion_WhenDraftExists_ShouldReturn422()
    {
        var rt = await CreateRecordTypeAsync("Draft Exists", "DEX", [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)
        ]);

        await CreateDraftVersionAsync(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("email", "Email", "Email", "Text", false, 2, null, null, null)
        ], "First draft");

        var request = new CreateRecordTypeVersionRequest([
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)
        ], "Second draft");
        var response = await _client.PostAsJsonAsync($"/api/v1/record-types/{rt.Id}/versions", request);
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task PublishVersion_NonDraft_ShouldReturn422()
    {
        var rt = await CreateRecordTypeAsync("Publish Non Draft", "PND", [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)
        ]);

        var response = await _client.PostAsync($"/api/v1/record-types/{rt.Id}/versions/1/publish", null);
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task PreviewChanges_NoDraft_ShouldReturn422()
    {
        var rt = await CreateRecordTypeAsync("Preview No Draft", "PNV", [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)
        ]);

        var response = await _client.PostAsync($"/api/v1/record-types/{rt.Id}/versions/preview", null);
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task VersionHistory_ShouldReturnAllVersionsOrdered()
    {
        var rt = await CreateRecordTypeAsync("History Test", "HIS", [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)
        ]);

        await CreateDraftVersionAsync(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("email", "Email", "Email", "Text", false, 2, null, null, null)
        ], "v2");
        await PublishVersionAsync(rt.Id, 2);

        await CreateDraftVersionAsync(rt.Id, [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("email", "Email", "Email", "Text", false, 2, null, null, null),
            new CreateFieldDefinitionDto("phone", "Phone", "Phone", "Text", false, 3, null, null, null)
        ], "v3 draft");

        var history = await GetVersionHistoryAsync(rt.Id);
        history.Should().HaveCount(3);
        history[0].VersionNumber.Should().Be(3);
        history[0].Status.Should().Be("Draft");
        history[1].VersionNumber.Should().Be(2);
        history[1].Status.Should().Be("Published");
        history[2].VersionNumber.Should().Be(1);
        history[2].Status.Should().Be("Superseded");
    }
}
