using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ReviewService.Infrastructure.Initialization;

/// <summary>
/// Creates the schema of a database that has no tables yet. A database that
/// already holds tables is never touched: local test data must survive a
/// restart, and a stale schema is updated explicitly with
/// <c>dotnet ef database update</c>.
/// </summary>
public class DatabaseInitializer
{
    // Postgres-only on purpose: the API has no other provider configured.
    // current_schema() is the schema EF migrates into ("public" by default).
    private const string HasAnyTablesSql = """
        SELECT EXISTS (
            SELECT 1
            FROM information_schema.tables
            WHERE table_schema = current_schema()
              AND table_type = 'BASE TABLE'
        ) AS "Value"
        """;

    private readonly ReviewServiceDbContext _context;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(ReviewServiceDbContext context, ILogger<DatabaseInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <returns>
    /// <c>true</c> when the schema was created by this call, <c>false</c> when the
    /// database already contained tables and was left untouched.
    /// </returns>
    public async Task<bool> InitializeIfEmptyAsync(CancellationToken cancellationToken = default)
    {
        if (await HasAnyTablesAsync(cancellationToken))
        {
            _logger.LogInformation(
                "Database already contains tables; migrations and seeding were skipped.");
            return false;
        }

        _logger.LogInformation("Database is empty; applying migrations.");

        await _context.Database.MigrateAsync(cancellationToken);

        return true;
    }

    private async Task<bool> HasAnyTablesAsync(CancellationToken cancellationToken)
    {
        return await _context.Database
            .SqlQueryRaw<bool>(HasAnyTablesSql)
            .SingleAsync(cancellationToken);
    }
}
