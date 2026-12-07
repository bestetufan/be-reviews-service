namespace ReviewService.Application.Models;

/// <summary>
/// The thin projection an item search returns. It carries exactly the columns
/// the endpoints use, so matching never loads an entity or its navigation
/// property. The setters stay public because <c>Database.SqlQuery</c>
/// materializes an unmapped type by assigning every column by name.
/// </summary>
public class ItemSearchResult
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTimeOffset? ReleaseDate { get; set; }

    public string? ImageUrl { get; set; }

    public List<string> Genres { get; set; } = [];

    public long CategoryId { get; set; }

    public string? CategoryName { get; set; }

    /// <summary>
    /// Combined full-text and trigram score. It only orders the rows and is
    /// never exposed by an endpoint.
    /// </summary>
    public double Rank { get; set; }
}
