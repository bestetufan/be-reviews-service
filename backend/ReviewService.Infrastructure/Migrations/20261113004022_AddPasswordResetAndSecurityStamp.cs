using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <summary>
    /// Password reset tokens and the security stamp that lets the API end a
    /// session before its JWT expires.
    /// </summary>
    /// <remarks>
    /// The column is added `NOT NULL` with an empty default so PostgreSQL can
    /// fill the rows that already exist, the statement right after it replaces
    /// that placeholder with a value of its own, and the default is dropped
    /// again: a single column default would hand every account the same stamp,
    /// and a token from one account would then match the others.
    /// `gen_random_uuid()` is built into PostgreSQL 13 and later.
    /// </remarks>
    public partial class AddPasswordResetAndSecurityStamp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SecurityStamp",
                table: "user",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            // The table is "user" in the model (`ReviewServiceDbContext`), so the
            // statement has to quote that name; "Users" does not exist here.
            migrationBuilder.Sql(
                """UPDATE "user" SET "SecurityStamp" = replace(gen_random_uuid()::text, '-', '') WHERE "SecurityStamp" IS NULL OR "SecurityStamp" = '';""");

            // The empty default existed only to let PostgreSQL fill the rows
            // while the column became NOT NULL. Keeping it would hand an empty
            // stamp to any future insert that omits the column, and the model
            // does not declare a default, so it goes away with the migration.
            migrationBuilder.Sql(
                """ALTER TABLE "user" ALTER COLUMN "SecurityStamp" DROP DEFAULT;""");

            migrationBuilder.CreateTable(
                name: "password_resets",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UsedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_password_resets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_password_resets_user_UserId",
                        column: x => x.UserId,
                        principalTable: "user",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_password_resets_TokenHash",
                table: "password_resets",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_password_resets_UserId",
                table: "password_resets",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "password_resets");

            migrationBuilder.DropColumn(
                name: "SecurityStamp",
                table: "user");
        }
    }
}
