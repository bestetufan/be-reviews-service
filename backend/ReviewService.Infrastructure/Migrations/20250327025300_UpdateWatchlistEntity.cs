using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateWatchlistEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_watchlist_ItemId",
                table: "watchlist");

            migrationBuilder.DropColumn(
                name: "ReleaseDate",
                table: "watchlist");

            migrationBuilder.DropColumn(
                name: "Title",
                table: "watchlist");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "watchlist");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReleaseDate",
                table: "item",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_watchlist_ItemId",
                table: "watchlist",
                column: "ItemId",
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_watchlist_ItemId",
                table: "watchlist");

            migrationBuilder.DropColumn(
                name: "ReleaseDate",
                table: "item");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReleaseDate",
                table: "watchlist",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Title",
                table: "watchlist",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "watchlist",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_watchlist_ItemId",
                table: "watchlist",
                column: "ItemId");
        }
    }
}
