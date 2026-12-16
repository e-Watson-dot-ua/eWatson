using eWatson.Primitives.Guards.Exceptions;
using eWatson.ValueObjects.Primitives;
using Shouldly;

namespace eWatson.ValueObjects.Tests;

public sealed class PercentageTests
{
    [Fact]
    public void Constructor_ValidValue_Creates()
    {
        var pct = new Percentage(50m);

        pct.Value.ShouldBe(50m);
    }

    [Fact]
    public void Constructor_Zero_Creates()
    {
        var pct = new Percentage(0m);

        pct.Value.ShouldBe(0m);
    }

    [Fact]
    public void Constructor_Hundred_Creates()
    {
        var pct = new Percentage(100m);

        pct.Value.ShouldBe(100m);
    }

    [Fact]
    public void Constructor_BelowZero_Throws()
    {
        var act = () => new Percentage(-1m);

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void Constructor_AboveHundred_Throws()
    {
        var act = () => new Percentage(101m);

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void FromFraction_ValidFraction_Creates()
    {
        var pct = Percentage.FromFraction(0.25m);

        pct.Value.ShouldBe(25m);
    }

    [Fact]
    public void FromFraction_OutOfRange_Throws()
    {
        var act = () => Percentage.FromFraction(1.5m);

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void ToFraction_ReturnsCorrectValue()
    {
        var pct = new Percentage(25m);

        pct.ToFraction().ShouldBe(0.25m);
    }

    [Fact]
    public void Of_CalculatesCorrectly()
    {
        var pct = new Percentage(10m);

        pct.Of(200m).ShouldBe(20m);
    }

    [Fact]
    public void Addition_WithinRange_Succeeds()
    {
        var a = new Percentage(40m);
        var b = new Percentage(30m);

        var result = a + b;

        result.Value.ShouldBe(70m);
    }

    [Fact]
    public void Addition_ExceedsHundred_Throws()
    {
        var a = new Percentage(60m);
        var b = new Percentage(50m);

        var act = () => a + b;

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void Subtraction_WithinRange_Succeeds()
    {
        var a = new Percentage(70m);
        var b = new Percentage(30m);

        var result = a - b;

        result.Value.ShouldBe(40m);
    }

    [Fact]
    public void Subtraction_BelowZero_Throws()
    {
        var a = new Percentage(30m);
        var b = new Percentage(50m);

        var act = () => a - b;

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void Equality_SameValue_Equal()
    {
        var a = new Percentage(50m);
        var b = new Percentage(50m);

        a.ShouldBe(b);
    }

    [Fact]
    public void Equality_DifferentValue_NotEqual()
    {
        var a = new Percentage(50m);
        var b = new Percentage(60m);

        a.ShouldNotBe(b);
    }

    [Fact]
    public void ImplicitConversion_ToDecimal()
    {
        var pct = new Percentage(75m);
        decimal value = pct;

        value.ShouldBe(75m);
    }

    [Fact]
    public void ToString_ContainsPercentSign()
    {
        var pct = new Percentage(42.5m);

        pct.ToString().ShouldEndWith("%");
        pct.ToString().ShouldContain("42", Case.Sensitive);
    }
}
