using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Items;

public class UpdateItemHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly IItemRepository _itemRepository;

    public UpdateItemHandler(TimeProvider timeProvider, IItemRepository itemRepository)
    {
        _timeProvider = timeProvider;
        _itemRepository = itemRepository;
    }

    public async Task HandleAsync(long id, ItemUpdateModel model, CancellationToken ct)
    {
        Item item = await _itemRepository.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException($"No record found with id {id}");

        if (await _itemRepository.AnyByNameAndCategoryAsync(
                model.Name, model.CategoryId, excludeId: id, ct))
        {
            throw new ItemExistsException("Item with the same name already exists in this category");
        }

        var normalizedGenres = ItemGenres.Normalize(model.Genres);
        IReadOnlyCollection<Genre> genres = normalizedGenres.Count == 0
            ? Array.Empty<Genre>()
            : await _itemRepository.GetOrCreateGenresAsync(normalizedGenres, ct);

        // The loaded entity is tracked, so only the editable fields change. No
        // _context.Update(entity): the id and the creation timestamp stay put.
        item.Name = model.Name;
        item.Description = model.Description;
        item.ReleaseDate = model.ReleaseDate;
        item.ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim();
        ApplyGenres(item, genres);
        item.CategoryId = model.CategoryId;
        item.UpdatedAt = _timeProvider.GetUtcNow();

        await _itemRepository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Reconciles the join rows in place. Reusing a row for a genre that stays
    /// avoids deleting and re-inserting the same composite key in one save,
    /// which EF tracks as two conflicting instances.
    /// </summary>
    private static void ApplyGenres(Item item, IReadOnlyCollection<Genre> genres)
    {
        var desired = genres
            .Select(genre => genre.NormalizedName)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var join in item.ItemGenres
                     .Where(join => join.Genre is null || !desired.Contains(join.Genre.NormalizedName))
                     .ToList())
        {
            item.ItemGenres.Remove(join);
        }

        var index = 0;

        foreach (var genre in genres)
        {
            var existing = item.ItemGenres.FirstOrDefault(join =>
                join.Genre?.NormalizedName == genre.NormalizedName);

            if (existing is null)
            {
                item.ItemGenres.Add(new ItemGenre
                {
                    Genre = genre,
                    Position = index
                });
            }
            else
            {
                existing.Position = index;
            }

            index++;
        }
    }
}
