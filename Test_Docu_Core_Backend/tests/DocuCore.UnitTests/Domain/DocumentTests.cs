using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentAssertions;

namespace DocuCore.UnitTests.Domain;

public sealed class DocumentTests
{
    private static Document CreateValidDocument(StorageStatus? initialStatus = null)
    {
        var doc = Document.Create(
            Guid.NewGuid(),
            "test.pdf",
            "application/pdf",
            1024,
            "temp/abc123.pdf",
            "a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2c3d4e5f6a1b2",
            "Test document");
        return doc;
    }

    [Fact]
    public void Create_ValidParameters_ShouldSucceed()
    {
        var doc = CreateValidDocument();

        doc.FileName.Should().Be("test.pdf");
        doc.ContentType.Should().Be("application/pdf");
        doc.FileSizeBytes.Should().Be(1024);
        doc.StorageKey.Should().Be("temp/abc123.pdf");
        doc.Sha256Hash.Should().NotBeNullOrEmpty();
        doc.Description.Should().Be("Test document");
        doc.Status.Should().Be(DocumentStatus.Pending);
        doc.StorageStatus.Should().Be(StorageStatus.Uploading);
    }

    [Fact]
    public void Create_EmptyFileName_ShouldThrow()
    {
        var act = () => Document.Create(Guid.NewGuid(), "", "application/pdf", 1024, "key", "hash");
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*File name*");
    }

    [Fact]
    public void Create_ZeroSize_ShouldThrow()
    {
        var act = () => Document.Create(Guid.NewGuid(), "test.pdf", "application/pdf", 0, "key", "hash");
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*positive*");
    }

    [Fact]
    public void Create_NegativeSize_ShouldThrow()
    {
        var act = () => Document.Create(Guid.NewGuid(), "test.pdf", "application/pdf", -1, "key", "hash");
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*positive*");
    }

    [Fact]
    public void Create_EmptyStorageKey_ShouldThrow()
    {
        var act = () => Document.Create(Guid.NewGuid(), "test.pdf", "application/pdf", 1024, "", "hash");
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*Storage key*");
    }

    [Fact]
    public void Create_EmptyHash_ShouldThrow()
    {
        var act = () => Document.Create(Guid.NewGuid(), "test.pdf", "application/pdf", 1024, "key", "");
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*SHA-256*");
    }

    [Fact]
    public void Create_TrimsFileName()
    {
        var doc = Document.Create(Guid.NewGuid(), "  test.pdf  ", "application/pdf", 1024, "key", "hash");
        doc.FileName.Should().Be("test.pdf");
    }

    [Fact]
    public void Create_TrimsDescription()
    {
        var doc = Document.Create(Guid.NewGuid(), "test.pdf", "application/pdf", 1024, "key", "hash", "  desc  ");
        doc.Description.Should().Be("desc");
    }

    [Fact]
    public void MarkAvailable_FromUploading_ShouldSucceed()
    {
        var doc = CreateValidDocument();
        doc.StorageStatus.Should().Be(StorageStatus.Uploading);

        doc.MarkAvailable("2026/12/01/published.pdf");

        doc.StorageStatus.Should().Be(StorageStatus.Available);
        doc.UpdatedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public void MarkAvailable_FromNonUploading_ShouldThrow()
    {
        var doc = CreateValidDocument();
        doc.MarkAvailable("2026/12/01/published.pdf"); // Now Available

        var act = () => doc.MarkAvailable("2026/12/01/another.pdf");
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*uploading*");
    }

    [Fact]
    public void MarkFailed_ShouldAlwaysSucceed()
    {
        var doc = CreateValidDocument();

        doc.MarkFailed();

        doc.StorageStatus.Should().Be(StorageStatus.Failed);
    }

    [Fact]
    public void IsDownloadable_WhenAvailable_ShouldBeTrue()
    {
        var doc = CreateValidDocument();
        doc.MarkAvailable("2026/12/01/published.pdf");
        doc.IsDownloadable.Should().BeTrue();
    }

    [Fact]
    public void IsDownloadable_WhenUploading_ShouldBeFalse()
    {
        var doc = CreateValidDocument();
        doc.IsDownloadable.Should().BeFalse();
    }

    [Fact]
    public void IsDownloadable_WhenFailed_ShouldBeFalse()
    {
        var doc = CreateValidDocument();
        doc.MarkFailed();
        doc.IsDownloadable.Should().BeFalse();
    }

    [Fact]
    public void Approve_FromPending_ShouldSucceed()
    {
        var doc = CreateValidDocument();
        doc.Approve();
        doc.Status.Should().Be(DocumentStatus.Approved);
    }

    [Fact]
    public void Approve_FromApproved_ShouldThrow()
    {
        var doc = CreateValidDocument();
        doc.Approve();
        var act = () => doc.Approve();
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*pending*");
    }

    [Fact]
    public void Reject_FromPending_ShouldSucceed()
    {
        var doc = CreateValidDocument();
        doc.Reject();
        doc.Status.Should().Be(DocumentStatus.Rejected);
    }

    [Fact]
    public void Reject_FromRejected_ShouldThrow()
    {
        var doc = CreateValidDocument();
        doc.Reject();
        var act = () => doc.Reject();
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*pending*");
    }
}
