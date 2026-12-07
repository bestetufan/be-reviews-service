using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ItemNameUniquePerCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_item_Name",
                table: "item");

            migrationBuilder.CreateIndex(
                name: "IX_item_Name_CategoryId",
                table: "item",
                columns: new[] { "Name", "CategoryId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_item_Name_CategoryId",
                table: "item");

            migrationBuilder.CreateIndex(
                name: "IX_item_Name",
                table: "item",
                column: "Name",
                unique: true);
        }
    }
}
