using DocuCore.Application.Commands;
using DocuCore.Application.Handlers;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using DocuCore.Domain.ValueObjects;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using DomainRecord = DocuCore.Domain.Entities.Record;

namespace DocuCore.UnitTests.Application;

public sealed class UploadDocumentHandlerTests
{
    private readonly IRecordRepository _recordRepository = Substitute.For<IRecordRepository>();
    private readonly IDocumentRepository _documentRepository = Substitute.For<IDocumentRepository>();
    private readonly IFileStorageService _fileStorageService = Substitute.For<IFileStorageService>();
    private readonly IPdfValidator _pdfValidator = Substitute.For<IPdfValidator>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ILogger<UploadDocumentHandler> _logger = Substitute.For<ILogger<UploadDocumentHandler>>();
    private readonly UploadDocumentHandler _handler;

    public UploadDocumentHandlerTests()
    {
        _handler = new UploadDocumentHandler(
            _recordRepository, _documentRepository, _fileStorageService,
            _pdfValidator, _unitOfWork, _logger);
    }

    private static DomainRecord CreateTestRecord()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)]);
        rt.InitializeCounter();
        return DomainRecord.Create(rt.GetCurrentVersion()!.Id, new ConsecutiveCode("TST", 1), "Test Record");
    }

    private static MemoryStream CreateFakeStream(int size = 1024)
    {
        return new MemoryStream(new byte[size]);
    }

    private static UploadDocumentCommand CreateValidCommand(Guid recordId, int size = 1024)
    {
        return new UploadDocumentCommand(recordId, "test.pdf", "application/pdf", size, CreateFakeStream(size), "desc");
    }

    [Fact]
    public async Task Handle_ValidPdf_ShouldUploadAndReturnDto()
    {
        var record = CreateTestRecord();
        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _pdfValidator.Validate(Arg.Any<Stream>()).Returns(PdfValidationResult.Valid());
        _fileStorageService.SaveToTempAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>()).Returns("temp123.pdf");
        _fileStorageService.PublishAsync("temp123.pdf", Arg.Any<CancellationToken>()).Returns("2026/12/01/temp123.pdf");
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var command = CreateValidCommand(record.Id);
        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.RecordId.Should().Be(record.Id);
        result.FileName.Should().Be("test.pdf");
        result.ContentType.Should().Be("application/pdf");
        result.Sha256Hash.Should().NotBeNullOrEmpty();
        result.StorageStatus.Should().Be("Available");

        await _documentRepository.Received(1).AddAsync(Arg.Any<Document>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>()); // 1st: DB commit, 2nd: publish status
    }

    [Fact]
    public async Task Handle_RecordNotFound_ShouldThrow()
    {
        _recordRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((DomainRecord?)null);

        var command = CreateValidCommand(Guid.NewGuid());
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Handle_EmptyFile_ShouldThrow()
    {
        var record = CreateTestRecord();
        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);

        var command = new UploadDocumentCommand(record.Id, "test.pdf", "application/pdf", 0, CreateFakeStream(0), null);
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().WithMessage("*empty*");
    }

    [Fact]
    public async Task Handle_FileTooLarge_ShouldThrow()
    {
        var record = CreateTestRecord();
        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);

        long tooLarge = 21 * 1024 * 1024; // 21 MiB
        var command = new UploadDocumentCommand(record.Id, "big.pdf", "application/pdf", tooLarge, CreateFakeStream(100), null);
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().WithMessage("*exceeds*20 MiB*");
    }

    [Fact]
    public async Task Handle_InvalidPdf_ShouldThrow()
    {
        var record = CreateTestRecord();
        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _pdfValidator.Validate(Arg.Any<Stream>()).Returns(PdfValidationResult.Invalid("Not a PDF file"));

        var command = CreateValidCommand(record.Id);
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().WithMessage("*Invalid PDF*Not a PDF*");
    }

    [Fact]
    public async Task Handle_PublishFails_ShouldMarkDocumentFailed()
    {
        var record = CreateTestRecord();
        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _pdfValidator.Validate(Arg.Any<Stream>()).Returns(PdfValidationResult.Valid());
        _fileStorageService.SaveToTempAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>()).Returns("temp123.pdf");
        _fileStorageService.PublishAsync("temp123.pdf", Arg.Any<CancellationToken>())
            .Throws(new IOException("Disk full"));
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var command = CreateValidCommand(record.Id);
        var result = await _handler.Handle(command, CancellationToken.None);

        result.StorageStatus.Should().Be("Failed");
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>()); // 1st: DB commit, 2nd: mark failed
    }

    [Fact]
    public async Task Handle_DbCommitFails_ShouldCleanupTempFile()
    {
        var record = CreateTestRecord();
        _recordRepository.GetByIdAsync(record.Id, Arg.Any<CancellationToken>()).Returns(record);
        _pdfValidator.Validate(Arg.Any<Stream>()).Returns(PdfValidationResult.Valid());
        _fileStorageService.SaveToTempAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>()).Returns("temp123.pdf");
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("DB error"));

        var command = CreateValidCommand(record.Id);
        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        await _fileStorageService.Received(1).DeleteTempAsync("temp123.pdf", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("test.pdf", "test.pdf")]
    [InlineData("  test.pdf  ", "test.pdf")]
    [InlineData("../../../etc/passwd", "passwd")]
    [InlineData("..\\..\\secret.pdf", "secret.pdf")]
    [InlineData("C:\\Windows\\System32\\evil.pdf", "evil.pdf")]
    [InlineData("/root/secret.pdf", "secret.pdf")]
    [InlineData("normal file (1).pdf", "normal file (1).pdf")]
    public void SanitizeFileName_ShouldStripPaths(string input, string expected)
    {
        UploadDocumentHandler.SanitizeFileName(input).Should().Be(expected);
    }

    [Fact]
    public void SanitizeFileName_NullInput_ShouldReturnGenerated()
    {
        var result = UploadDocumentHandler.SanitizeFileName(null);
        result.Should().StartWith("document_").And.EndWith(".pdf");
    }

    [Fact]
    public void SanitizeFileName_EmptyInput_ShouldReturnGenerated()
    {
        var result = UploadDocumentHandler.SanitizeFileName("");
        result.Should().StartWith("document_").And.EndWith(".pdf");
    }

    [Fact]
    public void SanitizeFileName_TooLong_ShouldTruncate()
    {
        var longName = new string('a', 300) + ".pdf";
        var result = UploadDocumentHandler.SanitizeFileName(longName);
        result.Length.Should().BeLessThanOrEqualTo(200);
    }
}
