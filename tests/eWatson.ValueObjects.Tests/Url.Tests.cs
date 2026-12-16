using eWatson.Guards.Exceptions;
using eWatson.ValueObjects.Primitives;
using FluentAssertions;

namespace eWatson.ValueObjects.Tests;

public sealed class UrlTests
{
    [Fact]
    public void Constructor_ValidAbsoluteUrl_Creates()
    {
        var url = new Url("https://example.com/orders?id=42");

        url.Scheme.Should().Be("https");
        url.Host.Should().Be("example.com");
        url.Path.Should().Be("/orders");
    }

    [Fact]
    public void Constructor_InvalidUrl_Throws()
    {
        var act = () => new Url("not a url");

        act.Should().Throw<GuardException>();
    }

    [Fact]
    public void Constructor_RelativeUrl_WithRelativeKind_Creates()
    {
        var url = new Url("/orders/42", UriKind.Relative);

        url.Value.Should().Be("/orders/42");
        url.Uri.IsAbsoluteUri.Should().BeFalse();
    }

    [Fact]
    public void FromUri_CreatesUrl()
    {
        var uri = new Uri("https://example.com/catalog");

        var url = Url.FromUri(uri);

        url.Value.Should().Be("https://example.com/catalog");
        url.Uri.Should().Be(uri);
    }

    [Theory]
    [InlineData("https://example.com/my%20file")]
    [InlineData("https://example.com/find?q=a%26b%20c")]
    [InlineData("https://example.com/%D0%BD%D0%B0")]
    public void Value_KeepsEscapedCharacters(string address)
    {
        new Url(address).Value.Should().Be(address);
        Url.FromUri(new Uri(address)).Value.Should().Be(address);
    }

    [Fact]
    public void Value_RelativeUrl_KeepsEscapedCharacters()
    {
        new Url("my%20file", UriKind.Relative).Value.Should().Be("my%20file");
    }

    [Fact]
    public void Equals_SpaceAndEscapedSpace_AreSameUrl()
    {
        new Url("https://example.com/my file").Should().Be(new Url("https://example.com/my%20file"));
    }

    [Fact]
    public void FromUri_Null_Throws()
    {
        var act = () => Url.FromUri(null!);

        act.Should().Throw<GuardException>();
    }

    [Fact]
    public void ImplicitConversions_ReturnUriAndValue()
    {
        var url = new Url("https://example.com");

        string value = url;
        Uri uri = url;

        value.Should().Be("https://example.com/");
        uri.Should().Be(new Uri("https://example.com"));
    }
}
