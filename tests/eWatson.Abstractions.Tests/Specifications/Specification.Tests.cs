using System.Linq.Expressions;
using eWatson.Abstractions.Specifications;
using Shouldly;

namespace eWatson.Abstractions.Tests.Specifications;

public class SpecificationTests
{
    private sealed class TestEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    private sealed class TestSpecification : Specification<TestEntity>
    {
        public TestSpecification(Expression<Func<TestEntity, bool>>? criteria = null)
        {
            if (criteria != null)
            {
                Where(criteria);
            }
        }
    }

    [Fact]
    public void ImplicitOperator_WithCriteria_ReturnsExpression()
    {
        // Arrange
        Expression<Func<TestEntity, bool>> expectedCriteria = x => x.IsActive;
        var spec = new TestSpecification(expectedCriteria);

        // Act
        Expression<Func<TestEntity, bool>>? result = spec;

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBeSameAs(expectedCriteria);
    }

    [Fact]
    public void ImplicitOperator_WithoutCriteria_ReturnsAlwaysMatchExpression()
    {
        // Arrange
        var entities = new List<TestEntity>
        {
            new() { Id = 1, IsActive = true },
            new() { Id = 2, IsActive = false }
        };
        var spec = new TestSpecification();

        // Act
        Expression<Func<TestEntity, bool>> result = spec!;

        // Assert — default criteria matches everything
        result.ShouldNotBeNull();
        var matched = entities.AsQueryable().Where(result).ToList();
        matched.Count.ShouldBe(2);
    }

    [Fact]
    public void ImplicitOperator_WithNullSpecification_ReturnsNull()
    {
        // Arrange
        TestSpecification? spec = null;

        // Act
        Expression<Func<TestEntity, bool>>? result = spec;

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void ImplicitOperator_UsedInLinqWhere_FiltersCorrectly()
    {
        // Arrange
        var entities = new List<TestEntity>
        {
            new() { Id = 1, Name = "Active", IsActive = true },
            new() { Id = 2, Name = "Inactive", IsActive = false },
            new() { Id = 3, Name = "Active2", IsActive = true }
        };

        var spec = new TestSpecification(x => x.IsActive);

        // Act
        Expression<Func<TestEntity, bool>> expression = spec!;
        var result = entities.AsQueryable().Where(expression).ToList();

        // Assert
        result.Count.ShouldBe(2);
        result.ShouldAllBe(e => e.IsActive);
    }

    [Fact]
    public void ImplicitOperator_WithComplexCriteria_PreservesLogic()
    {
        // Arrange
        Expression<Func<TestEntity, bool>> complexCriteria =
            x => x.IsActive && x.Name.StartsWith("Test");
        var spec = new TestSpecification(complexCriteria);

        // Act
        Expression<Func<TestEntity, bool>>? result = spec;

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBeSameAs(complexCriteria);

        // Verify the expression works
        var compiledExpression = result!.Compile();
        compiledExpression(new TestEntity
        {
            Id = 1,
            Name = "TestEntity",
            IsActive = true
        }).ShouldBeTrue();

        compiledExpression(new TestEntity
        {
            Id = 2,
            Name = "OtherEntity",
            IsActive = true
        }).ShouldBeFalse();
    }

    [Fact]
    public void ImplicitOperator_AssignedToVariable_WorksCorrectly()
    {
        // Arrange
        var spec = new TestSpecification(x => x.Id > 10);

        // Act
        Expression<Func<TestEntity, bool>>? expression = spec;
        var compiled = expression?.Compile();

        // Assert
        compiled.ShouldNotBeNull();
        compiled!(new TestEntity { Id = 15 }).ShouldBeTrue();
        compiled(new TestEntity { Id = 5 }).ShouldBeFalse();
    }

    [Fact]
    public void ImplicitOperator_CriteriaProperty_ReturnsSameExpression()
    {
        // Arrange
        Expression<Func<TestEntity, bool>> criteria = x => x.IsActive;
        var spec = new TestSpecification(criteria);

        // Act
        Expression<Func<TestEntity, bool>>? implicitResult = spec;
        var propertyResult = spec.Criteria;

        // Assert
        implicitResult.ShouldBeSameAs(propertyResult);
        implicitResult.ShouldBeSameAs(criteria);
    }
}
