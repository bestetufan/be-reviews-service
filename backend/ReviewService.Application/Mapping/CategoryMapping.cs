using ReviewService.Domain.Entities;
using ReviewService.Application.Models;

namespace ReviewService.Application.Mapping;

public static class CategoryMapping
{
    public static CategoryViewModel ToViewModel(this Category category) => new()
    {
        Id = category.Id,
        Name = category.Name
    };
}
