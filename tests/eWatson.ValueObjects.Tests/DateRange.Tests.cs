using eWatson.Primitives.Guards.Exceptions;
using eWatson.ValueObjects.Primitives;
using Shouldly;

namespace eWatson.ValueObjects.Tests;

public sealed class DateRangeTests
{
    [Fact]
    public void Constructor_ValidRange_Creates()
    {
        var range = new DateRange(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 4, 3));

        range.Start.ShouldBe(new DateOnly(2026, 4, 1));
        range.End.ShouldBe(new DateOnly(2026, 4, 3));
        range.DurationInDays.ShouldBe(3);
    }

    [Fact]
    public void Constructor_StartAfterEnd_Throws()
    {
        var act = () => new DateRange(
            new DateOnly(2026, 4, 3),
            new DateOnly(2026, 4, 1));

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void SingleDay_CreatesOneDayRange()
    {
        var range = DateRange.SingleDay(new DateOnly(2026, 4, 21));

        range.Start.ShouldBe(new DateOnly(2026, 4, 21));
        range.End.ShouldBe(new DateOnly(2026, 4, 21));
        range.DurationInDays.ShouldBe(1);
    }

    [Fact]
    public void Contains_InclusiveBounds_ReturnsTrue()
    {
        var range = new DateRange(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 4, 3));

        range.Contains(new DateOnly(2026, 4, 1)).ShouldBeTrue();
        range.Contains(new DateOnly(2026, 4, 3)).ShouldBeTrue();
    }

    [Fact]
    public void Overlaps_IntersectingRanges_ReturnsTrue()
    {
        var left = new DateRange(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 4, 3));
        var right = new DateRange(
            new DateOnly(2026, 4, 3),
            new DateOnly(2026, 4, 5));

        left.Overlaps(right).ShouldBeTrue();
    }

    [Fact]
    public void Overlaps_NullRange_Throws()
    {
        var range = new DateRange(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 4, 3));

        Action act = () => range.Overlaps(null!);

        act.ShouldThrow<GuardException>();
    }
}
