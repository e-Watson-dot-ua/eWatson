using eWatson.Primitives.Guards.Exceptions;
using Shouldly;

namespace eWatson.Primitives.Tests.Guards;

public class GuardExceptionTests
{
    [Fact]
    public void Constructor_Default_CreatesException()
    {
        // Act
        var exception = new GuardException();

        // Assert
        exception.ShouldNotBeNull();
        exception.ShouldBeOfType<GuardException>();
        exception.Message.ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public void Constructor_WithMessage_SetsMessage()
    {
        // Arrange
        string expectedMessage = "Test error message";

        // Act
        var exception = new GuardException(expectedMessage);

        // Assert
        exception.Message.ShouldBe(expectedMessage);
    }

    [Fact]
    public void Constructor_WithMessageAndInnerException_SetsBoth()
    {
        // Arrange
        string expectedMessage = "Outer exception";
        var innerException = new InvalidOperationException("Inner exception");

        // Act
        var exception = new GuardException(expectedMessage, innerException);

        // Assert
        exception.Message.ShouldBe(expectedMessage);
        exception.InnerException.ShouldBeSameAs(innerException);
        exception.InnerException.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void GuardException_InheritsFromException()
    {
        // Arrange
        var exception = new GuardException("Test");

        // Assert
        exception.ShouldBeAssignableTo<Exception>();
    }

    [Fact]
    public void GuardException_CanBeCaught()
    {
        // Arrange
        bool wasCaught = false;

        // Act
        try
        {
            throw new GuardException("Test exception");
        }
        catch (GuardException)
        {
            wasCaught = true;
        }

        // Assert
        wasCaught.ShouldBeTrue();
    }

    [Fact]
    public void GuardException_CanBeCaughtAsBaseException()
    {
        // Arrange
        bool wasCaught = false;

        // Act
        try
        {
            throw new GuardException("Test exception");
        }
        catch (Exception ex)
        {
            wasCaught = true;
            ex.ShouldBeOfType<GuardException>();
        }

        // Assert
        wasCaught.ShouldBeTrue();
    }
}
