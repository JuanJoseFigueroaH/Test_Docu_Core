using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentAssertions;

namespace DocuCore.UnitTests.Domain;

public sealed class RecordTypeVersioningTests
{
    private static List<FieldDefinition> CreateSimpleFields(params string[] keys) =>
        keys.Select((k, i) => FieldDefinition.Create(Guid.Empty, k, k.Replace("_", ""), k, FieldType.Text, false, i + 1))
            .ToList();

    private static List<FieldDefinition> CreateFieldsWithRequired(string key) =>
    [
        FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, false, 1),
        FieldDefinition.Create(Guid.Empty, key, key, key, FieldType.Text, true, 2)
    ];

    [Fact]
    public void AddDraftVersion_ShouldCreateDraftWithoutChangingCurrentVersion()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));
        var v1Id = rt.CurrentVersionId;

        var draft = rt.AddDraftVersion(2, CreateSimpleFields("name", "email"), "Added email field");

        draft.Status.Should().Be(VersionStatus.Draft);
        draft.VersionNumber.Should().Be(2);
        draft.ChangeDescription.Should().Be("Added email field");
        draft.PublishedAtUtc.Should().BeNull();
        rt.CurrentVersionId.Should().Be(v1Id, "CurrentVersionId must not change when adding a draft");
        rt.Versions.Should().HaveCount(2);
    }

    [Fact]
    public void AddDraftVersion_WhenDraftAlreadyExists_ShouldThrow()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));
        rt.AddDraftVersion(2, CreateSimpleFields("name", "email"));

        var act = () => rt.AddDraftVersion(3, CreateSimpleFields("name", "email", "phone"));

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*draft version already exists*");
    }

    [Fact]
    public void AddDraftVersion_WhenInactive_ShouldThrow()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.Deactivate();

        var act = () => rt.AddDraftVersion(1, CreateSimpleFields("name"));

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*inactive*");
    }

    [Fact]
    public void AddDraftVersion_DuplicateVersionNumber_ShouldThrow()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));

        var act = () => rt.AddDraftVersion(1, CreateSimpleFields("name", "email"));

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*Version 1 already exists*");
    }

    [Fact]
    public void PublishVersion_ShouldTransitionDraftToPublished()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));
        rt.AddDraftVersion(2, CreateSimpleFields("name", "email"));

        var published = rt.PublishVersion(2);

        published.Status.Should().Be(VersionStatus.Published);
        published.PublishedAtUtc.Should().NotBeNull();
        published.IsActive.Should().BeTrue();
        rt.CurrentVersionId.Should().Be(published.Id);
    }

    [Fact]
    public void PublishVersion_ShouldSupersedePreviousPublished()
    {
        var rt = RecordType.Create("Test", "TST", null);
        var v1 = rt.AddVersion(1, CreateSimpleFields("name"));
        rt.AddDraftVersion(2, CreateSimpleFields("name", "email"));

        rt.PublishVersion(2);

        v1.Status.Should().Be(VersionStatus.Superseded);
        v1.IsActive.Should().BeFalse();
    }

    [Fact]
    public void PublishVersion_NonDraftVersion_ShouldThrow()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));

        var act = () => rt.PublishVersion(1);

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*not in Draft status*");
    }

    [Fact]
    public void PublishVersion_NonExistentVersion_ShouldThrow()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));

        var act = () => rt.PublishVersion(99);

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*Version 99 not found*");
    }

    [Fact]
    public void PublishVersion_WhenInactive_ShouldThrow()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));
        rt.AddDraftVersion(2, CreateSimpleFields("name", "email"));
        rt.Deactivate();

        var act = () => rt.PublishVersion(2);

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*inactive*");
    }

    [Fact]
    public void GetDraftVersion_WhenDraftExists_ShouldReturnIt()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));
        var draft = rt.AddDraftVersion(2, CreateSimpleFields("name", "email"));

        rt.GetDraftVersion().Should().Be(draft);
    }

    [Fact]
    public void GetDraftVersion_WhenNoDraft_ShouldReturnNull()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));

        rt.GetDraftVersion().Should().BeNull();
    }

    [Fact]
    public void GetVersionByNumber_ShouldReturnCorrectVersion()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));
        rt.AddDraftVersion(2, CreateSimpleFields("name", "email"));

        rt.GetVersionByNumber(1).Should().NotBeNull();
        rt.GetVersionByNumber(1)!.VersionNumber.Should().Be(1);
        rt.GetVersionByNumber(2)!.VersionNumber.Should().Be(2);
        rt.GetVersionByNumber(99).Should().BeNull();
    }

    [Fact]
    public void RecordTypeVersion_Publish_WhenNotDraft_ShouldThrow()
    {
        var rt = RecordType.Create("Test", "TST", null);
        var v1 = rt.AddVersion(1, CreateSimpleFields("name")); // auto-published

        var act = () => v1.Publish();

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*Only draft versions*");
    }

    [Fact]
    public void RecordTypeVersion_Supersede_WhenNotPublished_ShouldThrow()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name"));
        var draft = rt.AddDraftVersion(2, CreateSimpleFields("name", "email"));

        var act = () => draft.Supersede();

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*Only published versions*");
    }

    [Fact]
    public void Scenario1_AddRequiredField_DraftShouldContainNewField()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, CreateSimpleFields("name", "salary"));

        var draftFields = CreateFieldsWithRequired("department");
        var draft = rt.AddDraftVersion(2, draftFields);

        draft.FieldDefinitions.Should().HaveCount(2);
        var deptField = draft.FieldDefinitions.First(f => f.FieldKey == "department");
        deptField.IsRequired.Should().BeTrue();
    }

    [Fact]
    public void Scenario2_ChangeTextToList_DraftShouldHaveListField()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "cargo", "Cargo", "Cargo", FieldType.Text, false, 2)
        ]);

        var cargoList = FieldDefinition.Create(Guid.Empty, "cargo", "Cargo", "Cargo", FieldType.List, false, 2);
        cargoList.AddOption("Developer", 1);
        cargoList.AddOption("Manager", 2);

        var draft = rt.AddDraftVersion(2, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            cargoList
        ]);

        var cargoField = draft.FieldDefinitions.First(f => f.FieldKey == "cargo");
        cargoField.DataType.Should().Be(FieldType.List);
        cargoField.Options.Should().HaveCount(2);
    }

    [Fact]
    public void Scenario3_RemoveField_DraftShouldNotContainRemovedField()
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, true, 2),
            FieldDefinition.Create(Guid.Empty, "obsolete", "Obsolete", "Obsolete", FieldType.Text, false, 3)
        ]);

        var draft = rt.AddDraftVersion(2, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, true, 2)
        ]);

        draft.FieldDefinitions.Should().HaveCount(2);
        draft.FieldDefinitions.Should().NotContain(f => f.FieldKey == "obsolete");

        var v1 = rt.GetVersionByNumber(1)!;
        v1.FieldDefinitions.Should().HaveCount(3);
    }

    [Fact]
    public void FullLifecycle_MultipleVersions_ShouldTrackAllStatuses()
    {
        var rt = RecordType.Create("Test", "TST", null);

        var v1 = rt.AddVersion(1, CreateSimpleFields("name"));
        v1.Status.Should().Be(VersionStatus.Published);

        rt.AddDraftVersion(2, CreateSimpleFields("name", "email"));
        rt.GetDraftVersion().Should().NotBeNull();

        rt.PublishVersion(2);
        v1.Status.Should().Be(VersionStatus.Superseded);
        rt.GetVersionByNumber(2)!.Status.Should().Be(VersionStatus.Published);
        rt.GetDraftVersion().Should().BeNull();

        rt.AddDraftVersion(3, CreateSimpleFields("name", "email", "phone"));

        rt.PublishVersion(3);
        rt.GetVersionByNumber(2)!.Status.Should().Be(VersionStatus.Superseded);
        rt.GetVersionByNumber(3)!.Status.Should().Be(VersionStatus.Published);
        rt.CurrentVersionId.Should().Be(rt.GetVersionByNumber(3)!.Id);

        rt.Versions.Should().HaveCount(3);
    }
}
