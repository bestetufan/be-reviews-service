using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ReviewService.Domain.Entities;
using ReviewService.Application.Repositories;

namespace ReviewService.Infrastructure.Seed;

public class ReviewServiceSeeder
{
    public const string DemoUsername = "demo";
    // Development-only demo account. Never enable SeedData on a public instance.
    public const string DemoPassword = "demo1234";
    public const string DemoEmail = "demo@example.com";

    private static readonly string[] CategoryNames =
    {
        "Series",
        "Movies",
        "Anime",
        "Books",
        "Games",
        "POIs"
    };

    private static readonly SeedItem[] Items =
    {
        new("Dune", "Movies", "Paul Atreides joins the Fremen to reclaim Arrakis.",
            new DateTimeOffset(2021, 10, 22, 0, 0, 0, TimeSpan.Zero),
            ["Sci-Fi", "Adventure"]),
        new("Heat", "Movies", "A detective and a crew of thieves circle each other in Los Angeles.",
            new DateTimeOffset(1995, 12, 15, 0, 0, 0, TimeSpan.Zero),
            ["Crime", "Thriller"]),
        new("Spirited Away", "Movies", "A girl works in a bathhouse for spirits to free her parents.",
            new DateTimeOffset(2001, 7, 20, 0, 0, 0, TimeSpan.Zero),
            ["Fantasy", "Animation"]),
        new("The Bear", "Series", "A young chef runs his family's sandwich shop.",
            new DateTimeOffset(2022, 6, 23, 0, 0, 0, TimeSpan.Zero),
            ["Drama", "Comedy"]),
        new("Severance", "Series", "Office workers separate their work memories from their lives.",
            new DateTimeOffset(2022, 2, 18, 0, 0, 0, TimeSpan.Zero),
            ["Sci-Fi", "Thriller"]),
        new("The Hobbit", "Books", "Bilbo Baggins joins a quest to reclaim a mountain from a dragon.",
            new DateTimeOffset(1937, 9, 21, 0, 0, 0, TimeSpan.Zero),
            ["Fantasy", "Adventure"]),
        new("Dune Messiah", "Books", "Paul Atreides rules an empire and faces a conspiracy.",
            new DateTimeOffset(1969, 10, 15, 0, 0, 0, TimeSpan.Zero),
            ["Sci-Fi", "Drama"]),
        new("Hades", "Games", "Zagreus fights his way out of the underworld.",
            new DateTimeOffset(2020, 9, 17, 0, 0, 0, TimeSpan.Zero),
            ["Action", "Roguelike"]),
        new("Outer Wilds", "Games", "An astronaut explores a solar system stuck in a time loop.",
            new DateTimeOffset(2019, 5, 28, 0, 0, 0, TimeSpan.Zero),
            ["Adventure", "Mystery"]),
        new("Sagrada Família", "POIs", "Gaudí's unfinished basilica in Barcelona.", null,
            ["Architecture", "Travel"]),
        new("Machu Picchu", "POIs", "A fifteenth-century Inca citadel in the Andes.", null,
            ["History", "Travel"])
    };

    private readonly ReviewServiceDbContext _context;
    private readonly IUserRepository _userRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ReviewServiceSeeder> _logger;

    public ReviewServiceSeeder(
        ReviewServiceDbContext context,
        IUserRepository userRepository,
        TimeProvider timeProvider,
        ILogger<ReviewServiceSeeder> logger)
    {
        _context = context;
        _userRepository = userRepository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();

        var categoriesByName = (await _context.Categories.ToListAsync(cancellationToken))
            .GroupBy(q => q.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(q => q.Key, q => q.First(), StringComparer.OrdinalIgnoreCase);
        var newCategories = 0;

        foreach (var name in CategoryNames)
        {
            if (categoriesByName.ContainsKey(name))
                continue;

            var category = new Category
            {
                Name = name,
                CreatedAt = now
            };

            _context.Categories.Add(category);
            categoriesByName[name] = category;
            newCategories++;
        }

        if (newCategories > 0)
            await _context.SaveChangesAsync(cancellationToken);

        // The seed items share genres, so the catalogue rows are created once
        // and each item points at them through the join table.
        var genresByNormalizedName = (await _context.Genres.ToListAsync(cancellationToken))
            .ToDictionary(q => q.NormalizedName, StringComparer.Ordinal);
        var newGenres = 0;

        foreach (var name in Items
                     .SelectMany(seed => seed.Genres ?? [])
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var normalized = Genre.NormalizeName(name);

            if (genresByNormalizedName.ContainsKey(normalized))
                continue;

            var genre = new Genre
            {
                Name = name.Trim(),
                NormalizedName = normalized
            };

            _context.Genres.Add(genre);
            genresByNormalizedName[normalized] = genre;
            newGenres++;
        }

        if (newGenres > 0)
            await _context.SaveChangesAsync(cancellationToken);

        var itemNames = (await _context.Items
                .Select(q => q.Name)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var newItems = 0;

        foreach (var seed in Items)
        {
            if (itemNames.Contains(seed.Name))
                continue;

            _context.Items.Add(new Item
            {
                Name = seed.Name,
                Description = seed.Description,
                ReleaseDate = seed.ReleaseDate,
                ItemGenres = (seed.Genres ?? [])
                    .Select((name, index) => new ItemGenre
                    {
                        Genre = genresByNormalizedName[Genre.NormalizeName(name)],
                        Position = index
                    })
                    .ToList(),
                CategoryId = categoriesByName[seed.CategoryName].Id,
                CreatedAt = now
            });
            itemNames.Add(seed.Name);
            newItems++;
        }

        if (newItems > 0)
            await _context.SaveChangesAsync(cancellationToken);

        var demoUserCreated = false;

        if (!await _context.Users.AnyAsync(q => q.Username == DemoUsername, cancellationToken))
        {
            var demo = await _userRepository.RegisterWithUsernameAsync(
                DemoUsername, DemoPassword, DemoEmail, cancellationToken);

            // The demo account is part of the seed, not a registration: there is
            // nobody to click the activation link, so it starts confirmed.
            demo.IsEmailConfirmed = true;
            await _context.SaveChangesAsync(cancellationToken);

            demoUserCreated = true;
        }

        _logger.LogInformation(
            "Seed data applied: {Categories} categories, {Items} items, demo user created: {DemoUserCreated}",
            newCategories,
            newItems,
            demoUserCreated);
    }

    private sealed record SeedItem(
        string Name,
        string CategoryName,
        string Description,
        DateTimeOffset? ReleaseDate,
        string[]? Genres = null);
}
