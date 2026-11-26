using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using DocuCore.Domain.ValueObjects;
using FluentAssertions;
using NSubstitute;
using DomainRecord = DocuCore.Domain.Entities.Record;

namespace DocuCore.UnitTests.Application;

public sealed class DocumentQueryHandlerTests
{
    private readonly IRecordRepository _recordRepository = Substitute.For<IRecordRepository>();
    private readonly IDocumentRepository _documentRepository = Substitute.For<IDocumentRepository>();
    private readonly IFileStorageService _fileStorageService = Substitute.For<IFileStorageService>();

    private static DomainRecord CreateTestRecord()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)]);
        rt.InitializeCounter();
        return DomainRecord.Create(rt.GetCurrentVersion()!.Id, new ConsecutiveCode("TST", 1), "Test Record");
    }

    private static Document CreateAvailableDocument(Guid recordId)
    {
        var doc = Document.Create(recordId, "test.pdf", "application/pdf", 1024, "2026/12/01/abc.pdf",
            "a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2");
        doc.MarkAvailable("2026/12/01/abc.pdf");
        return doc;
    }

    private static Document CreateUploadingDocument(Guid recordId)
    {
        return Document.Create(recordId, "uploading.pdf", "application/pdf", 512, "temp/xyz.pdf",
            "b1c2d3e4f5a6b1c2d3e4f5a6b1c2d3e4f5a6b1c2d3e4f5a6b1c2d3e4f5a6b1c2");
    }

    [Fact]
    public async Task GetRecordDocuments_ShouldReturnOnlyAvailable()
    {
        var record = CreateTestRecord();
        var available = CreateAvailableDocument(record.Id);
        var uploading = CreateUploadingDocument(record.Id);

        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _documentRepository.GetByRecordIdAsync(record.Id, Arg.Any<CancellationToken>())
            .Returns([available, uploading]);

        var handler = new GetRecordDocumentsHandler(_recordRepository, _documentRepository);
        var result = await handler.Handle(new GetRecordDocumentsQuery(record.Id), CancellationToken.None);

        result.Should().HaveCount(1);
        result[0].FileName.Should().Be("test.pdf");
        result[0].StorageStatus.Should().Be("Available");
    }

    [Fact]
    public async Task GetRecordDocuments_RecordNotFound_ShouldThrow()
    {
        _recordRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((DomainRecord?)null);

        var handler = new GetRecordDocumentsHandler(_recordRepository, _documentRepository);
        var act = () => handler.Handle(new GetRecordDocumentsQuery(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetRecordDocuments_NoDocuments_ShouldReturnEmpty()
    {
        var record = CreateTestRecord();
        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _documentRepository.GetByRecordIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns([]);

        var handler = new GetRecordDocumentsHandler(_recordRepository, _documentRepository);
        var result = await handler.Handle(new GetRecordDocumentsQuery(record.Id), CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDocumentById_Available_ShouldReturnDto()
    {
        var record = CreateTestRecord();
        var doc = CreateAvailableDocument(record.Id);

        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _documentRepository.GetByIdAsync(doc.Id, Arg.Any<CancellationToken>()).Returns(doc);

        var handler = new GetDocumentByIdHandler(_recordRepository, _documentRepository);
        var result = await handler.Handle(new GetDocumentByIdQuery(record.Id, doc.Id), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Id.Should().Be(doc.Id);
    }

    [Fact]
    public async Task GetDocumentById_Uploading_ShouldReturnNull()
    {
        var record = CreateTestRecord();
        var doc = CreateUploadingDocument(record.Id);

        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _documentRepository.GetByIdAsync(doc.Id, Arg.Any<CancellationToken>()).Returns(doc);

        var handler = new GetDocumentByIdHandler(_recordRepository, _documentRepository);
        var result = await handler.Handle(new GetDocumentByIdQuery(record.Id, doc.Id), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetDocumentById_WrongRecord_ShouldReturnNull()
    {
        var record = CreateTestRecord();
        var doc = CreateAvailableDocument(Guid.NewGuid()); // different record

        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _documentRepository.GetByIdAsync(doc.Id, Arg.Any<CancellationToken>()).Returns(doc);

        var handler = new GetDocumentByIdHandler(_recordRepository, _documentRepository);
        var result = await handler.Handle(new GetDocumentByIdQuery(record.Id, doc.Id), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetDocumentById_NotFound_ShouldReturnNull()
    {
        var record = CreateTestRecord();
        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _documentRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Document?)null);

        var handler = new GetDocumentByIdHandler(_recordRepository, _documentRepository);
        var result = await handler.Handle(new GetDocumentByIdQuery(record.Id, Guid.NewGuid()), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Download_Available_ShouldReturnStream()
    {
        var record = CreateTestRecord();
        var doc = CreateAvailableDocument(record.Id);
        var fileStream = new MemoryStream([0x25, 0x50, 0x44, 0x46]); // %PDF

        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _documentRepository.GetByIdAsync(doc.Id, Arg.Any<CancellationToken>()).Returns(doc);
        _fileStorageService.GetAsync(doc.StorageKey, Arg.Any<CancellationToken>()).Returns(fileStream);

        var handler = new DownloadDocumentHandler(_recordRepository, _documentRepository, _fileStorageService);
        var result = await handler.Handle(new DownloadDocumentQuery(record.Id, doc.Id), CancellationToken.None);

        result.Should().NotBeNull();
        result.FileStream.Should().BeSameAs(fileStream);
        result.ContentType.Should().Be("application/pdf");
        result.FileName.Should().Be("test.pdf");
        result.FileSizeBytes.Should().Be(1024);
    }

    [Fact]
    public async Task Download_NotAvailable_ShouldThrow()
    {
        var record = CreateTestRecord();
        var doc = CreateUploadingDocument(record.Id); // StorageStatus.Uploading

        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _documentRepository.GetByIdAsync(doc.Id, Arg.Any<CancellationToken>()).Returns(doc);

        var handler = new DownloadDocumentHandler(_recordRepository, _documentRepository, _fileStorageService);
        var act = () => handler.Handle(new DownloadDocumentQuery(record.Id, doc.Id), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().WithMessage("*not available*");
    }

    [Fact]
    public async Task Download_RecordNotFound_ShouldThrow()
    {
        _recordRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((DomainRecord?)null);

        var handler = new DownloadDocumentHandler(_recordRepository, _documentRepository, _fileStorageService);
        var act = () => handler.Handle(new DownloadDocumentQuery(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Download_DocumentNotFound_ShouldThrow()
    {
        var record = CreateTestRecord();
        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _documentRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Document?)null);

        var handler = new DownloadDocumentHandler(_recordRepository, _documentRepository, _fileStorageService);
        var act = () => handler.Handle(new DownloadDocumentQuery(record.Id, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Download_WrongRecord_ShouldThrow()
    {
        var record = CreateTestRecord();
        var doc = CreateAvailableDocument(Guid.NewGuid()); // different record

        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _documentRepository.GetByIdAsync(doc.Id, Arg.Any<CancellationToken>()).Returns(doc);

        var handler = new DownloadDocumentHandler(_recordRepository, _documentRepository, _fileStorageService);
        var act = () => handler.Handle(new DownloadDocumentQuery(record.Id, doc.Id), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }
}
