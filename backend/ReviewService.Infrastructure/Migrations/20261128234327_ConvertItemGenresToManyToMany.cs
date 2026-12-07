using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ConvertItemGenresToManyToMany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "genre",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_genre", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "item_genre",
                columns: table => new
                {
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    GenreId = table.Column<long>(type: "bigint", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_item_genre", x => new { x.ItemId, x.GenreId });
                    table.ForeignKey(
                        name: "FK_item_genre_genre_GenreId",
                        column: x => x.GenreId,
                        principalTable: "genre",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_item_genre_item_ItemId",
                        column: x => x.ItemId,
                        principalTable: "item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_genre_NormalizedName",
                table: "genre",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_item_genre_GenreId",
                table: "item_genre",
                column: "GenreId");

            // Move the existing text[] tags into the catalogue before the column
            // disappears. DISTINCT ON the normalized name means two items that
            // wrote "Sci-Fi" and "sci-fi" share one genre row, and the ordering
            // of each item's array becomes the join row position.
            migrationBuilder.Sql(
                """
                INSERT INTO "genre" ("Name", "NormalizedName")
                SELECT DISTINCT ON (lower(trim(g.value))) trim(g.value), lower(trim(g.value))
                FROM "item" AS i
                CROSS JOIN LATERAL unnest(i."Genres") AS g(value)
                WHERE trim(g.value) <> ''
                ORDER BY lower(trim(g.value)), trim(g.value);
                """);

            migrationBuilder.Sql(
                """
                INSERT INTO "item_genre" ("ItemId", "GenreId", "Position")
                SELECT i."Id", genre."Id", (g.position - 1)::integer
                FROM "item" AS i
                CROSS JOIN LATERAL unnest(i."Genres") WITH ORDINALITY AS g(value, position)
                INNER JOIN "genre" AS genre ON genre."NormalizedName" = lower(trim(g.value))
                WHERE trim(g.value) <> ''
                ON CONFLICT ("ItemId", "GenreId") DO NOTHING;
                """);

            migrationBuilder.DropColumn(
                name: "Genres",
                table: "item");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<string>>(
                name: "Genres",
                table: "item",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'::text[]");

            // Rebuild the array in the stored order before the join tables go.
            migrationBuilder.Sql(
                """
                UPDATE "item" AS i
                SET "Genres" = COALESCE(
                    (
                        SELECT array_agg(g."Name" ORDER BY ig."Position")
                        FROM "item_genre" AS ig
                        INNER JOIN "genre" AS g ON g."Id" = ig."GenreId"
                        WHERE ig."ItemId" = i."Id"
                    ),
                    '{}'::text[]
                );
                """);

            migrationBuilder.DropTable(
                name: "item_genre");

            migrationBuilder.DropTable(
                name: "genre");
        }
    }
}
