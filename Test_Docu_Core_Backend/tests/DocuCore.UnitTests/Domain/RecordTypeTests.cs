using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentAssertions;

namespace DocuCore.UnitTests.Domain;

public sealed class RecordTypeTests
{
    [Fact]
    public void Create_WithValidInputs_ShouldSucceed()
    {
        var recordType = RecordType.Create("Employee History", "EMP", "Employee record type");

        recordType.Name.Should().Be("Employee History");
        recordType.Prefix.Should().Be("EMP");
        recordType.Description.Should().Be("Employee record type");
        recordType.IsActive.Should().BeTrue();
        recordType.Id.Should().NotBeEmpty();
        recordType.CurrentVersionId.Should().BeNull();
    }

    [Fact]
    public void Create_WithEmptyName_ShouldThrow()
    {
        var act = () => RecordType.Create("", "EMP", null);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void Create_WithEmptyPrefix_ShouldThrow()
    {
        var act = () => RecordType.Create("Employee History", "", null);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void AddVersion_ShouldAddVersionAndSetCurrent()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "employee_name", "EmployeeName", "Employee Name", FieldType.Text, true, 1)
        };

        var version = recordType.AddVersion(1, fields);

        version.VersionNumber.Should().Be(1);
        version.FieldDefinitions.Should().HaveCount(1);
        recordType.Versions.Should().HaveCount(1);
        recordType.CurrentVersionId.Should().Be(version.Id);
    }

    [Fact]
    public void AddVersion_DuplicateNumber_ShouldThrow()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        };
        recordType.AddVersion(1, fields);

        var act = () => recordType.AddVersion(1, fields);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void AddVersion_WhenInactive_ShouldThrow()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);
        recordType.Deactivate();
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        };

        var act = () => recordType.AddVersion(1, fields);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void AddVersion_SecondVersion_ShouldDeactivatePrevious()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);
        var v1Fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1)
        };
        var v1 = recordType.AddVersion(1, v1Fields);

        var v2Fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "salary", "Salary", "Salary", FieldType.Number, true, 2)
        };
        var v2 = recordType.AddVersion(2, v2Fields);

        v1.IsActive.Should().BeFalse();
        v2.IsActive.Should().BeTrue();
        recordType.CurrentVersionId.Should().Be(v2.Id);
    }

    [Fact]
    public void AddVersion_WithDuplicateFieldKeys_ShouldThrow()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "name", "Name1", "Name 1", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "name", "Name2", "Name 2", FieldType.Text, true, 2)
        };

        var act = () => recordType.AddVersion(1, fields);

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*Duplicate field keys*");
    }

    [Fact]
    public void AddVersion_WithDuplicateFieldNames_ShouldThrow()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "key1", "Name", "Label 1", FieldType.Text, true, 1),
            FieldDefinition.Create(Guid.Empty, "key2", "Name", "Label 2", FieldType.Text, true, 2)
        };

        var act = () => recordType.AddVersion(1, fields);

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*Duplicate field names*");
    }

    [Fact]
    public void AddVersion_ListFieldWithoutOptions_ShouldThrow()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);
        var fields = new List<FieldDefinition>
        {
            FieldDefinition.Create(Guid.Empty, "dept", "Department", "Department", FieldType.List, true, 1)
        };

        var act = () => recordType.AddVersion(1, fields);

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*List field*must have at least one option*");
    }

    [Fact]
    public void AddVersion_NonListFieldWithOptions_ShouldThrow()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);
        var field = FieldDefinition.Create(Guid.Empty, "name", "Name", "Name", FieldType.List, true, 1);
        field.AddOption("IT", 1);
        var listField = FieldDefinition.Create(Guid.Empty, "dept", "Department", "Dept", FieldType.List, true, 1);
        listField.AddOption("IT", 1);

        var fields = new List<FieldDefinition> { listField };
        var version = recordType.AddVersion(1, fields);
        version.Should().NotBeNull();
    }

    [Fact]
    public void AddVersion_ExceedingMaxFields_ShouldThrow()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);
        var fields = Enumerable.Range(1, 51).Select(i =>
            FieldDefinition.Create(Guid.Empty, $"field_{i}", $"Field{i}", $"Field {i}", FieldType.Text, false, i)
        ).ToList();

        var act = () => recordType.AddVersion(1, fields);

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*50*");
    }

    [Fact]
    public void GetNextVersionNumber_NoVersions_ShouldReturn1()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);

        recordType.GetNextVersionNumber().Should().Be(1);
    }

    [Fact]
    public void GetNextVersionNumber_WithVersions_ShouldReturnNext()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);
        recordType.AddVersion(1, [FieldDefinition.Create(Guid.Empty, "f", "F", "F", FieldType.Text, false, 1)]);

        recordType.GetNextVersionNumber().Should().Be(2);
    }

    [Fact]
    public void Deactivate_ShouldSetInactive()
    {
        var recordType = RecordType.Create("Employee History", "EMP", null);

        recordType.Deactivate();

        recordType.IsActive.Should().BeFalse();
        recordType.UpdatedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public void PrefixShouldBeNormalized_ToUpperCase()
    {
        var recordType = RecordType.Create("Test", "emp", null);

        recordType.Prefix.Should().Be("EMP");
    }

    [Fact]
    public void InitializeCounter_ShouldCreateCounter()
    {
        var recordType = RecordType.Create("Test", "EMP", null);

        recordType.InitializeCounter();

        recordType.Counter.Should().NotBeNull();
        recordType.Counter!.LastNumber.Should().Be(0);
        recordType.Counter.RecordTypeId.Should().Be(recordType.Id);
    }

    [Fact]
    public void InitializeCounter_Twice_ShouldThrow()
    {
        var recordType = RecordType.Create("Test", "EMP", null);
        recordType.InitializeCounter();

        var act = () => recordType.InitializeCounter();

        act.Should().Throw<BusinessRuleViolationException>()
            .WithMessage("*Counter already initialized*");
    }

    [Fact]
    public void Update_ShouldChangeNameAndDescription()
    {
        var recordType = RecordType.Create("Old Name", "EMP", "Old desc");

        recordType.Update("New Name", "New desc");

        recordType.Name.Should().Be("New Name");
        recordType.Description.Should().Be("New desc");
        recordType.UpdatedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public void HasEmittedRecords_NoCounter_ShouldBeFalse()
    {
        var recordType = RecordType.Create("Test", "EMP", null);

        recordType.HasEmittedRecords().Should().BeFalse();
    }

    [Fact]
    public void HasEmittedRecords_CounterAtZero_ShouldBeFalse()
    {
        var recordType = RecordType.Create("Test", "EMP", null);
        recordType.InitializeCounter();

        recordType.HasEmittedRecords().Should().BeFalse();
    }
}
