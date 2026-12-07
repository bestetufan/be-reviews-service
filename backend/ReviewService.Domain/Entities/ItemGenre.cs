using System.ComponentModel.DataAnnotations.Schema;

namespace ReviewService.Domain.Entities;

/// <summary>
/// The join row between an item and a genre. <see cref="Position"/> preserves
/// the order the administrator picked, which a plain skip navigation cannot
/// express; the item page and the API keep showing genres in that order.
/// </summary>
[Table("item_genre")]
public class ItemGenre
{
    public long ItemId { get; set; }

    public long GenreId { get; set; }

    public int Position { get; set; }

    public Item? Item { get; set; }

    public Genre? Genre { get; set; }
}
