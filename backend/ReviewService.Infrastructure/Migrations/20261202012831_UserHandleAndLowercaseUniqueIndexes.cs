using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <summary>
    /// Sign-in is e-mail only and handles are matched without case, so the two
    /// plain unique indexes from the earlier migrations are replaced by unique
    /// indexes on lower("Username") and lower("Email"). None of the existing
    /// rows are touched. If the database already holds two handles or two
    /// addresses that differ only by case, the index creation stops the
    /// migration instead of deleting either row.
    /// </summary>
    public partial class UserHandleAndLowercaseUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_Email",
                table: "user");

            migrationBuilder.DropIndex(
                name: "IX_user_Username",
                table: "user");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UsernameChangedAt",
                table: "user",
                type: "timestamp with time zone",
                nullable: true);

            // Functional indexes cannot be expressed with CreateIndex, so they
            // are written as SQL. The names match the constants the repository
            // uses to translate a 23505 violation into the right field.
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX "IX_user_Username_Lower" ON "user" (lower("Username"));
                """);

            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX "IX_user_Email_Lower" ON "user" (lower("Email"));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS "IX_user_Email_Lower";
                """);

            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS "IX_user_Username_Lower";
                """);

            migrationBuilder.DropColumn(
                name: "UsernameChangedAt",
                table: "user");

            migrationBuilder.CreateIndex(
                name: "IX_user_Email",
                table: "user",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_Username",
                table: "user",
                column: "Username",
                unique: true);
        }
    }
}
