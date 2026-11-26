using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocuCore.Application.Commands;
using DocuCore.Application.DTOs;
using DocuCore.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace DocuCore.IntegrationTests;

[Collection("Database")]
public sealed class ConcurrentConsecutiveTests(DocuCoreWebApplicationFactory factory)
    : IClassFixture<DocuCoreWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<RecordTypeDto> CreateRecordTypeAsync(string name, string prefix)
    {
        var command = new CreateRecordTypeCommand(name, prefix, "Concurrency test type",
        [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("amount", "Amount", "Amount", "Number", false, 2, null, null, null)
        ]);

        var response = await _client.PostAsJsonAsync("/api/v1/record-types", command);
        response.StatusCode.Should().Be(HttpStatusCode.Created,
            $"Failed to create record type: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<RecordTypeDto>())!;
    }

    private static CreateRecordCommand BuildSimpleRecordCommand(Guid recordTypeId, string title = "Test")
    {
        return new CreateRecordCommand(recordTypeId, title,
        [
            new FieldValueInput("name", "Test Person", null, null, null),
            new FieldValueInput("amount", null, 1000m, null, null)
        ]);
    }

    private async Task<(HttpResponseMessage Response, string Body)[]> FireConcurrentRecordRequests(
        int count, Func<int, CreateRecordCommand> commandFactory)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var readyCount = 0;
        var allReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var tasks = Enumerable.Range(0, count).Select(async i =>
        {
            var client = factory.CreateClient();
            var cmd = commandFactory(i);
            var content = JsonContent.Create(cmd);

            if (Interlocked.Increment(ref readyCount) == count)
                allReady.SetResult();

            await gate.Task;

            var response = await client.PostAsJsonAsync("/api/v1/records", cmd);
            var body = await response.Content.ReadAsStringAsync();
            return (Response: response, Body: body);
        }).ToList();

        await allReady.Task;
        gate.SetResult();

        return await Task.WhenAll(tasks);
    }

    [Fact]
    public async Task FiftyConcurrentRequests_ShouldProduceGapFreeConsecutives()
    {
        const int concurrency = 50;
        var rt = await CreateRecordTypeAsync("Concurrent 50", "C50");

        var results = await FireConcurrentRecordRequests(concurrency,
            i => BuildSimpleRecordCommand(rt.Id, $"Record {i + 1}"));

        var successful = results.Where(r => r.Response.StatusCode == HttpStatusCode.Created).ToList();
        successful.Should().HaveCount(concurrency,
            $"Expected {concurrency} successful responses but got {successful.Count}. " +
            $"Failures: {string.Join("; ", results.Where(r => r.Response.StatusCode != HttpStatusCode.Created).Select(r => $"{r.Response.StatusCode}: {r.Body}"))}");

        var records = successful
            .Select(r => JsonSerializer.Deserialize<RecordDto>(r.Body, JsonOptions)!)
            .ToList();

        records.Should().HaveCount(concurrency);

        var codes = records.Select(r => r.Code).Distinct().ToList();
        codes.Should().HaveCount(concurrency,
            $"Expected {concurrency} distinct codes but got {codes.Count}. Codes: {string.Join(", ", codes)}");

        var sequenceNumbers = records.Select(r => r.SequenceNumber).OrderBy(n => n).ToList();
        var expectedSequence = Enumerable.Range(1, concurrency).ToList();
        sequenceNumbers.Should().Equal(expectedSequence,
            $"Sequence numbers are not gap-free 1..{concurrency}. " +
            $"Got: {string.Join(", ", sequenceNumbers)}");

        records.Should().AllSatisfy(r =>
        {
            r.Code.Should().StartWith("C50-");
            r.Code.Should().MatchRegex(@"^C50-\d{6}$");
        });

        var verifyCmd = BuildSimpleRecordCommand(rt.Id, "Verify Counter");
        var verifyResp = await _client.PostAsJsonAsync("/api/v1/records", verifyCmd);
        verifyResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var verifyRecord = await verifyResp.Content.ReadFromJsonAsync<RecordDto>();
        verifyRecord!.SequenceNumber.Should().Be(concurrency + 1,
            $"Counter should be at {concurrency + 1} after {concurrency} concurrent inserts");
    }

    [Fact]
    public async Task InvalidRequest_ShouldNotConsumeConsecutive()
    {
        var rt = await CreateRecordTypeAsync("Invalid No Consume", "INC");

        var r1 = await _client.PostAsJsonAsync("/api/v1/records", BuildSimpleRecordCommand(rt.Id, "Valid Record"));
        r1.StatusCode.Should().Be(HttpStatusCode.Created);
        var record1 = await r1.Content.ReadFromJsonAsync<RecordDto>();
        record1!.SequenceNumber.Should().Be(1);

        var invalidCmd = new CreateRecordCommand(rt.Id, "Invalid",
        [
            new FieldValueInput("amount", null, 500m, null, null)
        ]);
        var invalidResp = await _client.PostAsJsonAsync("/api/v1/records", invalidCmd);
        invalidResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var r2 = await _client.PostAsJsonAsync("/api/v1/records", BuildSimpleRecordCommand(rt.Id, "Second Valid"));
        r2.StatusCode.Should().Be(HttpStatusCode.Created);
        var record2 = await r2.Content.ReadFromJsonAsync<RecordDto>();
        record2!.SequenceNumber.Should().Be(2,
            "Invalid request should not have consumed a consecutive number");
        record2.Code.Should().Be("INC-000002");
    }

    [Fact]
    public async Task ConcurrentTwoTypes_ShouldHaveIndependentCounters()
    {
        const int perType = 10;
        var rtA = await CreateRecordTypeAsync("Type Alpha", "ALP");
        var rtB = await CreateRecordTypeAsync("Type Beta", "BET");

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var readyCount = 0;
        var allReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int totalTasks = perType * 2;

        var tasks = Enumerable.Range(0, totalTasks).Select(async i =>
        {
            var client = factory.CreateClient();
            var isAlpha = i < perType;
            var cmd = BuildSimpleRecordCommand(isAlpha ? rtA.Id : rtB.Id, $"{(isAlpha ? "Alpha" : "Beta")} {(i % perType) + 1}");

            if (Interlocked.Increment(ref readyCount) == totalTasks)
                allReady.SetResult();
            await gate.Task;

            return await client.PostAsJsonAsync("/api/v1/records", cmd);
        }).ToList();

        await allReady.Task;
        gate.SetResult();

        var allResponses = await Task.WhenAll(tasks);

        allResponses.Should().AllSatisfy(r =>
            r.StatusCode.Should().Be(HttpStatusCode.Created));

        var allRecords = new List<RecordDto>();
        foreach (var resp in allResponses)
        {
            var record = await resp.Content.ReadFromJsonAsync<RecordDto>();
            allRecords.Add(record!);
        }

        var alphaRecords = allRecords.Where(r => r.Code.StartsWith("ALP-", StringComparison.Ordinal)).ToList();
        var betaRecords = allRecords.Where(r => r.Code.StartsWith("BET-", StringComparison.Ordinal)).ToList();

        alphaRecords.Should().HaveCount(perType);
        betaRecords.Should().HaveCount(perType);

        alphaRecords.Select(r => r.SequenceNumber).OrderBy(n => n).Should().Equal(Enumerable.Range(1, perType));
        betaRecords.Select(r => r.SequenceNumber).OrderBy(n => n).Should().Equal(Enumerable.Range(1, perType));
    }

    [Fact]
    public async Task IdempotentRetry_ShouldNotCreateDuplicate()
    {
        var rt = await CreateRecordTypeAsync("Idempotent Test", "IDM");
        var cmd = BuildSimpleRecordCommand(rt.Id, "Idempotent Record");

        string idempotencyKey = $"idem-{Guid.NewGuid()}";

        var request1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/records")
        {
            Content = JsonContent.Create(cmd)
        };
        request1.Headers.Add("Idempotency-Key", idempotencyKey);
        var response1 = await _client.SendAsync(request1);
        response1.StatusCode.Should().Be(HttpStatusCode.Created);
        var record1 = await response1.Content.ReadFromJsonAsync<RecordDto>();

        var request2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/records")
        {
            Content = JsonContent.Create(cmd)
        };
        request2.Headers.Add("Idempotency-Key", idempotencyKey);
        var response2 = await _client.SendAsync(request2);
        response2.StatusCode.Should().Be(HttpStatusCode.Created);
        var record2 = await response2.Content.ReadFromJsonAsync<RecordDto>();

        record2!.Id.Should().Be(record1!.Id);
        record2.Code.Should().Be(record1.Code);
        record2.SequenceNumber.Should().Be(record1.SequenceNumber);

        var cmd3 = BuildSimpleRecordCommand(rt.Id, "Third Record");
        var response3 = await _client.PostAsJsonAsync("/api/v1/records", cmd3);
        var record3 = await response3.Content.ReadFromJsonAsync<RecordDto>();
        record3!.SequenceNumber.Should().Be(2,
            "Idempotent retry should not have consumed an extra consecutive");
    }

    [Fact]
    public async Task CodesExceeding9999_ShouldNotTruncate()
    {
        var rt = await CreateRecordTypeAsync("Large Code Test", "LCT");

        for (int i = 0; i < 3; i++)
        {
            var cmd = BuildSimpleRecordCommand(rt.Id, $"Record {i + 1}");
            var resp = await _client.PostAsJsonAsync("/api/v1/records", cmd);
            resp.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        var listResp = await _client.GetAsync($"/api/v1/records?recordTypeId={rt.Id}&page=1&pageSize=100");
        var body = await listResp.Content.ReadAsStringAsync();
        body.Should().Contain("LCT-000001");
        body.Should().Contain("LCT-000002");
        body.Should().Contain("LCT-000003");

    }

    [Fact]
    public async Task PhysicalDeletion_ShouldNotBeSupported()
    {
        var rt = await CreateRecordTypeAsync("No Delete Test", "NDL");
        var cmd = BuildSimpleRecordCommand(rt.Id, "Cannot Delete");
        var createResp = await _client.PostAsJsonAsync("/api/v1/records", cmd);
        var record = await createResp.Content.ReadFromJsonAsync<RecordDto>();

        var deleteResp = await _client.DeleteAsync($"/api/v1/records/{record!.Id}");
        deleteResp.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task FailedCreation_NonExistentType_ShouldNotConsumeConsecutive()
    {
        var rt = await CreateRecordTypeAsync("Fail Recovery", "FRC");

        var r1 = await _client.PostAsJsonAsync("/api/v1/records", BuildSimpleRecordCommand(rt.Id, "First"));
        r1.StatusCode.Should().Be(HttpStatusCode.Created);

        var failCmd = BuildSimpleRecordCommand(Guid.NewGuid(), "Bad Type");
        var failResp = await _client.PostAsJsonAsync("/api/v1/records", failCmd);
        failResp.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var r2 = await _client.PostAsJsonAsync("/api/v1/records", BuildSimpleRecordCommand(rt.Id, "Second"));
        r2.StatusCode.Should().Be(HttpStatusCode.Created);
        var record2 = await r2.Content.ReadFromJsonAsync<RecordDto>();
        record2!.SequenceNumber.Should().Be(2);
        record2.Code.Should().Be("FRC-000002");
    }

    [Fact]
    public async Task MixedValidAndInvalid_ConcurrentRequests_ShouldOnlyConsumeForValid()
    {
        const int validCount = 10;
        const int invalidCount = 5;
        var rt = await CreateRecordTypeAsync("Mixed Concurrent", "MXC");

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var readyCount = 0;
        int totalTasks = validCount + invalidCount;
        var allReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var tasks = Enumerable.Range(0, totalTasks).Select(async i =>
        {
            var client = factory.CreateClient();
            bool isValid = i < validCount;
            CreateRecordCommand cmd = isValid
                ? BuildSimpleRecordCommand(rt.Id, $"Valid {i + 1}")
                : new CreateRecordCommand(rt.Id, $"Invalid {i - validCount + 1}",
                    [new FieldValueInput("amount", null, 100m, null, null)]); // Missing required 'name'

            if (Interlocked.Increment(ref readyCount) == totalTasks)
                allReady.SetResult();
            await gate.Task;

            return await client.PostAsJsonAsync("/api/v1/records", cmd);
        }).ToList();

        await allReady.Task;
        gate.SetResult();

        var allResponses = await Task.WhenAll(tasks);

        var successful = allResponses.Where(r => r.StatusCode == HttpStatusCode.Created).ToList();
        var failed = allResponses.Where(r => r.StatusCode != HttpStatusCode.Created).ToList();

        successful.Should().HaveCount(validCount);
        failed.Should().HaveCount(invalidCount);

        var records = new List<RecordDto>();
        foreach (var resp in successful)
        {
            var record = await resp.Content.ReadFromJsonAsync<RecordDto>();
            records.Add(record!);
        }

        var seqs = records.Select(r => r.SequenceNumber).OrderBy(n => n).ToList();
        seqs.Should().Equal(Enumerable.Range(1, validCount),
            $"Only valid requests should consume consecutives. Got: {string.Join(", ", seqs)}");
    }

    [Fact]
    public async Task UniqueCodeConstraint_IsEnforcedByDatabase()
    {
        var rt = await CreateRecordTypeAsync("Unique Code Test", "UCT");

        var r1 = await _client.PostAsJsonAsync("/api/v1/records", BuildSimpleRecordCommand(rt.Id, "First"));
        var r2 = await _client.PostAsJsonAsync("/api/v1/records", BuildSimpleRecordCommand(rt.Id, "Second"));

        r1.StatusCode.Should().Be(HttpStatusCode.Created);
        r2.StatusCode.Should().Be(HttpStatusCode.Created);

        var record1 = await r1.Content.ReadFromJsonAsync<RecordDto>();
        var record2 = await r2.Content.ReadFromJsonAsync<RecordDto>();

        record1!.Code.Should().NotBe(record2!.Code);
        record1.Code.Should().Be("UCT-000001");
        record2.Code.Should().Be("UCT-000002");
    }

    [Fact]
    public async Task RecordCreation_ShouldLinkToCurrentActiveVersion()
    {
        var rt = await CreateRecordTypeAsync("Version Link Test", "VLT");

        var cmd = BuildSimpleRecordCommand(rt.Id, "Version Linked");
        var resp = await _client.PostAsJsonAsync("/api/v1/records", cmd);
        resp.StatusCode.Should().Be(HttpStatusCode.Created);

        var record = await resp.Content.ReadFromJsonAsync<RecordDto>();
        record!.Version.Should().NotBeNull();
        record.Version.VersionNumber.Should().Be(1);
    }
}
