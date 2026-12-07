using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Npgsql;
using NpgsqlTypes;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives item search over HTTP against the real PostgreSQL 16.8 container.
/// Rows are seeded directly through SQL so the tests can use names the create
/// endpoint would refuse (case/diacritic variants) and can generate a few
/// thousand rows cheaply for the query-plan check.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class ItemSearchEndpointTests
{
    private readonly PostgresFixture _postgresFixture;

    public ItemSearchEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task Search_ShouldMatchEveryTurkishSpellingOfCilek()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var categoryId = await SeedCategoryAsync("Fruit");

        await SeedItemAsync(categoryId, "Çilek");
        await SeedItemAsync(categoryId, "ÇİLEK");
        await SeedItemAsync(categoryId, "çilek reçeli");
        await SeedItemAsync(categoryId, "Elma");

        var ascii = await SearchAsync(client, "cilek");
        var uppercase = await SearchAsync(client, "ÇİLEK");
        var lowercase = await SearchAsync(client, "çilek");

        ascii.Select(item => item.Name).Should().BeEquivalentTo("Çilek", "ÇİLEK", "çilek reçeli");
        uppercase.Select(item => item.Id).Should().BeEquivalentTo(ascii.Select(item => item.Id));
        lowercase.Select(item => item.Id).Should().BeEquivalentTo(ascii.Select(item => item.Id));
    }

    [Fact]
    public async Task Search_ShouldTreatDotlessAndDottedIAsTheSameLetter()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var categoryId = await SeedCategoryAsync("Physics");

        await SeedItemAsync(categoryId, "Isı");
        await SeedItemAsync(categoryId, "Elma");

        var dotless = await SearchAsync(client, "ısı");
        var dotted = await SearchAsync(client, "isi");

        dotless.Should().ContainSingle().Which.Name.Should().Be("Isı");
        dotted.Select(item => item.Id).Should().BeEquivalentTo(dotless.Select(item => item.Id));
    }

    [Fact]
    public async Task Search_ShouldTolerateATypoThroughTrigramSimilarity()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var categoryId = await SeedCategoryAsync("Phones");

        await SeedItemAsync(categoryId, "iPhone");
        await SeedItemAsync(categoryId, "AirPods");

        var result = await SearchAsync(client, "iphne");

        result.Should().Contain(item => item.Name == "iPhone");
    }

    [Fact]
    public async Task Search_WithTypo_ShouldReachAWordInsideALongerName()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");
        var books = await SeedCategoryAsync("Books");

        await SeedItemAsync(movies, "Dune");
        await SeedItemAsync(books, "Dune Messiah");

        // Whole-name similarity scores "duns" at 0.2 against "Dune Messiah";
        // word similarity against its first word is what has to carry it.
        var typo = await SearchAsync(client, "duns");
        var missingLetter = await SearchAsync(client, "mesiah");

        typo.Select(item => item.Name).Should().Contain("Dune").And.Contain("Dune Messiah");
        missingLetter.Should().ContainSingle().Which.Name.Should().Be("Dune Messiah");
    }

    [Fact]
    public async Task Search_ShouldCarryTheImageUrlOfTheMatch()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");
        const string imageUrl = "https://image.tmdb.org/t/p/w500/dune.jpg";

        await SeedItemAsync(movies, "Dune", imageUrl: imageUrl);

        var results = await SearchAsync(client, "dune");

        results.Should().ContainSingle().Which.ImageUrl.Should().Be(imageUrl);
    }

    [Fact]
    public async Task Search_WithCategoryFilter_ShouldReturnOnlyThatCategory()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");
        var books = await SeedCategoryAsync("Books");

        await SeedItemAsync(movies, "Dune");
        await SeedItemAsync(books, "Dune Messiah");

        var url = $"/items?pageIndex=1&pageSize=10&categoryId={books}&search=dune";
        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<List<ItemViewModel>>();

        result.Should().ContainSingle().Which.Name.Should().Be("Dune Messiah");
    }

    [Fact]
    public async Task Search_WithoutCategoryFilter_ShouldMatchTheFilmAndTheBook()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");
        var books = await SeedCategoryAsync("Books");

        // "Dune Messiah" lives in another category than the film, so the term
        // has to reach both rows when no category filter is sent.
        await SeedItemAsync(movies, "Dune");
        await SeedItemAsync(books, "Dune Messiah");

        var result = await SearchAsync(client, "dune");

        result.Select(item => item.Name).Should().BeEquivalentTo("Dune", "Dune Messiah");
        result[0].Name.Should().Be("Dune");
    }

    [Fact]
    public async Task Search_WithOversizedPage_ShouldReturnAtMost50Rows()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var categoryId = await SeedCategoryAsync("Bulk");

        await SeedGeneratedItemsAsync(categoryId, count: 60, prefix: "Bulk");

        var result = await SearchAsync(client, "bulk", pageSize: 1000);

        result.Should().HaveCount(50);
    }

    [Fact]
    public async Task Listing_WithoutSearch_ShouldKeepTheRequestedPageSize()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var categoryId = await SeedCategoryAsync("Movies");

        for (var index = 1; index <= 12; index++)
        {
            await SeedItemAsync(categoryId, $"Movie {index}");
        }

        var plain = await client.GetAsync("/items?pageIndex=1&pageSize=2147483647");
        var blankSearch = await client.GetAsync("/items?pageIndex=1&pageSize=2147483647&search=");

        plain.StatusCode.Should().Be(HttpStatusCode.OK);
        blankSearch.StatusCode.Should().Be(HttpStatusCode.OK);

        var plainItems = await plain.Content.ReadFromJsonAsync<List<ItemViewModel>>();
        var blankItems = await blankSearch.Content.ReadFromJsonAsync<List<ItemViewModel>>();

        plainItems.Should().HaveCount(12);
        blankItems.Should().HaveCount(12);
    }

    [Fact]
    public async Task Search_ShouldReturnTheSameShapeAsTheListing()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var categoryId = await SeedCategoryAsync("Movies");

        await SeedItemAsync(
            categoryId,
            "Dune",
            description: "A desert planet",
            releaseDate: new DateTimeOffset(2021, 10, 22, 0, 0, 0, TimeSpan.Zero));

        var searchJson = await client.GetStringAsync("/items?pageIndex=1&pageSize=10&search=dune");
        var listingJson = await client.GetStringAsync("/items?pageIndex=1&pageSize=10");

        using var searchDocument = JsonDocument.Parse(searchJson);
        using var listingDocument = JsonDocument.Parse(listingJson);

        var searchItem = searchDocument.RootElement[0];
        var listingItem = listingDocument.RootElement[0];

        var searchFields = searchItem.EnumerateObject().Select(property => property.Name).ToArray();
        var listingFields = listingItem.EnumerateObject().Select(property => property.Name).ToArray();

        searchFields.Should().BeEquivalentTo(listingFields);
        searchItem.GetProperty("releaseDate").GetString().Should().NotBeNullOrEmpty();
        searchItem.GetProperty("categoryName").GetString().Should().Be("Movies");
    }

    [Fact]
    public async Task Search_ShouldNotRepeatOrSkipRowsAcrossPages()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var categoryId = await SeedCategoryAsync("Ties");

        // Equal-length names give every row the same full-text rank, so the id
        // tiebreaker is the only thing that can keep the pages disjoint.
        await SeedGeneratedItemsAsync(categoryId, count: 30, prefix: "Tie");

        var first = await SearchPageAsync(client, "tie", pageIndex: 1, pageSize: 10);
        var second = await SearchPageAsync(client, "tie", pageIndex: 2, pageSize: 10);
        var third = await SearchPageAsync(client, "tie", pageIndex: 3, pageSize: 10);

        var ids = first.Concat(second).Concat(third).Select(item => item.Id).ToList();

        ids.Should().OnlyHaveUniqueItems().And.HaveCount(30);
    }

    [Fact]
    public async Task Search_ShouldUseTheGinIndexes()
    {
        using var factory = await CreateFactoryAsync();
        var categoryId = await SeedCategoryAsync("Bulk");

        await SeedGeneratedItemsAsync(categoryId, count: 2000, prefix: "Bulk");
        await SeedItemAsync(categoryId, "Needle In A Haystack");

        await using var connection = await OpenConnectionAsync();
        using var transaction = connection.BeginTransaction();

        await using (var command = new NpgsqlCommand("SET LOCAL enable_seqscan = off;", connection, transaction))
        {
            await command.ExecuteNonQueryAsync();
        }

        var fullTextPlan = await ExplainAsync(connection, transaction, """
            SELECT i."Id"
            FROM "item" AS i
            WHERE i."SearchVector" @@ websearch_to_tsquery('simple', immutable_normalize('needle'));
            """);

        var trigramPlan = await ExplainAsync(connection, transaction, """
            SELECT i."Id"
            FROM "item" AS i
            WHERE immutable_normalize('needle') <% immutable_normalize(i."Name");
            """);

        var joinedPlan = await ExplainAsync(connection, transaction, """
            SELECT i."Id", c."Name"
            FROM "item" AS i
            INNER JOIN "category" AS c ON c."Id" = i."CategoryId"
            WHERE i."SearchVector" @@ websearch_to_tsquery('simple', immutable_normalize('needle'))
               OR immutable_normalize(i."Name") % immutable_normalize('needle')
            ORDER BY i."Id"
            LIMIT 10;
            """);

        fullTextPlan.Should().Contain("IX_item_SearchVector").And.NotContain("Seq Scan on item");
        trigramPlan.Should().Contain("IX_item_Name_Trgm").And.NotContain("Seq Scan on item");
        joinedPlan.Should().Contain("Index Scan").And.NotContain("Seq Scan on item");
    }

    [Fact]
    public async Task Search_WithAWholePhrase_ShouldNotMatchNamesThatShareOnlyOneWord()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");

        await SeedItemAsync(movies, "Kill Bill: Volume 1");
        await SeedItemAsync(movies, "To Kill a Mockingbird");
        await SeedItemAsync(movies, "They Will Kill You");

        // The single word still finds all three; the phrase must narrow to the
        // one record whose name carries both words.
        var broad = await SearchAsync(client, "kill");
        var phrase = await SearchAsync(client, "kill bill");
        var typo = await SearchAsync(client, "kill bil");

        broad.Select(item => item.Name).Should().BeEquivalentTo(
            "Kill Bill: Volume 1", "To Kill a Mockingbird", "They Will Kill You");
        phrase.Should().ContainSingle().Which.Name.Should().Be("Kill Bill: Volume 1");
        typo.Should().ContainSingle().Which.Name.Should().Be("Kill Bill: Volume 1");
    }

    [Fact]
    public async Task Search_WithAPhrase_ShouldStillMatchACompoundWord()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");

        await SeedItemAsync(movies, "The Godfather");

        // Each word is compared on its own, so the phrase reaches a name where
        // the words are written together.
        var result = await SearchAsync(client, "god father");

        result.Should().ContainSingle().Which.Name.Should().Be("The Godfather");
    }

    [Fact]
    public async Task Search_WithGenreFilter_ShouldReturnOnlyThatGenre()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");
        var books = await SeedCategoryAsync("Books");

        await SeedItemAsync(movies, "Dune", genres: ["Sci-Fi"]);
        await SeedItemAsync(movies, "Arrival", genres: ["Sci-Fi", "Drama"]);
        await SeedItemAsync(movies, "The Office", genres: ["Comedy"]);
        await SeedItemAsync(books, "Dune Messiah", genres: ["Sci-Fi"]);

        var filtered = await client.GetFromJsonAsync<List<ItemViewModel>>(
            "/items?pageIndex=1&pageSize=10&genre=Sci-Fi");
        var counted = await client.GetFromJsonAsync<int>("/items/count?genre=Sci-Fi");
        var inMovies = await client.GetFromJsonAsync<int>(
            $"/items/count?genre=Sci-Fi&categoryId={movies}");
        var genres = await client.GetFromJsonAsync<List<ItemGenreResult>>("/items/genres");
        var movieGenres = await client.GetFromJsonAsync<List<ItemGenreResult>>(
            $"/items/genres?categoryId={movies}");

        filtered!.Select(item => item.Name).Should().BeEquivalentTo("Dune", "Arrival", "Dune Messiah");
        counted.Should().Be(3);
        inMovies.Should().Be(2);
        genres!.Select(genre => (genre.Name, genre.ItemCount)).Should().Equal(
            ("Sci-Fi", 3), ("Comedy", 1), ("Drama", 1));
        movieGenres!.Select(genre => (genre.Name, genre.ItemCount)).Should().Equal(
            ("Sci-Fi", 2), ("Comedy", 1), ("Drama", 1));
    }

    [Fact]
    public async Task Search_WithMultipleGenres_ShouldUseOrWithoutDuplicatingItemsOrCounts()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");

        await SeedItemAsync(movies, "Dune", genres: ["Sci-Fi"]);
        await SeedItemAsync(movies, "Arrival", genres: ["Drama"]);
        await SeedItemAsync(movies, "Dune Part Two", genres: ["Sci-Fi", "Drama"]);
        await SeedItemAsync(movies, "The Office", genres: ["Comedy"]);

        const string filters = "genre=Sci-Fi&genre=Drama";
        var firstPage = await client.GetFromJsonAsync<List<ItemViewModel>>(
            $"/items?pageIndex=1&pageSize=2&categoryId={movies}&{filters}");
        var secondPage = await client.GetFromJsonAsync<List<ItemViewModel>>(
            $"/items?pageIndex=2&pageSize=2&categoryId={movies}&{filters}");
        var count = await client.GetFromJsonAsync<int>(
            $"/items/count?categoryId={movies}&{filters}");
        var searchResults = await client.GetFromJsonAsync<List<ItemViewModel>>(
            $"/items?pageIndex=1&pageSize=10&categoryId={movies}&search=Dune&{filters}");
        var searchCount = await client.GetFromJsonAsync<int>(
            $"/items/count?categoryId={movies}&search=Dune&{filters}");

        var pagedItems = firstPage!.Concat(secondPage!).ToArray();
        pagedItems.Select(item => item.Id).Should().OnlyHaveUniqueItems();
        pagedItems.Should().HaveCount(3);
        count.Should().Be(3);
        searchResults!.Select(item => item.Name).Should().BeEquivalentTo("Dune", "Dune Part Two");
        searchResults!.Select(item => item.Id).Should().OnlyHaveUniqueItems();
        searchCount.Should().Be(2);
    }

    [Fact]
    public async Task GenreCatalogue_ShouldIncludeGenresNoItemUses()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");

        await SeedItemAsync(movies, "Dune", genres: ["Sci-Fi"]);

        await using (var connection = await OpenConnectionAsync())
        await using (var command = new NpgsqlCommand(
            """INSERT INTO "genre" ("Name", "NormalizedName") VALUES ('Unused', 'unused');""",
            connection))
        {
            await command.ExecuteNonQueryAsync();
        }

        var genres = await client.GetFromJsonAsync<List<GenreViewModel>>("/genres");

        genres!.Select(q => q.Name).Should().Contain("Sci-Fi").And.Contain("Unused");
    }

    [Fact]
    public async Task Search_WithGenreFilter_ShouldIgnoreCaseAndDiacritics()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");

        await SeedItemAsync(movies, "Dune", genres: ["Sci-Fi"]);
        await SeedItemAsync(movies, "Hafta Sonu", genres: ["Çizgi Roman"]);
        await SeedItemAsync(movies, "The Office", genres: ["Comedy"]);

        var lowercase = await client.GetFromJsonAsync<List<ItemViewModel>>(
            "/items?pageIndex=1&pageSize=10&genre=sci-fi");
        var ascii = await client.GetFromJsonAsync<List<ItemViewModel>>(
            "/items?pageIndex=1&pageSize=10&genre=cizgi roman");
        var lowercaseCount = await client.GetFromJsonAsync<int>(
            "/items/count?genre=sci-fi");

        lowercase!.Select(item => item.Name).Should().Equal("Dune");
        ascii!.Select(item => item.Name).Should().Equal("Hafta Sonu");
        lowercaseCount.Should().Be(1);
    }

    [Fact]
    public async Task Search_ShouldCarryTheGenresOfTheMatch()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        var movies = await SeedCategoryAsync("Movies");

        await SeedItemAsync(movies, "Dune", genres: ["Sci-Fi", "Adventure"]);

        var result = await SearchAsync(client, "dune");

        result.Should().ContainSingle().Which.Genres.Should().Equal("Sci-Fi", "Adventure");
    }

    private async Task<ReviewServiceApiFactory> CreateFactoryAsync()
    {
        var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        return factory;
    }

    private static async Task<List<ItemViewModel>> SearchAsync(
        HttpClient client,
        string term,
        int pageSize = 10)
    {
        return await SearchPageAsync(client, term, pageIndex: 1, pageSize);
    }

    private static async Task<List<ItemViewModel>> SearchPageAsync(
        HttpClient client,
        string term,
        int pageIndex,
        int pageSize)
    {
        var url =
            $"/items?pageIndex={pageIndex}&pageSize={pageSize}&search={Uri.EscapeDataString(term)}";
        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return (await response.Content.ReadFromJsonAsync<List<ItemViewModel>>())!;
    }

    private async Task<long> SeedCategoryAsync(string name)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            """INSERT INTO "category" ("Name", "CreatedAt") VALUES (@name, now()) RETURNING "Id";""",
            connection);
        command.Parameters.AddWithValue("name", name);

        return (long)(await command.ExecuteScalarAsync())!;
    }

    private async Task<long> SeedItemAsync(
        long categoryId,
        string name,
        string? description = null,
        DateTimeOffset? releaseDate = null,
        string? imageUrl = null,
        string[]? genres = null)
    {
        await using var connection = await OpenConnectionAsync();
        long itemId;

        await using (var command = new NpgsqlCommand("""
            INSERT INTO "item" ("Name", "Description", "ReleaseDate", "ImageUrl", "CreatedAt", "CategoryId")
            VALUES (@name, @description, @releaseDate, @imageUrl, now(), @categoryId)
            RETURNING "Id";
            """, connection))
        {
            command.Parameters.AddWithValue("name", name);
            command.Parameters.Add(new NpgsqlParameter("description", NpgsqlDbType.Varchar)
            {
                Value = (object?)description ?? DBNull.Value
            });
            command.Parameters.Add(new NpgsqlParameter("releaseDate", NpgsqlDbType.TimestampTz)
            {
                Value = (object?)releaseDate ?? DBNull.Value
            });
            command.Parameters.Add(new NpgsqlParameter("imageUrl", NpgsqlDbType.Varchar)
            {
                Value = (object?)imageUrl ?? DBNull.Value
            });
            command.Parameters.AddWithValue("categoryId", categoryId);

            itemId = (long)(await command.ExecuteScalarAsync())!;
        }

        if (genres is not { Length: > 0 })
        {
            return itemId;
        }

        for (var position = 0; position < genres.Length; position++)
        {
            var genre = genres[position];
            var normalized = genre.Trim().ToLowerInvariant();

            await using var genreCommand = new NpgsqlCommand("""
                INSERT INTO "genre" ("Name", "NormalizedName")
                VALUES (@name, @normalized)
                ON CONFLICT ("NormalizedName") DO NOTHING;
                """, connection);
            genreCommand.Parameters.AddWithValue("name", genre.Trim());
            genreCommand.Parameters.AddWithValue("normalized", normalized);
            await genreCommand.ExecuteNonQueryAsync();

            await using var joinCommand = new NpgsqlCommand("""
                INSERT INTO "item_genre" ("ItemId", "GenreId", "Position")
                SELECT @itemId, "Id", @position FROM "genre" WHERE "NormalizedName" = @normalized
                ON CONFLICT ("ItemId", "GenreId") DO NOTHING;
                """, connection);
            joinCommand.Parameters.AddWithValue("itemId", itemId);
            joinCommand.Parameters.AddWithValue("position", position);
            joinCommand.Parameters.AddWithValue("normalized", normalized);
            await joinCommand.ExecuteNonQueryAsync();
        }

        return itemId;
    }

    private async Task SeedGeneratedItemsAsync(long categoryId, int count, string prefix)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new NpgsqlCommand("""
            INSERT INTO "item" ("Name", "Description", "CreatedAt", "CategoryId")
            SELECT @prefix || ' ' || lpad(g::text, 4, '0'), 'generated item', now(), @categoryId
            FROM generate_series(1, @count) AS g;
            """, connection);

        command.Parameters.AddWithValue("prefix", prefix);
        command.Parameters.AddWithValue("count", count);
        command.Parameters.AddWithValue("categoryId", categoryId);

        await command.ExecuteNonQueryAsync();
    }

    private async Task<NpgsqlConnection> OpenConnectionAsync()
    {
        var connection = new NpgsqlConnection(_postgresFixture.ConnectionString);
        await connection.OpenAsync();

        return connection;
    }

    private static async Task<string> ExplainAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string query)
    {
        await using var command = new NpgsqlCommand($"EXPLAIN {query}", connection, transaction);
        await using var reader = await command.ExecuteReaderAsync();

        var lines = new List<string>();

        while (await reader.ReadAsync())
        {
            lines.Add(reader.GetString(0));
        }

        return string.Join(Environment.NewLine, lines);
    }
}
