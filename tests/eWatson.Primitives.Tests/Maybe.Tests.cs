using eWatson.Primitives.Maybes;
using Shouldly;

namespace eWatson.Primitives.Tests;

public sealed class MaybeTests
{
    [Fact]
    public void Some_WithValue_HasValue()
    {
        var maybe = Maybe.Some("hello");

        maybe.HasValue.ShouldBeTrue();
        maybe.HasNoValue.ShouldBeFalse();
        maybe.Value.ShouldBe("hello");
    }

    [Fact]
    public void None_HasNoValue()
    {
        var maybe = Maybe.None<string>();

        maybe.HasNoValue.ShouldBeTrue();
        maybe.HasValue.ShouldBeFalse();
    }

    [Fact]
    public void None_Value_Throws()
    {
        var maybe = Maybe.None<string>();

        var act = () => maybe.Value;

        act.ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void Some_Null_Throws()
    {
        Action act = () => Maybe.Some<string>(null!);

        act.ShouldThrow<ArgumentNullException>();
    }

    [Fact]
    public void ImplicitConversion_FromValue_CreatesSome()
    {
        Maybe<int> maybe = 42;

        maybe.HasValue.ShouldBeTrue();
        maybe.Value.ShouldBe(42);
    }

    [Fact]
    public void Equals_TwoSomeWithSameValue_AreEqual()
    {
        var a = Maybe.Some(5);
        var b = Maybe.Some(5);

        a.ShouldBe(b);
        (a == b).ShouldBeTrue();
    }

    [Fact]
    public void Equals_TwoNone_AreEqual()
    {
        var a = Maybe.None<int>();
        var b = Maybe.None<int>();

        a.ShouldBe(b);
    }

    [Fact]
    public void Equals_SomeAndNone_AreNotEqual()
    {
        var some = Maybe.Some(1);
        var none = Maybe.None<int>();

        some.ShouldNotBe(none);
        (some != none).ShouldBeTrue();
    }

    [Fact]
    public void ToString_Some_ReturnsValueString()
    {
        var maybe = Maybe.Some(42);
        maybe.ToString().ShouldBe("42");
    }

    [Fact]
    public void ToString_None_ReturnsNone()
    {
        var maybe = Maybe.None<int>();
        maybe.ToString().ShouldBe("None");
    }

    [Fact]
    public void GetHashCode_SameValues_AreSame()
    {
        var a = Maybe.Some("test");
        var b = Maybe.Some("test");

        a.GetHashCode().ShouldBe(b.GetHashCode());
    }

    [Fact]
    public void GetHashCode_None_ReturnsZero()
    {
        Maybe.None<string>().GetHashCode().ShouldBe(0);
    }
}
