using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MadnessKitchen.Web.Data.Migrations;

[DbContext(typeof(KitchenDb))]
[Migration("20261229020500_ProtectFrozenRevisions")]
public sealed class ProtectFrozenRevisions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE "Revisions" ADD CONSTRAINT "CK_Frozen_Locales"
            CHECK (NOT "Frozen" OR (cardinality("PublishedLocales") > 0 AND "PublishedLocales" <@ "ReviewedLocales"
                AND "PublishedLocales" <@ ARRAY['en','fr-CA']::text[]));
        CREATE FUNCTION protect_frozen_revision() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
            IF OLD."Frozen" THEN
                RAISE EXCEPTION 'Frozen recipe revisions are immutable' USING ERRCODE = '23514';
            END IF;
            IF TG_OP = 'DELETE' THEN RETURN OLD; END IF;
            RETURN NEW;
        END;
        $$;
        CREATE TRIGGER frozen_revision_guard BEFORE UPDATE OR DELETE ON "Revisions"
            FOR EACH ROW EXECUTE FUNCTION protect_frozen_revision();
        CREATE FUNCTION validate_publication_pointer() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
            IF NEW."PublishedRevisionId" IS NOT NULL AND NOT EXISTS (
                SELECT 1 FROM "Revisions" r WHERE r."Id" = NEW."PublishedRevisionId"
                    AND r."RecipeId" = NEW."Id" AND r."Frozen") THEN
                RAISE EXCEPTION 'Public pointer must reference a frozen revision of this recipe' USING ERRCODE = '23514';
            END IF;
            RETURN NEW;
        END;
        $$;
        CREATE TRIGGER publication_pointer_guard BEFORE INSERT OR UPDATE ON "Recipes"
            FOR EACH ROW EXECUTE FUNCTION validate_publication_pointer();
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP TRIGGER publication_pointer_guard ON "Recipes";
        DROP FUNCTION validate_publication_pointer();
        DROP TRIGGER frozen_revision_guard ON "Revisions";
        DROP FUNCTION protect_frozen_revision();
        ALTER TABLE "Revisions" DROP CONSTRAINT "CK_Frozen_Locales";
        """);
}
