using eWatson.Primitives.Guards.Exceptions;
using eWatson.ValueObjects.Primitives;
using Shouldly;

namespace eWatson.ValueObjects.Tests;

public sealed class PostalCodeTests
{
    [Fact]
    public void Constructor_ValidUsPostalCode_Creates()
    {
        var postalCode = new PostalCode("12345");

        postalCode.Value.ShouldBe("12345");
        postalCode.CountryCode.ShouldBe("US");
    }

    [Fact]
    public void Constructor_NormalizesValueAndCountryCode()
    {
        var postalCode = new PostalCode("k1a 0b1", "ca");

        postalCode.Value.ShouldBe("K1A 0B1");
        postalCode.CountryCode.ShouldBe("CA");
        postalCode.ToString().ShouldBe("K1A 0B1");
    }

    [Fact]
    public void Constructor_InvalidFormatForCountry_Throws()
    {
        var act = () => new PostalCode("ABCDE", "US");

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void Constructor_InvalidCountryCodeLength_Throws()
    {
        var act = () => new PostalCode("12345", "USA");

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void Constructor_GenericCountry_UsesFallbackPattern()
    {
        var postalCode = new PostalCode("10-101", "PL");

        postalCode.Value.ShouldBe("10-101");
        postalCode.CountryCode.ShouldBe("PL");
    }

    [Fact]
    public void ImplicitConversion_ReturnsNormalizedValue()
    {
        var postalCode = new PostalCode("12345-6789");

        string value = postalCode;

        value.ShouldBe("12345-6789");
    }
}
