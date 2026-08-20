using FluentAssertions;
using Nearby.Domain;
using Xunit;

namespace Nearby.Domain.Tests;

public class CategoryTests
{
    [Fact]
    public void Constructor_WithValidValues_SetsProperties()
    {
        var id = Guid.NewGuid();

        var category = new Category(id, CategoryKeys.Supermarket, "Supermarket");

        category.Id.Should().Be(id);
        category.Key.Should().Be(CategoryKeys.Supermarket);
        category.DisplayName.Should().Be("Supermarket");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_WithBlankKey_Throws(string? key)
    {
        var act = () => new Category(Guid.NewGuid(), key!, "Supermarket");

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_WithBlankDisplayName_Throws(string? displayName)
    {
        var act = () => new Category(Guid.NewGuid(), CategoryKeys.Supermarket, displayName!);

        act.Should().Throw<ArgumentException>();
    }
}
