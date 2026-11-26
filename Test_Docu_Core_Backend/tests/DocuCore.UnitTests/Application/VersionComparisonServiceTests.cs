using DocuCore.Application.Services;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using FluentAssertions;

namespace DocuCore.UnitTests.Application;

public sealed class VersionComparisonServiceTests
{
    private static RecordType CreateRecordTypeWithV1(params FieldDefinition[] fields)
    {
        var rt = RecordType.Create("Test", "TST", null);
        rt.AddVersion(1, fields.ToList());
        return rt;
    }

    private static FieldDefinition TextField(string key, bool required = false, int order = 1) =>
        FieldDefinition.Create(Guid.Empty, key, key, key, FieldType.Text, required, order);

    private static FieldDefinition NumberField(string key, bool required = false, int order = 1) =>
        FieldDefinition.Create(Guid.Empty, key, key, key, FieldType.Number, required, order);

    private static FieldDefinition ListField(string key, bool required, int order, params string[] options)
    {
        var field = FieldDefinition.Create(Guid.Empty, key, key, key, FieldType.List, required, order);
        for (int i = 0; i < options.Length; i++)
            field.AddOption(options[i], i + 1);
        return field;
    }

    [Fact]
    public void Compare_AddRequiredField_ShouldBeBreaking()
    {
        var rt = CreateRecordTypeWithV1(TextField("name", true));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [TextField("name", true), TextField("department", true, 2)]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.HasBreakingChanges.Should().BeTrue();
        result.Changes.Should().ContainSingle(c =>
            c.FieldKey == "department" &&
            c.ChangeType == VersionChangeType.FieldAdded.ToString() &&
            c.IsBreaking);
    }

    [Fact]
    public void Compare_AddOptionalField_ShouldNotBeBreaking()
    {
        var rt = CreateRecordTypeWithV1(TextField("name", true));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [TextField("name", true), TextField("email", false, 2)]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.HasBreakingChanges.Should().BeFalse();
        result.Changes.Should().ContainSingle(c =>
            c.FieldKey == "email" &&
            c.ChangeType == VersionChangeType.FieldAdded.ToString() &&
            !c.IsBreaking);
    }

    [Fact]
    public void Compare_ChangeTextToList_ShouldBeBreaking()
    {
        var rt = CreateRecordTypeWithV1(
            TextField("name", true),
            TextField("cargo", false, 2));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [
            TextField("name", true),
            ListField("cargo", false, 2, "Developer", "Manager")
        ]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.HasBreakingChanges.Should().BeTrue();
        result.Changes.Should().Contain(c =>
            c.FieldKey == "cargo" &&
            c.ChangeType == VersionChangeType.FieldTypeChanged.ToString() &&
            c.IsBreaking);
    }

    [Fact]
    public void Compare_RemoveField_ShouldBeBreaking()
    {
        var rt = CreateRecordTypeWithV1(
            TextField("name", true),
            TextField("salary", true, 2),
            TextField("obsolete", false, 3));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [TextField("name", true), TextField("salary", true, 2)]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.HasBreakingChanges.Should().BeTrue();
        result.Changes.Should().ContainSingle(c =>
            c.FieldKey == "obsolete" &&
            c.ChangeType == VersionChangeType.FieldRemoved.ToString() &&
            c.IsBreaking);
    }

    [Fact]
    public void Compare_MakeFieldOptional_ShouldNotBeBreaking()
    {
        var rt = CreateRecordTypeWithV1(TextField("name", required: true));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [TextField("name", required: false)]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.HasBreakingChanges.Should().BeFalse();
        result.Changes.Should().ContainSingle(c =>
            c.ChangeType == VersionChangeType.FieldMadeOptional.ToString() &&
            !c.IsBreaking);
    }

    [Fact]
    public void Compare_MakeFieldRequired_ShouldBeBreaking()
    {
        var rt = CreateRecordTypeWithV1(TextField("name", required: false));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [TextField("name", required: true)]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.HasBreakingChanges.Should().BeTrue();
        result.Changes.Should().ContainSingle(c =>
            c.ChangeType == VersionChangeType.FieldMadeRequired.ToString() &&
            c.IsBreaking);
    }

    [Fact]
    public void Compare_ChangeLabel_ShouldNotBeBreaking()
    {
        var rt = CreateRecordTypeWithV1(
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Old Label", FieldType.Text, true, 1));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [
            FieldDefinition.Create(Guid.Empty, "name", "Name", "New Label", FieldType.Text, true, 1)
        ]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.HasBreakingChanges.Should().BeFalse();
        result.Changes.Should().Contain(c =>
            c.ChangeType == VersionChangeType.FieldMetadataChanged.ToString() &&
            !c.IsBreaking);
    }

    [Fact]
    public void Compare_AddListOptions_ShouldNotBeBreaking()
    {
        var rt = CreateRecordTypeWithV1(ListField("dept", true, 1, "IT", "HR"));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [ListField("dept", true, 1, "IT", "HR", "Finance")]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.Changes.Should().ContainSingle(c =>
            c.ChangeType == VersionChangeType.OptionAdded.ToString() &&
            !c.IsBreaking);
    }

    [Fact]
    public void Compare_RemoveListOptions_ShouldBeBreaking()
    {
        var rt = CreateRecordTypeWithV1(ListField("dept", true, 1, "IT", "HR", "Finance"));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [ListField("dept", true, 1, "IT", "HR")]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.HasBreakingChanges.Should().BeTrue();
        result.Changes.Should().Contain(c =>
            c.ChangeType == VersionChangeType.OptionRemoved.ToString() &&
            c.IsBreaking);
    }

    [Fact]
    public void Compare_IdenticalVersions_ShouldHaveNoChanges()
    {
        var rt = CreateRecordTypeWithV1(TextField("name", true));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [TextField("name", true)]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.HasBreakingChanges.Should().BeFalse();
        result.Changes.Should().BeEmpty();
    }

    [Fact]
    public void Compare_MultipleChanges_ShouldDetectAll()
    {
        var rt = CreateRecordTypeWithV1(
            TextField("name", true),
            TextField("cargo", false, 2),
            NumberField("salary", true, 3),
            TextField("obsolete", false, 4));
        var v1 = rt.GetVersionByNumber(1)!;

        rt.AddDraftVersion(2, [
            TextField("name", true),
            ListField("cargo", false, 2, "Dev", "Mgr"),
            NumberField("salary", true, 3),
            TextField("department", true, 4)
        ]);
        var v2 = rt.GetVersionByNumber(2)!;

        var result = VersionComparisonService.Compare(v1, v2);

        result.HasBreakingChanges.Should().BeTrue();
        result.Changes.Should().HaveCountGreaterOrEqualTo(3);
        result.Changes.Should().Contain(c => c.FieldKey == "cargo" && c.ChangeType == VersionChangeType.FieldTypeChanged.ToString());
        result.Changes.Should().Contain(c => c.FieldKey == "obsolete" && c.ChangeType == VersionChangeType.FieldRemoved.ToString());
        result.Changes.Should().Contain(c => c.FieldKey == "department" && c.ChangeType == VersionChangeType.FieldAdded.ToString());
    }
}
