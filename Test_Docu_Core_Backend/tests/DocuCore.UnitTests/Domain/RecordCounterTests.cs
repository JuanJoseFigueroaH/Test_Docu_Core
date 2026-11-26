using DocuCore.Domain.Entities;
using FluentAssertions;

namespace DocuCore.UnitTests.Domain;

public sealed class RecordCounterTests
{
    [Fact]
    public void Create_ShouldInitializeWithZero()
    {
        var counter = RecordCounter.Create(Guid.NewGuid());

        counter.LastNumber.Should().Be(0);
    }

    [Fact]
    public void GetNextNumber_ShouldIncrementSequentially()
    {
        var counter = RecordCounter.Create(Guid.NewGuid());

        counter.GetNextNumber().Should().Be(1);
        counter.GetNextNumber().Should().Be(2);
        counter.GetNextNumber().Should().Be(3);
    }

    [Fact]
    public void GetNextNumber_FirstCall_ShouldReturn1()
    {
        var counter = RecordCounter.Create(Guid.NewGuid());

        int first = counter.GetNextNumber();

        first.Should().Be(1);
        counter.LastNumber.Should().Be(1);
    }
}
