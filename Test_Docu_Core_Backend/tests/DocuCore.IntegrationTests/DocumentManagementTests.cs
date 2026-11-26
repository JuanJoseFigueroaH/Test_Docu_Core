using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using DocuCore.Application.DTOs;
using DocuCore.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace DocuCore.IntegrationTests;

[Collection("Database")]
public sealed class DocumentManagementTests(DocuCoreWebApplicationFactory factory) : IClassFixture<DocuCoreWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static byte[] CreateMinimalValidPdf()
    {
        var sb = new StringBuilder();
        sb.AppendLine("%PDF-1.4");
        sb.AppendLine("1 0 obj");
        sb.AppendLine("<< /Type /Catalog /Pages 2 0 R >>");
        sb.AppendLine("endobj");
        sb.AppendLine();
        sb.AppendLine("2 0 obj");
        sb.AppendLine("<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        sb.AppendLine("endobj");
        sb.AppendLine();
        sb.AppendLine("3 0 obj");
        sb.AppendLine("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] >>");
        sb.AppendLine("endobj");
        sb.AppendLine();
        sb.AppendLine("xref");
        sb.AppendLine("0 4");
        sb.AppendLine("0000000000 65535 f ");
        sb.AppendLine("0000000012 00000 n ");
        sb.AppendLine("0000000063 00000 n ");
        sb.AppendLine("0000000122 00000 n ");
        sb.AppendLine();
        sb.AppendLine("trailer");
        sb.AppendLine("<< /Size 4 /Root 1 0 R >>");
        sb.AppendLine("startxref");
        sb.AppendLine("197");
        sb.Append("%%EOF");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private async Task<RecordTypeDto> CreateRecordTypeAsync(string name, string prefix)
    {
        var body = new
        {
            Name = name,
            Prefix = prefix,
            Description = "Test type",
            Fields = new[]
            {
                new { FieldKey = "name", Name = "Name", Label = "Name", DataType = "Text", IsRequired = true, DisplayOrder = 1 }
            }
        };
        var response = await _client.PostAsJsonAsync("/api/v1/record-types", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<RecordTypeDto>())!;
    }

    private async Task<RecordDto> CreateRecordAsync(RecordTypeDto recordType)
    {
        var body = new
        {
            RecordTypeId = recordType.Id,
            Title = "Test Record",
            FieldValues = new[]
            {
                new { FieldKey = "name", TextValue = "Test Value" }
            }
        };
        var response = await _client.PostAsJsonAsync("/api/v1/records", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<RecordDto>())!;
    }

    private static MultipartFormDataContent BuildUploadContent(byte[] fileBytes, string fileName = "test.pdf", string? description = null)
    {
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", fileName);
        if (description is not null)
            content.Add(new StringContent(description), "description");
        return content;
    }

    [Fact]
    public async Task Upload_ValidPdf_ShouldReturn201WithMetadata()
    {
        var rt = await CreateRecordTypeAsync("Doc Upload Test", "DUT");
        var record = await CreateRecordAsync(rt);
        byte[] pdfBytes = CreateMinimalValidPdf();

        using var content = BuildUploadContent(pdfBytes, "contract.pdf", "Employment contract");
        var response = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", content);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var doc = await response.Content.ReadFromJsonAsync<DocumentDto>();
        doc.Should().NotBeNull();
        doc!.RecordId.Should().Be(record.Id);
        doc.FileName.Should().Be("contract.pdf");
        doc.ContentType.Should().Be("application/pdf");
        doc.FileSizeBytes.Should().Be(pdfBytes.Length);
        doc.Sha256Hash.Should().NotBeNullOrEmpty();
        doc.StorageStatus.Should().Be("Available");
        doc.Description.Should().Be("Employment contract");
        doc.Status.Should().Be("Pending");

        response.Headers.Location.Should().NotBeNull();
    }

    [Fact]
    public async Task Upload_ShouldComputeCorrectSha256()
    {
        var rt = await CreateRecordTypeAsync("Doc Hash Test", "DHT");
        var record = await CreateRecordAsync(rt);
        byte[] pdfBytes = CreateMinimalValidPdf();
        string expectedHash = Convert.ToHexString(SHA256.HashData(pdfBytes)).ToLowerInvariant();

        using var content = BuildUploadContent(pdfBytes);
        var response = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", content);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var doc = await response.Content.ReadFromJsonAsync<DocumentDto>();
        doc!.Sha256Hash.Should().Be(expectedHash);
    }

    [Fact]
    public async Task Upload_FakePdf_ShouldReturn422()
    {
        var rt = await CreateRecordTypeAsync("Fake PDF Test", "FPT");
        var record = await CreateRecordAsync(rt);

        byte[] fakeBytes = "This is not a PDF file, just plain text renamed to .pdf"u8.ToArray();

        using var content = BuildUploadContent(fakeBytes, "fake.pdf");
        var response = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", content);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("PDF");
    }

    [Fact]
    public async Task Upload_CorruptPdf_ShouldReturn422()
    {
        var rt = await CreateRecordTypeAsync("Corrupt PDF Test", "CPT");
        var record = await CreateRecordAsync(rt);

        byte[] corruptBytes = "%PDF-1.4\nThis is not valid PDF structure after the header"u8.ToArray();

        using var content = BuildUploadContent(corruptBytes, "corrupt.pdf");
        var response = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", content);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("PDF");
    }

    [Fact]
    public async Task Upload_FileTooLarge_ShouldReturn422()
    {
        var rt = await CreateRecordTypeAsync("Size Limit Test", "SLT");
        var record = await CreateRecordAsync(rt);

        byte[] header = CreateMinimalValidPdf();
        byte[] oversized = new byte[20 * 1024 * 1024 + 1]; // 20 MiB + 1
        Array.Copy(header, oversized, header.Length);

        using var content = BuildUploadContent(oversized, "huge.pdf");
        var response = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", content);

        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.UnprocessableEntity,
            HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task Upload_RecordNotFound_ShouldReturn404()
    {
        byte[] pdfBytes = CreateMinimalValidPdf();
        using var content = BuildUploadContent(pdfBytes);
        var response = await _client.PostAsync($"/api/v1/records/{Guid.NewGuid()}/documents", content);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Upload_EmptyFile_ShouldReturn400()
    {
        var rt = await CreateRecordTypeAsync("Empty File Test", "EFT");
        var record = await CreateRecordAsync(rt);

        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent([]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", "empty.pdf");

        var response = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", content);

        response.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Download_AvailableDocument_ShouldReturnFileStream()
    {
        var rt = await CreateRecordTypeAsync("Download Test", "DLT");
        var record = await CreateRecordAsync(rt);
        byte[] pdfBytes = CreateMinimalValidPdf();

        using var uploadContent = BuildUploadContent(pdfBytes, "downloadme.pdf");
        var uploadResponse = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", uploadContent);
        uploadResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var doc = await uploadResponse.Content.ReadFromJsonAsync<DocumentDto>();

        var downloadResponse = await _client.GetAsync(
            $"/api/v1/records/{record.Id}/documents/{doc!.Id}/download");

        downloadResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        downloadResponse.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        downloadResponse.Content.Headers.ContentDisposition.Should().NotBeNull();
        downloadResponse.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");

        byte[] downloadedBytes = await downloadResponse.Content.ReadAsByteArrayAsync();
        downloadedBytes.Should().BeEquivalentTo(pdfBytes, "downloaded content must match uploaded content");
    }

    [Fact]
    public async Task GetDocuments_ShouldReturnOnlyAvailable()
    {
        var rt = await CreateRecordTypeAsync("List Docs Test", "LDT");
        var record = await CreateRecordAsync(rt);
        byte[] pdfBytes = CreateMinimalValidPdf();

        using var c1 = BuildUploadContent(pdfBytes, "doc1.pdf");
        var r1 = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", c1);
        r1.StatusCode.Should().Be(HttpStatusCode.Created);

        using var c2 = BuildUploadContent(pdfBytes, "doc2.pdf");
        var r2 = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", c2);
        r2.StatusCode.Should().Be(HttpStatusCode.Created);

        var listResponse = await _client.GetAsync($"/api/v1/records/{record.Id}/documents");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var docs = await listResponse.Content.ReadFromJsonAsync<List<DocumentDto>>();
        docs.Should().HaveCount(2);
        docs!.Should().OnlyContain(d => d.StorageStatus == "Available");
    }

    [Fact]
    public async Task GetDocumentById_ShouldReturnMetadata()
    {
        var rt = await CreateRecordTypeAsync("Get Doc Test", "GDT");
        var record = await CreateRecordAsync(rt);
        byte[] pdfBytes = CreateMinimalValidPdf();

        using var uploadContent = BuildUploadContent(pdfBytes, "metadata.pdf", "My description");
        var uploadResponse = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", uploadContent);
        var doc = await uploadResponse.Content.ReadFromJsonAsync<DocumentDto>();

        var getResponse = await _client.GetAsync($"/api/v1/records/{record.Id}/documents/{doc!.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await getResponse.Content.ReadFromJsonAsync<DocumentDto>();
        result!.Id.Should().Be(doc.Id);
        result.FileName.Should().Be("metadata.pdf");
        result.Description.Should().Be("My description");
    }

    [Fact]
    public async Task GetDocumentById_NotFound_ShouldReturn404()
    {
        var rt = await CreateRecordTypeAsync("Missing Doc Test", "MDT");
        var record = await CreateRecordAsync(rt);

        var response = await _client.GetAsync($"/api/v1/records/{record.Id}/documents/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Download_NonExistentDocument_ShouldReturn404()
    {
        var rt = await CreateRecordTypeAsync("Missing Download", "MDD");
        var record = await CreateRecordAsync(rt);

        var response = await _client.GetAsync($"/api/v1/records/{record.Id}/documents/{Guid.NewGuid()}/download");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Upload_PathTraversalFileName_ShouldSanitize()
    {
        var rt = await CreateRecordTypeAsync("Path Traversal Test", "PTT");
        var record = await CreateRecordAsync(rt);
        byte[] pdfBytes = CreateMinimalValidPdf();

        using var content = BuildUploadContent(pdfBytes, "../../../etc/passwd.pdf");
        var response = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", content);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var doc = await response.Content.ReadFromJsonAsync<DocumentDto>();
        doc!.FileName.Should().NotContain("..");
        doc.FileName.Should().NotContain("/");
        doc.FileName.Should().NotContain("\\");
    }

    [Fact]
    public async Task Upload_ResponseShouldNotExposeStorageKey()
    {
        var rt = await CreateRecordTypeAsync("No StorageKey Test", "NSK");
        var record = await CreateRecordAsync(rt);
        byte[] pdfBytes = CreateMinimalValidPdf();

        using var content = BuildUploadContent(pdfBytes);
        var response = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", content);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadAsStringAsync();
        json.Should().NotContain("uploads/");
        json.Should().NotContain("temp/");
        json.Should().NotContain("published/");
    }

    [Fact]
    public async Task GetDocuments_RecordNotFound_ShouldReturn404()
    {
        var response = await _client.GetAsync($"/api/v1/records/{Guid.NewGuid()}/documents");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Upload_DifferentContent_ShouldHaveDifferentHashes()
    {
        var rt = await CreateRecordTypeAsync("Hash Diff Test", "HDT");
        var record = await CreateRecordAsync(rt);
        byte[] pdf1 = CreateMinimalValidPdf();

        byte[] pdf2 = [.. pdf1, .. "\n% extra comment"u8.ToArray()];

        using var c1 = BuildUploadContent(pdf1, "doc1.pdf");
        var r1 = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", c1);
        var doc1 = await r1.Content.ReadFromJsonAsync<DocumentDto>();

        using var c2 = BuildUploadContent(pdf2, "doc2.pdf");
        var r2 = await _client.PostAsync($"/api/v1/records/{record.Id}/documents", c2);
        var doc2 = await r2.Content.ReadFromJsonAsync<DocumentDto>();

        doc1!.Sha256Hash.Should().NotBe(doc2!.Sha256Hash);
    }
}
