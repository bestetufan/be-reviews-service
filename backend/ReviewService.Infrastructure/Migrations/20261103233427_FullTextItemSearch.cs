using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace ReviewService.Infrastructure.Migrations
{
    /// <summary>
    /// PostgreSQL full-text search for item names, plus trigram similarity for
    /// typos and autocomplete. The normalization function is the single source
    /// of truth: the generated column, the trigram index and every query call
    /// the same expression, which is what lets the indexes match.
    /// </summary>
    public partial class FullTextItemSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS unaccent;");

            // A SQL function can be IMMUTABLE; plpgsql would not be accepted in
            // a generated column. The 2-argument unaccent takes the dictionary
            // explicitly, which is what makes it immutable (the 1-argument form
            // reads a setting and is only stable). translate folds the Turkish
            // dotless/dotted i before unaccent so "ısı" and "isi" agree.
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION immutable_normalize(text) RETURNS text
                LANGUAGE sql IMMUTABLE PARALLEL SAFE STRICT AS $$
                    SELECT lower(unaccent('public.unaccent'::regdictionary, translate($1, 'ıİ', 'iI')));
                $$;
                """);

            migrationBuilder.AddColumn<NpgsqlTsVector>(
                name: "SearchVector",
                table: "item",
                type: "tsvector",
                nullable: true,
                computedColumnSql: "to_tsvector('simple', immutable_normalize(\"Name\"))",
                stored: true);

            migrationBuilder.Sql(
                """CREATE INDEX "IX_item_SearchVector" ON "item" USING GIN ("SearchVector");""");

            // The expression index has to repeat the column expression exactly.
            // It serves both the similarity operator (%) and LIKE 'prefix%'.
            migrationBuilder.Sql(
                """CREATE INDEX "IX_item_Name_Trgm" ON "item" USING GIN (immutable_normalize("Name") gin_trgm_ops);""");

            // Fail the migration loudly on an existing database if the installed
            // unaccent rules or the translate order do not produce the expected
            // normalization; a silent mismatch would break every search.
            migrationBuilder.Sql("""
                DO $$
                DECLARE
                    normalized text := immutable_normalize('ÇİLEK ığüşöç');
                BEGIN
                    IF normalized <> 'cilek igusoc' THEN
                        RAISE EXCEPTION 'immutable_normalize returned "%" instead of "cilek igusoc"', normalized;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_item_Name_Trgm\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_item_SearchVector\";");

            migrationBuilder.DropColumn(
                name: "SearchVector",
                table: "item");

            migrationBuilder.Sql("DROP FUNCTION IF EXISTS immutable_normalize(text);");

            migrationBuilder.Sql("DROP EXTENSION IF EXISTS unaccent;");
            migrationBuilder.Sql("DROP EXTENSION IF EXISTS pg_trgm;");
        }
    }
}
