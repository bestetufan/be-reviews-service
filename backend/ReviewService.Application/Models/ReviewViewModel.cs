namespace ReviewService.Application.Models;

public class ReviewViewModel
{
    public long Id { get; init; }

    public required string Title { get; set; }

    public string? Review { get; set; }

    public byte Rating { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public required long UserId { get; set; }

    /// <summary>
    /// The author's display name and photo. Populated by the read endpoints;
    /// a create response does not need them because the client refetches the
    /// item page afterwards.
    /// </summary>
    public string? Username { get; init; }

    public string? UserImageUrl { get; init; }

    /// <summary>
    /// True when the author deleted the account. The username is then the
    /// tombstone label and the profile link must not be offered.
    /// </summary>
    public bool IsDeleted { get; init; }

    public required long ItemId { get; set; }
}
