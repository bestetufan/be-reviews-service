using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Items;

public class CreateItemHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly IItemRepository _itemRepository;

    public CreateItemHandler(TimeProvider timeProvider, IItemRepository itemRepository)
    {
        _timeProvider = timeProvider;
        _itemRepository = itemRepository;
    }

    public async Task<ItemViewModel> HandleAsync(ItemCreateModel model, CancellationToken ct)
    {
        if (await _itemRepository.AnyByNameAndCategoryAsync(
                model.Name, model.CategoryId, excludeId: null, ct))
        {
            throw new ItemExistsException("Item with the same name already exists in this category");
        }

        var normalizedGenres = ItemGenres.Normalize(model.Genres);
        IReadOnlyCollection<Genre> genres = normalizedGenres.Count == 0
            ? Array.Empty<Genre>()
            : await _itemRepository.GetOrCreateGenresAsync(normalizedGenres, ct);

        var newItem = new Item
        {
            Name = model.Name,
            Description = model.Description,
            ReleaseDate = model.ReleaseDate,
            ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim(),
            ItemGenres = genres
                .Select((genre, index) => new ItemGenre
                {
                    Genre = genre,
                    Position = index
                })
                .ToList(),
            CreatedAt = _timeProvider.GetUtcNow(),
            CategoryId = model.CategoryId
        };

        var itemId = await _itemRepository.AddAsync(newItem, ct);

        // The category name is not part of the request, so read the stored row back.
        Item createdItem = await _itemRepository.GetByIdAsync(itemId, ct)
            ?? throw new EntityNotFoundException($"No record found with id {itemId}");

        return createdItem.ToViewModel();
    }
}
