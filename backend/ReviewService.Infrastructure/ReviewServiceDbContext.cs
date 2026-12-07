using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using ReviewService.Domain.Entities;
using ReviewService.Infrastructure.Converters;

namespace ReviewService.Infrastructure;

public class ReviewServiceDbContext : DbContext
{
    public DbSet<Category> Categories { get; set; }

    public DbSet<Item> Items { get; set; }

    public DbSet<Genre> Genres { get; set; }

    public DbSet<ItemGenre> ItemGenres { get; set; }

    public DbSet<Review> Reviews { get; set; }

    public DbSet<User> Users { get; set; }

    public DbSet<Watchlist> Watchlists { get; set; }

    public DbSet<UserList> UserLists { get; set; }

    public DbSet<UserListItem> UserListItems { get; set; }

    public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

    public DbSet<EmailVerificationToken> EmailVerificationTokens { get; set; }

    public ReviewServiceDbContext(DbContextOptions<ReviewServiceDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>()
            .HasIndex(q => q.Name)
            .IsUnique();

        modelBuilder.Entity<Item>()
            .HasIndex(q => new { q.Name, q.CategoryId })
            .IsUnique();

        // A genre name is unique ignoring case: "Sci-Fi" and "sci-fi" are the
        // same catalogue entry. The normalized column carries the comparison so
        // the index is a plain unique one and works on every provider.
        modelBuilder.Entity<Genre>()
            .HasIndex(q => q.NormalizedName)
            .IsUnique();

        // The join row is the aggregate: the pair is the key, and the position
        // keeps the administrator's ordering without adding a column to item.
        modelBuilder.Entity<ItemGenre>()
            .HasKey(q => new { q.ItemId, q.GenreId });

        modelBuilder.Entity<ItemGenre>()
            .HasOne(q => q.Item)
            .WithMany(q => q.ItemGenres)
            .HasForeignKey(q => q.ItemId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ItemGenre>()
            .HasOne(q => q.Genre)
            .WithMany(q => q.ItemGenres)
            .HasForeignKey(q => q.GenreId)
            .OnDelete(DeleteBehavior.Restrict);

        // PostgreSQL full-text search keeps the search vector in the item row.
        // It is a stored generated column, so the database maintains it and EF
        // never writes it; a shadow property keeps the domain entity free of
        // persistence/search concerns. The expression has to match the queries
        // exactly - both sides call immutable_normalize, which the full-text
        // migration creates - so the expression indexes apply.
        // SQLite keeps the unit tests off this column: the provider is chosen at
        // model-build time and only Postgres understands tsvector/to_tsvector.
        if (Database.IsNpgsql())
        {
            modelBuilder.Entity<Item>()
                .Property<NpgsqlTsVector>("SearchVector")
                .HasColumnType("tsvector")
                .HasComputedColumnSql(
                    "to_tsvector('simple', immutable_normalize(\"Name\"))",
                    stored: true);
        }

        // A category that still has items must be refused by the database too, so
        // a concurrent insert cannot be cascaded away with the category.
        modelBuilder.Entity<Item>()
            .HasOne(q => q.Category)
            .WithMany()
            .HasForeignKey(q => q.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        
        modelBuilder.Entity<Watchlist>()
            .HasIndex(q => new { q.UserId, q.ItemId })
            .IsUnique();

        // List names are unique per owner only: "Favorites" is common enough
        // that a site-wide unique name would be surprising.
        modelBuilder.Entity<UserList>()
            .HasIndex(q => new { q.UserId, q.Name })
            .IsUnique();

        // The same item may sit in many lists, but not twice in one list.
        modelBuilder.Entity<UserListItem>()
            .HasIndex(q => new { q.UserListId, q.ItemId })
            .IsUnique();

        // The username and e-mail uniqueness rules are case-insensitive, so the
        // unique indexes are functional ones on lower("Username") and
        // lower("Email"). EF Core cannot express a functional index in the model
        // builder, so they live in the UserHandleAndLowercaseUniqueIndexes
        // migration; declaring a plain unique index here would create a second,
        // case-sensitive constraint.

        modelBuilder.Entity<PasswordResetToken>()
            .HasIndex(q => q.TokenHash)
            .IsUnique();

        modelBuilder.Entity<PasswordResetToken>()
            .Property(q => q.ExpiresAt)
            .HasColumnType("timestamp without time zone")
            .HasConversion<UtcDateTimeConverter>();

        // Deleting an account takes its outstanding reset links with it. The
        // token is looked up by hash, so no query ever needs the reverse side.
        modelBuilder.Entity<PasswordResetToken>()
            .HasOne(q => q.User)
            .WithMany()
            .HasForeignKey(q => q.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // The activation token follows the same shape as the reset token: the
        // hash is unique and is the lookup key, and the expiry is a UTC
        // DateTime so SQLite and Npgsql translate the comparison alike.
        modelBuilder.Entity<EmailVerificationToken>()
            .HasIndex(q => q.TokenHash)
            .IsUnique();

        modelBuilder.Entity<EmailVerificationToken>()
            .Property(q => q.ExpiresAt)
            .HasColumnType("timestamp without time zone")
            .HasConversion<UtcDateTimeConverter>();

        modelBuilder.Entity<EmailVerificationToken>()
            .HasOne(q => q.User)
            .WithMany()
            .HasForeignKey(q => q.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}