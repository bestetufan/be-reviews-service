using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.Users;
using ReviewService.Infrastructure.Options;
using ReviewService.Domain.Entities;
using ReviewService.Infrastructure;

namespace ReviewService.Tests.Integration;

[Collection(PostgreSqlCollection.Name)]
public class AccountDeletionEndpointTests
{
    private const string Password = "Secret123!";
    private const string Email = "delete-me@integration.test";

    private readonly PostgresFixture _postgresFixture;

    public AccountDeletionEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task DeleteMe_ShouldTombstoneTheAccountAndRemoveItsPrivateRows()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();
        var tokens = await RegisterAndSignInAsync(factory, client, Email);
        var userId = await FindUserIdByEmailAsync(factory, Email);
        var itemId = await SeedPrivateRowsAsync(factory, userId);

        var response = await DeleteAsync(client, "/users/me", Password);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();

            var user = await context.Users.SingleAsync(q => q.Id == userId);
            user.Email.Should().Be($"deleted-{userId}@example.invalid");
            user.Username.Should().Be($"deleted_{userId}");
            user.PasswordHash.Should().BeEmpty();
            user.DeletedAt.Should().NotBeNull();

            (await context.Watchlists.CountAsync(q => q.UserId == userId)).Should().Be(0);
            (await context.UserLists.CountAsync(q => q.UserId == userId)).Should().Be(0);
            (await context.UserListItems.CountAsync(q => q.ItemId == itemId)).Should().Be(0);
            (await context.PasswordResetTokens.CountAsync(q => q.UserId == userId)).Should().Be(0);
            (await context.EmailVerificationTokens.CountAsync(q => q.UserId == userId)).Should().Be(0);
        }

        // Every read path treats a tombstone as a missing account, and the old
        // credentials and refresh token stop working. The stamp rotation also
        // makes the existing OnTokenValidated check reject the access token the
        // client still holds.
        (await client.GetAsync($"/users/{userId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await client.GetAsync("/users/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await LoginAsync(client, Email, Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await RefreshAsync(client, tokens.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteMe_WithALocalProfilePhoto_ShouldClearTheUrlAndDeleteTheFile()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();
        await RegisterAndSignInAsync(factory, client, Email);
        var userId = await FindUserIdByEmailAsync(factory, Email);
        using var photo = await CreateLocalPhotoAsync(factory);
        await SetProfileImageUrlAsync(factory, userId, photo.Url);

        var response = await DeleteAsync(client, "/users/me", Password);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        File.Exists(photo.Path).Should().BeFalse();
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
        (await context.Users.Where(q => q.Id == userId).Select(q => q.ImageUrl).SingleAsync())
            .Should().BeNull();
    }

    [Fact]
    public async Task DeleteMe_WithAnExternalProfileUrl_ShouldNotDeleteLocalFiles()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();
        await RegisterAndSignInAsync(factory, client, Email);
        var userId = await FindUserIdByEmailAsync(factory, Email);
        using var photo = await CreateLocalPhotoAsync(factory);
        var externalUrl = $"https://images.example.test/{Path.GetFileName(photo.Path)}";
        await SetProfileImageUrlAsync(factory, userId, externalUrl);

        var response = await DeleteAsync(client, "/users/me", Password);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        File.Exists(photo.Path).Should().BeTrue();
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
        (await context.Users.Where(q => q.Id == userId).Select(q => q.ImageUrl).SingleAsync())
            .Should().BeNull();
    }

    [Fact]
    public async Task DeleteMe_WhenProfilePhotoFileIsLocked_ShouldStillDeleteTheAccount()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();
        await RegisterAndSignInAsync(factory, client, Email);
        var userId = await FindUserIdByEmailAsync(factory, Email);
        using var photo = await CreateLocalPhotoAsync(factory);
        await SetProfileImageUrlAsync(factory, userId, photo.Url);

        using (new FileStream(photo.Path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var response = await DeleteAsync(client, "/users/me", Password);
            response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
        var deletedUser = await context.Users.SingleAsync(q => q.Id == userId);
        deletedUser.DeletedAt.Should().NotBeNull();
        deletedUser.ImageUrl.Should().BeNull();
    }

    [Fact]
    public async Task DeleteMe_WithAPathOutsideTheImageDirectory_ShouldNotDeleteThatFile()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();
        await RegisterAndSignInAsync(factory, client, Email);
        var userId = await FindUserIdByEmailAsync(factory, Email);
        var options = factory.Services.GetRequiredService<IOptions<ProfileImageOptions>>().Value;
        var directory = Path.GetFullPath(options.Directory);
        var fileName = $"{Guid.NewGuid():N}.png";
        var outsideDirectory = Directory.GetParent(directory)!.FullName;
        var outsidePath = Path.Combine(outsideDirectory, fileName);
        var prefix =
            $"{options.PublicBaseUrl.TrimEnd('/')}/{options.RequestPath.Trim('/')}/";
        using var outsideFile = new TestProfilePhoto($"{prefix}../{fileName}", outsidePath);
        await File.WriteAllBytesAsync(outsidePath, [1, 2, 3]);
        await SetProfileImageUrlAsync(factory, userId, outsideFile.Url);

        var response = await DeleteAsync(client, "/users/me", Password);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        File.Exists(outsidePath).Should().BeTrue();
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
        (await context.Users.Where(q => q.Id == userId).Select(q => q.ImageUrl).SingleAsync())
            .Should().BeNull();
    }

    [Fact]
    public async Task DeleteMe_WithAWrongPassword_ShouldReturnUnauthorizedAndKeepTheAccount()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();
        await RegisterAndSignInAsync(factory, client, Email);
        var userId = await FindUserIdByEmailAsync(factory, Email);

        var response = await DeleteAsync(client, "/users/me", "NotThePassword1!");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
            var user = await context.Users.SingleAsync(q => q.Id == userId);
            user.DeletedAt.Should().BeNull();
            user.Email.Should().Be(Email);
            user.PasswordHash.Should().StartWith("$2");
        }

        (await LoginAsync(client, Email, Password)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DeleteByAdmin_ShouldTombstoneAnotherAccount()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var target = factory.CreateClient();
        await RegisterAndSignInAsync(factory, target, Email);
        var targetId = await FindUserIdByEmailAsync(factory, Email);

        using var admin = factory.CreateClient();
        await SignInAdminAsync(admin);

        var response = await admin.DeleteAsync($"/users/{targetId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoginAsync(target, Email, Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateRole_OnADeletedAccount_ShouldReturnNotFound()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var target = factory.CreateClient();
        await RegisterAndSignInAsync(factory, target, Email);
        var targetId = await FindUserIdByEmailAsync(factory, Email);

        using var admin = factory.CreateClient();
        await SignInAdminAsync(admin);
        (await admin.DeleteAsync($"/users/{targetId}")).StatusCode
            .Should().Be(HttpStatusCode.NoContent);

        var response = await admin.PutAsJsonAsync(
            $"/admin/users/{targetId}/role",
            new { role = "Admin" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteSelfAsAdmin_ShouldBeRefusedOnBothPaths()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var admin = factory.CreateClient();
        await SignInAdminAsync(admin);
        var adminId = await FindUserIdByEmailAsync(factory, ReviewServiceApiFactory.AdminEmail);

        var throughMe = await DeleteAsync(
            admin,
            "/users/me",
            ReviewServiceApiFactory.AdminPassword);

        throughMe.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var throughAdminPath = await admin.DeleteAsync($"/users/{adminId}");

        throughAdminPath.StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await admin.GetAsync("/users/me")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DeleteMe_ShouldKeepReviewsAndShowTheDeletedUserLabel()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();
        await RegisterAndSignInAsync(factory, client, Email);
        var itemId = await SeedItemAsync(factory);

        var reviewResponse = await client.PostAsJsonAsync("/reviews", new
        {
            title = "Leaves a trace",
            review = "The review stays after the author is gone.",
            rating = 4,
            itemId
        });
        reviewResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var deletion = await DeleteAsync(client, "/users/me", Password);
        deletion.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var anonymous = factory.CreateClient();
        var reviews = await anonymous.GetFromJsonAsync<List<ReviewViewModel>>(
            $"/items/{itemId}/reviews");

        reviews.Should().ContainSingle();
        reviews![0].Username.Should().Be(ReviewMapping.DeletedUserLabel);
        reviews[0].UserImageUrl.Should().BeNull();
        reviews[0].IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteMe_ShouldFreeTheEmailAndUsernameForANewRegistration()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        const string email = "comeback@integration.test";

        using var client = factory.CreateClient();
        await RegisterAndSignInAsync(factory, client, email);
        var oldId = await FindUserIdByEmailAsync(factory, email);

        string oldUsername;
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
            oldUsername = await context.Users
                .Where(q => q.Id == oldId)
                .Select(q => q.Username)
                .SingleAsync();
        }

        var deletion = await DeleteAsync(client, "/users/me", Password);
        deletion.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // The tombstone renamed the row, so the address and the handle are no
        // longer taken. Registering with the same address derives the same
        // handle again.
        var registration = await client.PostAsJsonAsync("/users/register", new
        {
            email,
            password = Password
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await factory.ConfirmEmailAsync(email);

        (await LoginAsync(client, email, Password)).StatusCode.Should().Be(HttpStatusCode.OK);

        var newId = await FindUserIdByEmailAsync(factory, email);
        newId.Should().NotBe(oldId);

        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();

            var oldUser = await context.Users.SingleAsync(q => q.Id == oldId);
            oldUser.Email.Should().Be($"deleted-{oldId}@example.invalid");
            oldUser.Username.Should().Be($"deleted_{oldId}");

            var newUser = await context.Users.SingleAsync(q => q.Id == newId);
            newUser.Email.Should().Be(email);
            newUser.Username.Should().Be(oldUsername);
            newUser.DeletedAt.Should().BeNull();
        }
    }

    /// <summary>
    /// The five deletes and the tombstone write share one transaction. A trigger
    /// fails the password-reset delete, which runs after the watchlist and list
    /// deletes, so the test proves those earlier statements were rolled back too
    /// instead of surviving as separate auto-committed commands.
    /// </summary>
    [Fact]
    public async Task DeleteAccountAsync_WhenADeleteFailsMidway_ShouldRollBackEveryDelete()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        var adminId = await FindUserIdByEmailAsync(
            factory,
            ReviewServiceApiFactory.AdminEmail);
        long userId;
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            var user = await users.RegisterAsync(
                "rollback@integration.test",
                Password,
                CancellationToken.None);
            userId = user.Id;
        }

        var itemId = await SeedPrivateRowsAsync(factory, userId);
        using var photo = await CreateLocalPhotoAsync(factory);
        await SetProfileImageUrlAsync(factory, userId, photo.Url);

        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();

            await context.Database.ExecuteSqlRawAsync(
                "DROP TRIGGER IF EXISTS fail_password_reset_delete ON password_resets;");
            await context.Database.ExecuteSqlRawAsync(
                "DROP FUNCTION IF EXISTS fail_password_reset_delete();");
            await context.Database.ExecuteSqlRawAsync(
                "CREATE FUNCTION fail_password_reset_delete() RETURNS trigger LANGUAGE plpgsql "
                + "AS $$ BEGIN RAISE EXCEPTION 'forced failure for the rollback test'; END; $$;");
            await context.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER fail_password_reset_delete BEFORE DELETE ON password_resets "
                + "FOR EACH ROW EXECUTE FUNCTION fail_password_reset_delete();");
        }

        try
        {
            using var scope = factory.Services.CreateScope();
            var deleteAccount = scope.ServiceProvider.GetRequiredService<DeleteAccountHandler>();

            Func<Task> act = () => deleteAccount.HandleByAdminAsync(
                adminId,
                userId,
                CancellationToken.None);

            await act.Should()
                .ThrowAsync<NpgsqlException>()
                .WithMessage("*forced failure for the rollback test*");
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();

            await context.Database.ExecuteSqlRawAsync(
                "DROP TRIGGER IF EXISTS fail_password_reset_delete ON password_resets;");
            await context.Database.ExecuteSqlRawAsync(
                "DROP FUNCTION IF EXISTS fail_password_reset_delete();");
        }

        using var verificationScope = factory.Services.CreateScope();
        var verificationContext = verificationScope.ServiceProvider
            .GetRequiredService<ReviewServiceDbContext>();

        var saved = await verificationContext.Users.SingleAsync(q => q.Id == userId);
        saved.Email.Should().Be("rollback@integration.test");
        saved.Username.Should().Be("rollback");
        saved.PasswordHash.Should().NotBeEmpty();
        saved.DeletedAt.Should().BeNull();
        saved.ImageUrl.Should().Be(photo.Url);
        File.Exists(photo.Path).Should().BeTrue();

        (await verificationContext.Watchlists.CountAsync(q => q.UserId == userId)).Should().Be(1);
        (await verificationContext.UserLists.CountAsync(q => q.UserId == userId)).Should().Be(1);
        (await verificationContext.UserListItems.CountAsync(q => q.ItemId == itemId)).Should().Be(1);
        (await verificationContext.PasswordResetTokens.CountAsync(q => q.UserId == userId)).Should().Be(1);
        (await verificationContext.EmailVerificationTokens.CountAsync(q => q.UserId == userId)).Should().Be(1);
    }

    private static async Task<LoginResponse> RegisterAndSignInAsync(
        ReviewServiceApiFactory factory,
        HttpClient client,
        string email)
    {
        var registration = await client.PostAsJsonAsync("/users/register", new
        {
            email,
            password = Password
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await factory.ConfirmEmailAsync(email);

        var login = await LoginAsync(client, email, Password);
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        var tokens = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        return tokens;
    }

    private static async Task SignInAdminAsync(HttpClient client)
    {
        var login = await LoginAsync(
            client,
            ReviewServiceApiFactory.AdminEmail,
            ReviewServiceApiFactory.AdminPassword);

        login.StatusCode.Should().Be(HttpStatusCode.OK);

        var tokens = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);
    }

    private static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string email,
        string password) =>
        client.PostAsJsonAsync("/users/login", new { email, password });

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/users/refresh", new { refresh_token = refreshToken });

    private static Task<HttpResponseMessage> DeleteAsync(
        HttpClient client,
        string path,
        string password) =>
        client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, path)
        {
            Content = JsonContent.Create(new { password })
        });

    private static async Task<long> FindUserIdByEmailAsync(
        ReviewServiceApiFactory factory,
        string email)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();

        return await context.Users
            .Where(q => q.Email == email)
            .Select(q => q.Id)
            .SingleAsync();
    }

    private static async Task<TestProfilePhoto> CreateLocalPhotoAsync(
        ReviewServiceApiFactory factory)
    {
        var options = factory.Services.GetRequiredService<IOptions<ProfileImageOptions>>().Value;
        Directory.CreateDirectory(options.Directory);

        var fileName = $"{Guid.NewGuid():N}.png";
        var path = Path.Combine(options.Directory, fileName);
        var url =
            $"{options.PublicBaseUrl.TrimEnd('/')}/{options.RequestPath.Trim('/')}/{fileName}";

        await File.WriteAllBytesAsync(path, [1, 2, 3]);
        return new TestProfilePhoto(url, path);
    }

    private static async Task SetProfileImageUrlAsync(
        ReviewServiceApiFactory factory,
        long userId,
        string imageUrl)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();

        await context.Users
            .Where(q => q.Id == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(q => q.ImageUrl, imageUrl));
    }

    /// <summary>
    /// Seeds the rows the deletion must remove and returns the item id, so the
    /// test can prove the watchlist and the list entry are gone.
    /// </summary>
    private static async Task<long> SeedPrivateRowsAsync(
        ReviewServiceApiFactory factory,
        long userId)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
        var now = DateTimeOffset.UtcNow;

        var itemId = await SeedItemAsync(context, now);

        context.Watchlists.Add(new Watchlist
        {
            UserId = userId,
            ItemId = itemId,
            CreatedAt = now
        });

        var list = new UserList
        {
            UserId = userId,
            Name = "Favorites",
            CreatedAt = now
        };
        context.UserLists.Add(list);
        await context.SaveChangesAsync();

        context.UserListItems.Add(new UserListItem
        {
            UserListId = list.Id,
            ItemId = itemId,
            CreatedAt = now
        });

        context.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = userId,
            TokenHash = "reset-hash",
            ExpiresAt = now.UtcDateTime.AddMinutes(30),
            CreatedAt = now
        });

        context.EmailVerificationTokens.Add(new EmailVerificationToken
        {
            UserId = userId,
            TokenHash = "verification-hash",
            ExpiresAt = now.UtcDateTime.AddMinutes(30),
            CreatedAt = now
        });

        await context.SaveChangesAsync();

        return itemId;
    }

    private static async Task<long> SeedItemAsync(ReviewServiceApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();

        return await SeedItemAsync(context, DateTimeOffset.UtcNow);
    }

    private static async Task<long> SeedItemAsync(
        ReviewServiceDbContext context,
        DateTimeOffset now)
    {
        var category = new Category
        {
            Name = "Deletion",
            CreatedAt = now
        };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var item = new Item
        {
            Name = "Survivor",
            CategoryId = category.Id,
            CreatedAt = now
        };
        context.Items.Add(item);
        await context.SaveChangesAsync();

        return item.Id;
    }

    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);

    private sealed record TestProfilePhoto(string Url, string Path) : IDisposable
    {
        public void Dispose()
        {
            if (File.Exists(Path))
            {
                File.Delete(Path);
            }
        }
    }
}
