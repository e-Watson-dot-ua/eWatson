using eWatson.Primitives.Guards.Exceptions;
using eWatson.ValueObjects.Primitives;
using Shouldly;

namespace eWatson.ValueObjects.Tests;

public sealed class EmailAddressTests
{
    [Fact]
    public void Constructor_ValidInput_Creates()
    {
        var email = new EmailAddress("User.Name+tag@Example.com");

        email.Value.ShouldBe("User.Name+tag@example.com");
    }

    [Fact]
    public void Constructor_NormalizesDomainOnly()
    {
        var email = new EmailAddress("TEST@EXAMPLE.COM");

        email.Value.ShouldBe("TEST@example.com");
        email.ToString().ShouldBe("TEST@example.com");
    }

    [Fact]
    public void Constructor_TrimsOuterWhitespace()
    {
        var email = new EmailAddress("  User@Example.com  ");

        email.Value.ShouldBe("User@example.com");
    }

    [Fact]
    public void Constructor_InvalidFormat_Throws()
    {
        var act = () => new EmailAddress("invalid-email");

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void Constructor_NullInput_Throws()
    {
        var act = () => new EmailAddress(null!);

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void Constructor_TooLong_Throws()
    {
        var localPart = new string('a', 246);
        var act = () => new EmailAddress($"{localPart}@test.com");

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void ImplicitConversion_ReturnsNormalizedValue()
    {
        var email = new EmailAddress("Hello@Example.com");

        string value = email;

        value.ShouldBe("Hello@example.com");
    }
}
