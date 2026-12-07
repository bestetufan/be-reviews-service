namespace ReviewService.Application.Models;

/// <summary>
/// One choice in the administrator's item picker: the label the list shows and
/// the id the form submits. Nothing else travels, so a search on every keystroke
/// stays cheap however large the catalogue grows.
/// </summary>
public class ItemOptionViewModel
{
    public long Id { get; init; }

    public required string Name { get; init; }

    public required string CategoryName { get; init; }
}
