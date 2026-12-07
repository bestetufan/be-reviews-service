using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Infrastructure.Repositories;

public class GenreRepository(ReviewServiceDbContext context) : IGenreRepository
{
    public async Task<IReadOnlyCollection<GenreManagementViewModel>> GetAllForManagementAsync(
        CancellationToken ct)
    {
        return await context.Genres
            .AsNoTracking()
            .OrderBy(genre => genre.NormalizedName)
            .ThenBy(genre => genre.Name)
            .Select(genre => new GenreManagementViewModel
            {
                Id = genre.Id,
                Name = genre.Name,
                ItemCount = genre.ItemGenres.Select(itemGenre => itemGenre.ItemId).Distinct().Count()
            })
            .ToListAsync(ct);
    }

    public Task<Genre?> GetByIdAsync(long id, CancellationToken ct) =>
        context.Genres.FirstOrDefaultAsync(genre => genre.Id == id, ct);

    public async Task<string> NormalizeNameAsync(string name, CancellationToken ct)
    {
        var normalized = await context.Database
            .SqlQuery<string>($"SELECT immutable_normalize({name}::text) AS \"Value\"")
            .SingleAsync(ct);

        if (normalized.Length > Genre.MaxNameLength)
        {
            throw new InvalidGenreNameException(
                $"Genre names must be between 1 and {Genre.MaxNameLength} characters.");
        }

        return normalized;
    }

    public Task<bool> AnyByNormalizedNameAsync(
        string normalizedName,
        long? excludeId,
        CancellationToken ct)
    {
        var query = context.Genres.Where(genre => genre.NormalizedName == normalizedName);
        if (excludeId is { } id)
        {
            query = query.Where(genre => genre.Id != id);
        }

        return query.AnyAsync(ct);
    }

    public Task<int> CountItemsAsync(long genreId, CancellationToken ct) =>
        context.ItemGenres
            .Where(itemGenre => itemGenre.GenreId == genreId)
            .Select(itemGenre => itemGenre.ItemId)
            .Distinct()
            .CountAsync(ct);

    public async Task<long> AddAsync(Genre genre, CancellationToken ct)
    {
        await context.Genres.AddAsync(genre, ct);
        await SaveChangesAsync(ct);
        return genre.Id;
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new GenreExistsException(
                "A genre with the same normalized name already exists.",
                exception);
        }
    }

    public async Task DeleteAsync(Genre genre, CancellationToken ct)
    {
        context.Genres.Remove(genre);
        try
        {
            await context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new GenreHasItemsException(exception);
        }
    }
}
