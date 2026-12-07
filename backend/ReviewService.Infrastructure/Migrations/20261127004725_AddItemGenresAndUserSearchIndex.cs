using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddItemGenresAndUserSearchIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<string>>(
                name: "Genres",
                table: "item",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'::text[]");

            // The username search matches a prefix or a trigram similarity on the
            // same normalized expression the item search uses, so a mistyped name
            // stays reachable. Raw SQL keeps the expression index out of the EF
            // model, exactly like IX_item_Name_Trgm.
            migrationBuilder.Sql(
                """CREATE INDEX "IX_user_Username_Trgm" ON "user" USING GIN (immutable_normalize("Username") gin_trgm_ops);""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP INDEX IF EXISTS "IX_user_Username_Trgm";""");

            migrationBuilder.DropColumn(
                name: "Genres",
                table: "item");
        }
    }
}
