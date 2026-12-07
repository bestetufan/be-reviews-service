using Microsoft.EntityFrameworkCore;
using ReviewService.Domain.Entities;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Infrastructure.Repositories;

/// <summary>
/// Persistence for the Review aggregate. It stores and loads rows only; the
/// not-found decision, the ownership scope and the idempotent delete live in
/// the use cases. The aggregate carries no unique index and no children, so
/// there is no constraint translation to keep here as a safety net.
/// </summary>
public class ReviewRepository : IReviewRepository
{
    private readonly ReviewServiceDbContext _context;

    public ReviewRepository(ReviewServiceDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyCollection<Review>> GetByUserIdAsync(long userId, CancellationToken ct)
    {
        var reviews = await _context.Reviews
            .Where(q => q.UserId == userId)
            .Include(q => q.User)
            .ToListAsync(ct);

        return reviews
            .OrderByDescending(q => q.CreatedAt)
            .ThenByDescending(q => q.Id)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<Review>> GetByItemIdAsync(long itemId, CancellationToken ct)
    {
        var reviews = await _context.Reviews
            .Where(q => q.ItemId == itemId)
            .Include(q => q.User)
            .ToListAsync(ct);

        return reviews
            .OrderByDescending(q => q.CreatedAt)
            .ThenByDescending(q => q.Id)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<ItemRatingSummary>> GetRatingSummariesAsync(
        IReadOnlyCollection<long> itemIds,
        CancellationToken ct)
    {
        if (itemIds.Count == 0)
        {
            return Array.Empty<ItemRatingSummary>();
        }

        return await _context.Reviews
            .Where(q => itemIds.Contains(q.ItemId))
            .GroupBy(q => q.ItemId)
            .Select(group => new ItemRatingSummary
            {
                ItemId = group.Key,
                AverageRating = group.Average(q => (double)q.Rating),
                ReviewCount = group.Count()
            })
            .ToListAsync(ct);
    }

    public async Task<Review?> GetByIdAsync(long id, CancellationToken ct)
    {
        return await _context.Reviews
            .Include(q => q.User)
            .FirstOrDefaultAsync(q => q.Id == id, ct);
    }

    public async Task<long> AddAsync(Review review, CancellationToken ct)
    {
        await _context.Reviews.AddAsync(review, ct);
        await _context.SaveChangesAsync(ct);

        return review.Id;
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Review review, CancellationToken ct)
    {
        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync(ct);
    }
}
