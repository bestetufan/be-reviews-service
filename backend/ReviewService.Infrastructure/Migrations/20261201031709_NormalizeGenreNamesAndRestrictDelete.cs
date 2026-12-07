using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeGenreNamesAndRestrictDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_item_genre_genre_GenreId",
                table: "item_genre");

            migrationBuilder.DropIndex(
                name: "IX_genre_NormalizedName",
                table: "genre");

            migrationBuilder.Sql(
                """
                CREATE TEMP TABLE "_GenreMerge" ON COMMIT DROP AS
                SELECT "Id" AS "DuplicateId",
                       MIN("Id") OVER (PARTITION BY immutable_normalize("Name")) AS "KeepId"
                FROM "genre";

                DELETE FROM "_GenreMerge" WHERE "DuplicateId" = "KeepId";

                INSERT INTO "item_genre" ("ItemId", "GenreId", "Position")
                SELECT item_genre."ItemId", merge."KeepId", MIN(item_genre."Position")
                FROM "item_genre"
                INNER JOIN "_GenreMerge" AS merge
                    ON merge."DuplicateId" = item_genre."GenreId"
                GROUP BY item_genre."ItemId", merge."KeepId"
                ON CONFLICT ("ItemId", "GenreId")
                DO UPDATE SET "Position" = LEAST("item_genre"."Position", EXCLUDED."Position");

                DELETE FROM "item_genre"
                USING "_GenreMerge" AS merge
                WHERE "item_genre"."GenreId" = merge."DuplicateId";

                DELETE FROM "genre"
                USING "_GenreMerge" AS merge
                WHERE "genre"."Id" = merge."DuplicateId";

                UPDATE "genre"
                SET "NormalizedName" = immutable_normalize("Name");
                """);

            migrationBuilder.CreateIndex(
                name: "IX_genre_NormalizedName",
                table: "genre",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_item_genre_genre_GenreId",
                table: "item_genre",
                column: "GenreId",
                principalTable: "genre",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_item_genre_genre_GenreId",
                table: "item_genre");

            migrationBuilder.AddForeignKey(
                name: "FK_item_genre_genre_GenreId",
                table: "item_genre",
                column: "GenreId",
                principalTable: "genre",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.DropIndex(
                name: "IX_genre_NormalizedName",
                table: "genre");

            migrationBuilder.Sql(
                """UPDATE "genre" SET "NormalizedName" = lower(trim("Name"));""");

            migrationBuilder.CreateIndex(
                name: "IX_genre_NormalizedName",
                table: "genre",
                column: "NormalizedName",
                unique: true);
        }
    }
}
