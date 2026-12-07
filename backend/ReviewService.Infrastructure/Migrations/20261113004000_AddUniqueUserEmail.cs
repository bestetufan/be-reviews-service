using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <summary>
    /// One account per e-mail address. Registration stores the address trimmed
    /// and lowercased, so the rows that already exist are normalized first and
    /// the unique index is created on the normalized value.
    /// </summary>
    /// <remarks>
    /// Existing duplicates are not resolved automatically: picking a winner
    /// would silently reassign an account. The migration stops with the clashing
    /// address, and the operator decides which account keeps it.
    /// </remarks>
    public partial class AddUniqueUserEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""UPDATE "user" SET "Email" = lower(btrim("Email"));""");

            migrationBuilder.Sql("""
                DO $$
                DECLARE
                    duplicate_email text;
                BEGIN
                    SELECT "Email" INTO duplicate_email
                    FROM "user"
                    GROUP BY "Email"
                    HAVING count(*) > 1
                    LIMIT 1;

                    IF duplicate_email IS NOT NULL THEN
                        RAISE EXCEPTION 'The user table contains the email address "%" more than once. Resolve the duplicate before applying this migration.', duplicate_email;
                    END IF;
                END $$;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_user_Email",
                table: "user",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_Email",
                table: "user");
        }
    }
}
