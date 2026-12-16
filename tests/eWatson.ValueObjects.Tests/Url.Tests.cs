using eWatson.Primitives.Guards.Exceptions;
using eWatson.ValueObjects.Primitives;
using Shouldly;

namespace eWatson.ValueObjects.Tests;

public sealed class UrlTests
{
    [Fact]
    public void Constructor_ValidAbsoluteUrl_Creates()
    {
        var url = new Url("https://example.com/orders?id=42");

        url.Scheme.ShouldBe("https");
        url.Host.ShouldBe("example.com");
        url.Path.ShouldBe("/orders");
    }

    [Fact]
    public void Constructor_InvalidUrl_Throws()
    {
        var act = () => new Url("not a url");

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void Constructor_RelativeUrl_WithRelativeKind_Creates()
    {
        var url = new Url("/orders/42", UriKind.Relative);

        url.Value.ShouldBe("/orders/42");
        url.Uri.IsAbsoluteUri.ShouldBeFalse();
    }

    [Fact]
    public void FromUri_CreatesUrl()
    {
        var uri = new Uri("https://example.com/catalog");

        var url = Url.FromUri(uri);

        url.Value.ShouldBe("https://example.com/catalog");
        url.Uri.ShouldBe(uri);
    }

    [Theory]
    [InlineData("https://example.com/my%20file")]
    [InlineData("https://example.com/find?q=a%26b%20c")]
    [InlineData("https://example.com/%D0%BD%D0%B0")]
    public void Value_KeepsEscapedCharacters(string address)
    {
        new Url(address).Value.ShouldBe(address);
        Url.FromUri(new Uri(address)).Value.ShouldBe(address);
    }

    [Fact]
    public void Value_RelativeUrl_KeepsEscapedCharacters()
    {
        new Url("my%20file", UriKind.Relative).Value.ShouldBe("my%20file");
    }

    [Fact]
    public void Equals_SpaceAndEscapedSpace_AreSameUrl()
    {
        new Url("https://example.com/my file").ShouldBe(new Url("https://example.com/my%20file"));
    }

    [Fact]
    public void FromUri_Null_Throws()
    {
        var act = () => Url.FromUri(null!);

        act.ShouldThrow<GuardException>();
    }

    [Fact]
    public void ImplicitConversions_ReturnUriAndValue()
    {
        var url = new Url("https://example.com");

        string value = url;
        Uri uri = url;

        value.ShouldBe("https://example.com/");
        uri.ShouldBe(new Uri("https://example.com"));
    }
}
