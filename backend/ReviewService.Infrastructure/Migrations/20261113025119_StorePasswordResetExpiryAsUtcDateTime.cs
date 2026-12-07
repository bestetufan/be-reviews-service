using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StorePasswordResetExpiryAsUtcDateTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """ALTER TABLE "password_resets" ALTER COLUMN "ExpiresAt" TYPE timestamp without time zone USING "ExpiresAt" AT TIME ZONE 'UTC';""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """ALTER TABLE "password_resets" ALTER COLUMN "ExpiresAt" TYPE timestamp with time zone USING "ExpiresAt" AT TIME ZONE 'UTC';""");
        }
    }
}
