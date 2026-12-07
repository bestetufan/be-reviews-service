using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UniqueWatchlistUserItemIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_watchlist_ItemId",
                table: "watchlist");

            migrationBuilder.DropIndex(
                name: "IX_watchlist_UserId",
                table: "watchlist");

            migrationBuilder.CreateIndex(
                name: "IX_watchlist_ItemId",
                table: "watchlist",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_watchlist_UserId_ItemId",
                table: "watchlist",
                columns: new[] { "UserId", "ItemId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_watchlist_ItemId",
                table: "watchlist");

            migrationBuilder.DropIndex(
                name: "IX_watchlist_UserId_ItemId",
                table: "watchlist");

            migrationBuilder.CreateIndex(
                name: "IX_watchlist_ItemId",
                table: "watchlist",
                column: "ItemId",
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_watchlist_UserId",
                table: "watchlist",
                column: "UserId");
        }
    }
}
