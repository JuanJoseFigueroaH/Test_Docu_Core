using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocuCore.Application.Commands;
using DocuCore.Application.Common;
using DocuCore.Application.DTOs;
using DocuCore.Application.Queries;
using DocuCore.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace DocuCore.IntegrationTests;

[Collection("Database")]
public sealed class AdvancedSearchTests : IClassFixture<DocuCoreWebApplicationFactory>, IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private static readonly string[] DevAndQaDepts = ["Developer", "QA"];
    private static readonly SemaphoreSlim SeedLock = new(1, 1);
    private static bool s_seeded;
    private static Guid s_recordTypeId;
    private static Guid s_listOptionDevId;
    private static Guid s_listOptionQaId;
    private static Guid s_listOptionMgrId;

    private readonly HttpClient _client;
    private readonly DocuCoreWebApplicationFactory _factory;

    public AdvancedSearchTests(DocuCoreWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await SeedLock.WaitAsync();
        try
        {
            if (s_seeded) return;
            await SeedDataAsync();
            s_seeded = true;
        }
        finally
        {
            SeedLock.Release();
        }
    }

    private async Task SeedDataAsync()
    {
        var createTypeCmd = new CreateRecordTypeCommand(
            "Search Test Type", "SRC", "Type for advanced search tests",
            [
                new CreateFieldDefinitionDto("full_name", "FullName", "Full Name", "Text", true, 1, null, null, null),
                new CreateFieldDefinitionDto("salary", "Salary", "Salary", "Number", false, 2, null, null, null),
                new CreateFieldDefinitionDto("hire_date", "HireDate", "Hire Date", "Date", false, 3, null, null, null),
                new CreateFieldDefinitionDto("is_active", "IsActive", "Is Active", "Boolean", false, 4, null, null, null),
                new CreateFieldDefinitionDto("department", "Department", "Department", "List", false, 5, null, null,
                    [new FieldOptionInputDto("Developer", 1), new FieldOptionInputDto("QA", 2), new FieldOptionInputDto("Manager", 3)])
            ]);

        var typeResp = await _client.PostAsJsonAsync("/api/v1/record-types", createTypeCmd);
        typeResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var recordType = await typeResp.Content.ReadFromJsonAsync<RecordTypeDto>(JsonOpts);
        s_recordTypeId = recordType!.Id;

        var version = recordType.Versions.First(v => v.IsActive);
        var deptField = version.FieldDefinitions.First(f => f.FieldKey == "department");
        s_listOptionDevId = deptField.Options.First(o => o.Value == "Developer").Id;
        s_listOptionQaId = deptField.Options.First(o => o.Value == "QA").Id;
        s_listOptionMgrId = deptField.Options.First(o => o.Value == "Manager").Id;

        var seedData = new (string Name, decimal Salary, DateTime HireDate, bool IsActive, Guid DeptId, string Title)[]
        {
            ("Alice Johnson", 8000000m, new(2020, 1, 15), true, s_listOptionDevId, "Rec Alice"),
            ("Bob Smith", 5500000m, new(2019, 6, 20), true, s_listOptionDevId, "Rec Bob"),
            ("Charlie Brown", 4000000m, new(2021, 3, 10), false, s_listOptionQaId, "Rec Charlie"),
            ("Diana Prince", 12000000m, new(2018, 11, 5), true, s_listOptionMgrId, "Rec Diana"),
            ("Eve Torres", 6500000m, new(2020, 7, 1), true, s_listOptionDevId, "Rec Eve"),
            ("Frank Castle", 7000000m, new(2022, 2, 28), false, s_listOptionQaId, "Rec Frank"),
            ("Grace Lee", 9000000m, new(2017, 9, 15), true, s_listOptionMgrId, "Rec Grace"),
            ("Hank Pym", 3500000m, new(2023, 1, 1), true, s_listOptionDevId, "Rec Hank"),
            ("Ivy Chen", 5000000m, new(2021, 8, 20), false, s_listOptionQaId, "Rec Ivy"),
            ("Jack Ryan", 11000000m, new(2019, 4, 10), true, s_listOptionMgrId, "Rec Jack"),
            ("Karen Page", 4500000m, new(2022, 12, 1), true, s_listOptionDevId, "Rec Karen"),
            ("Leo Fitz", 7500000m, new(2020, 5, 15), false, s_listOptionDevId, "Rec Leo"),
            ("Mia Wallace", 6000000m, new(2021, 11, 30), true, s_listOptionQaId, "Rec Mia"),
            ("Nick Fury", 15000000m, new(2015, 1, 1), true, s_listOptionMgrId, "Rec Nick"),
            ("Olivia Pope", 10000000m, new(2018, 6, 15), true, s_listOptionDevId, "Rec Olivia"),
        };

        foreach (var (name, salary, hireDate, isActive, deptId, title) in seedData)
        {
            var cmd = new CreateRecordCommand(s_recordTypeId, title,
            [
                new FieldValueInput("full_name", name, null, null, null),
                new FieldValueInput("salary", null, salary, null, null),
                new FieldValueInput("hire_date", null, null, hireDate, null),
                new FieldValueInput("is_active", isActive.ToString().ToLowerInvariant(), null, null, null),
                new FieldValueInput("department", null, null, null, deptId)
            ]);

            var resp = await _client.PostAsJsonAsync("/api/v1/records", cmd);
            resp.StatusCode.Should().Be(HttpStatusCode.Created,
                $"Failed to create record '{title}': {await resp.Content.ReadAsStringAsync()}");
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<PagedResult<RecordSummaryDto>> SearchAsync(SearchRecordsQuery query)
    {
        var resp = await _client.PostAsJsonAsync("/api/v1/records/search", query);
        resp.StatusCode.Should().Be(HttpStatusCode.OK,
            $"Search failed: {await resp.Content.ReadAsStringAsync()}");
        return (await resp.Content.ReadFromJsonAsync<PagedResult<RecordSummaryDto>>(JsonOpts))!;
    }

    [Fact]
    public async Task TextFilter_Eq_ShouldMatchExactValue()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("full_name", "eq", "Alice Johnson")],
            null, 1, 20));

        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle(r => r.Title == "Rec Alice");
    }

    [Fact]
    public async Task TextFilter_Contains_ShouldMatchPartialValue()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("full_name", "contains", "John")],
            null, 1, 20));

        result.TotalCount.Should().Be(1);
        result.Items[0].Title.Should().Be("Rec Alice");
    }

    [Fact]
    public async Task TextFilter_Ne_ShouldExcludeValue()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("full_name", "ne", "Alice Johnson")],
            null, 1, 100));

        result.TotalCount.Should().Be(14);
        result.Items.Should().NotContain(r => r.Title == "Rec Alice");
    }

    [Fact]
    public async Task NumberFilter_Gt_ShouldReturnHigherValues()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("salary", "gt", 10000000)],
            null, 1, 20));

        result.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task NumberFilter_Between_ShouldReturnRange()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("salary", "between", 5000000, 7000000)],
            null, 1, 20));

        result.TotalCount.Should().Be(5);
    }

    [Fact]
    public async Task NumberFilter_Lte_ShouldIncludeBoundary()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("salary", "lte", 4000000)],
            null, 1, 20));

        result.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task DateFilter_Gt_ShouldReturnLaterDates()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("hire_date", "gt", "2022-01-01")],
            null, 1, 20));

        result.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task DateFilter_Between_ShouldReturnRange()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("hire_date", "between", "2020-01-01", "2020-12-31")],
            null, 1, 20));

        result.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task ListFilter_Eq_ShouldMatchByOptionValue()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("department", "eq", "Manager")],
            null, 1, 20));

        result.TotalCount.Should().Be(4);
    }

    [Fact]
    public async Task ListFilter_In_ShouldMatchMultipleOptions()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("department", "in", DevAndQaDepts)],
            null, 1, 100));

        result.TotalCount.Should().Be(11);
    }

    [Fact]
    public async Task MultipleFilters_ShouldCombineWithAnd()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [
                new SearchFilter("department", "eq", "Developer"),
                new SearchFilter("salary", "gt", 5000000)
            ],
            null, 1, 20));

        result.TotalCount.Should().Be(5);
    }

    [Fact]
    public async Task TwoFiltersWithNumericSort_KeyPerformanceScenario()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [
                new SearchFilter("department", "eq", "Developer"),
                new SearchFilter("salary", "gt", 5000000)
            ],
            new SearchSort("salary", "desc"),
            1, 20));

        result.TotalCount.Should().Be(5);
        var titles = result.Items.Select(r => r.Title).ToList();
        titles.Should().Equal("Rec Olivia", "Rec Alice", "Rec Leo", "Rec Eve", "Rec Bob");
    }

    [Fact]
    public async Task Sort_NumericAscending_ShouldOrderCorrectly()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null,
            new SearchSort("salary", "asc"),
            1, 5));

        result.Items.Should().HaveCount(5);
        result.Items[0].Title.Should().Be("Rec Hank");
        result.Items[1].Title.Should().Be("Rec Charlie");
    }

    [Fact]
    public async Task Sort_NumericDescending_ShouldOrderCorrectly()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null,
            new SearchSort("salary", "desc"),
            1, 3));

        result.Items[0].Title.Should().Be("Rec Nick");
        result.Items[1].Title.Should().Be("Rec Diana");
        result.Items[2].Title.Should().Be("Rec Jack");
    }

    [Fact]
    public async Task Sort_DateAscending_ShouldOrderChronologically()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null,
            new SearchSort("hire_date", "asc"),
            1, 3));

        result.Items[0].Title.Should().Be("Rec Nick");
        result.Items[1].Title.Should().Be("Rec Grace");
        result.Items[2].Title.Should().Be("Rec Olivia");
    }

    [Fact]
    public async Task Sort_StaticField_Title_ShouldWork()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null,
            new SearchSort("title", "asc"),
            1, 3));

        result.Items[0].Title.Should().Be("Rec Alice");
        result.Items[1].Title.Should().Be("Rec Bob");
        result.Items[2].Title.Should().Be("Rec Charlie");
    }

    [Fact]
    public async Task Pagination_ShouldReturnCorrectPage()
    {
        var page1 = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null,
            new SearchSort("salary", "asc"),
            1, 5));

        var page2 = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null,
            new SearchSort("salary", "asc"),
            2, 5));

        page1.TotalCount.Should().Be(15);
        page2.TotalCount.Should().Be(15);
        page1.Items.Should().HaveCount(5);
        page2.Items.Should().HaveCount(5);

        var page1Ids = page1.Items.Select(r => r.Id).ToHashSet();
        var page2Ids = page2.Items.Select(r => r.Id).ToHashSet();
        page1Ids.Overlaps(page2Ids).Should().BeFalse();
    }

    [Fact]
    public async Task Pagination_LastPage_ShouldReturnRemainingItems()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null, null, 2, 10));

        result.TotalCount.Should().Be(15);
        result.Items.Should().HaveCount(5); // 15 - 10 = 5 remaining
    }

    [Fact]
    public async Task Pagination_BeyondLastPage_ShouldReturnEmpty()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null, null, 100, 20));

        result.TotalCount.Should().Be(15);
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task TotalCount_ShouldBeConsistentWithFilteredResults()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("salary", "gte", 10000000)],
            null, 1, 2));

        result.TotalCount.Should().Be(4);
        result.Items.Should().HaveCount(2); // pageSize = 2
        result.TotalPages.Should().Be(2);
    }

    [Fact]
    public async Task SearchResults_ShouldIncludeRecordTypeNameAndPrefix()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null, null, 1, 5));

        result.Items.Should().AllSatisfy(r =>
        {
            r.RecordTypeName.Should().Be("Search Test Type");
            r.Prefix.Should().Be("SRC");
        });
    }

    [Fact]
    public async Task SqlInjection_InFilterValue_ShouldBeParameterized()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("full_name", "eq", "'; DROP TABLE Records; --")],
            null, 1, 20));

        result.TotalCount.Should().Be(0);
        result.Items.Should().BeEmpty();

        var verify = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null, null, 1, 1));
        verify.TotalCount.Should().Be(15);
    }

    [Fact]
    public async Task SqlInjection_InSortFieldKey_ShouldNotExecute()
    {
        var resp = await _client.PostAsJsonAsync("/api/v1/records/search",
            new SearchRecordsQuery(
                s_recordTypeId, null,
                new SearchSort("salary; DROP TABLE Records; --", "asc"),
                1, 20));

        var verify = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null, null, 1, 1));
        verify.TotalCount.Should().Be(15);
    }

    [Fact]
    public async Task InvalidOperator_ShouldReturnBadRequest()
    {
        var resp = await _client.PostAsJsonAsync("/api/v1/records/search",
            new SearchRecordsQuery(
                s_recordTypeId,
                [new SearchFilter("salary", "INVALID_OP", 5000)],
                null, 1, 20));

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task MissingRecordTypeId_ShouldReturnBadRequest()
    {
        var resp = await _client.PostAsJsonAsync("/api/v1/records/search",
            new SearchRecordsQuery(
                Guid.Empty,
                null, null, 1, 20));

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PageSizeExceedsMax_ShouldReturnBadRequest()
    {
        var resp = await _client.PostAsJsonAsync("/api/v1/records/search",
            new SearchRecordsQuery(
                s_recordTypeId, null, null, 1, 200));

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task TooManyFilters_ShouldReturnBadRequest()
    {
        var filters = Enumerable.Range(0, 11)
            .Select(i => new SearchFilter("full_name", "eq", $"Val{i}"))
            .ToList();

        var resp = await _client.PostAsJsonAsync("/api/v1/records/search",
            new SearchRecordsQuery(s_recordTypeId, filters, null, 1, 20));

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Filter_UnknownField_ShouldReturnEmptyResults()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId,
            [new SearchFilter("nonexistent-field", "eq", "anything")],
            null, 1, 20));

        result.TotalCount.Should().Be(0);
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task NoFilters_ShouldReturnAllRecordsForType()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null, null, 1, 100));

        result.TotalCount.Should().Be(15);
    }

    [Fact]
    public async Task DeterministicOrder_ShouldBeConsistentAcrossPages()
    {
        var allPage1 = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null,
            new SearchSort("salary", "asc"),
            1, 15));

        var page1 = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null,
            new SearchSort("salary", "asc"),
            1, 5));

        var page2 = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null,
            new SearchSort("salary", "asc"),
            2, 5));

        var page3 = await SearchAsync(new SearchRecordsQuery(
            s_recordTypeId, null,
            new SearchSort("salary", "asc"),
            3, 5));

        var paginatedIds = page1.Items.Concat(page2.Items).Concat(page3.Items)
            .Select(r => r.Id).ToList();
        var fullIds = allPage1.Items.Select(r => r.Id).ToList();

        paginatedIds.Should().Equal(fullIds,
            "Paginated results should be identical to full results when using same sort");
    }

    [Fact]
    public async Task NonExistentRecordType_ShouldReturnEmptyResults()
    {
        var result = await SearchAsync(new SearchRecordsQuery(
            Guid.NewGuid(), null, null, 1, 20));

        result.TotalCount.Should().Be(0);
        result.Items.Should().BeEmpty();
    }
}
