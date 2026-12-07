namespace ReviewService.Application.Models;

/// <summary>
/// The thin projection behind the item picker: a label and the id the form
/// submits, and nothing else. It is materialized by <c>Database.SqlQuery</c>, so
/// the setters stay public.
/// </summary>
public class ItemOptionResult
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;
}
