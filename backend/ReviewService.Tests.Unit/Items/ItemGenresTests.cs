using FluentAssertions;
using ReviewService.Application.Items;

namespace ReviewService.Tests.Unit.Items;

public class ItemGenresTests
{
    [Fact]
    public void Normalize_ShouldTrimDropBlanksAndCollapseCaseInsensitiveDuplicates()
    {
        var result = ItemGenres.Normalize([" Sci-Fi ", "sci-fi", "  ", "Drama"]);

        result.Should().Equal("Sci-Fi", "Drama");
    }

    [Theory]
    [InlineData("Sci-Fi")]
    [InlineData("Çizgi Roman")]
    [InlineData("a")]
    public void IsValidName_ShouldAcceptAPlainName(string name)
    {
        ItemGenres.IsValidName(name).Should().BeTrue();
    }

    [Theory]
    [InlineData("Sci-Fi, Drama")]
    [InlineData("Sci-Fi;Drama")]
    [InlineData("Sci-Fi|Drama")]
    [InlineData("Sci-Fi\r\nDrama")]
    [InlineData("   ")]
    [InlineData(null)]
    public void IsValidName_ShouldRefuseSeparatorsBlankNamesAndNull(string? name)
    {
        ItemGenres.IsValidName(name).Should().BeFalse();
    }

    [Fact]
    public void IsValidName_ShouldRefuseANameOverTheLengthBound()
    {
        ItemGenres.IsValidName(new string('a', ItemGenres.MaxLength + 1))
            .Should().BeFalse();
    }

    [Fact]
    public void Attribute_ShouldAcceptAtMostTenEntries()
    {
        var attribute = new ItemGenresAttribute();

        attribute.IsValid(Enumerable.Range(1, ItemGenres.MaxGenres)
            .Select(index => $"genre {index}").ToArray()).Should().BeTrue();

        attribute.IsValid(Enumerable.Range(1, ItemGenres.MaxGenres + 1)
            .Select(index => $"genre {index}").ToArray()).Should().BeFalse();
    }

    [Fact]
    public void Attribute_ShouldRefuseAnEntryThatCarriesASeparator()
    {
        var attribute = new ItemGenresAttribute();

        attribute.IsValid(new[] { "Sci-Fi, Drama" }).Should().BeFalse();
    }
}
