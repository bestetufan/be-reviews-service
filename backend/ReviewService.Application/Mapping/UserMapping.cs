using ReviewService.Domain.Entities;
using ReviewService.Application.Models;

namespace ReviewService.Application.Mapping;

public static class UserMapping
{
    public static UserViewModel ToViewModel(this User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        Role = user.Role,
        CreatedAt = user.CreatedAt
    };

    public static UserProfileViewModel ToProfileViewModel(this User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        Role = user.Role,
        ImageUrl = user.ImageUrl,
        CreatedAt = user.CreatedAt,
        UsernameChangedAt = user.UsernameChangedAt
    };

    // The public profile is read by anyone, so the address stays out of it.
    public static PublicUserProfileViewModel ToPublicProfileViewModel(this User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        ImageUrl = user.ImageUrl,
        CreatedAt = user.CreatedAt
    };
}
