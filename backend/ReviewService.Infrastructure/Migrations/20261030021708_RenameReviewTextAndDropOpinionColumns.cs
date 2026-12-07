using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameReviewTextAndDropOpinionColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Cons",
                table: "review");

            migrationBuilder.DropColumn(
                name: "Detail",
                table: "review");

            migrationBuilder.DropColumn(
                name: "Pros",
                table: "review");

            migrationBuilder.RenameColumn(
                name: "Summary",
                table: "review",
                newName: "Review");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Review",
                table: "review",
                newName: "Summary");

            migrationBuilder.AddColumn<string>(
                name: "Cons",
                table: "review",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Detail",
                table: "review",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pros",
                table: "review",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);
        }
    }
}
