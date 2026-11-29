using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Brobot.Migrations;

/// <inheritdoc />
public partial class _20261129165039_SeedRoles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
        INSERT INTO brobot.roles (id, name, normalized_name, concurrency_stamp)
        SELECT gen_random_uuid()::text, r.name, upper(r.name), gen_random_uuid()::text
        FROM (VALUES ('User'), ('Admin')) AS r(name)
        WHERE NOT EXISTS (
            SELECT 1 FROM brobot.roles existing
            WHERE existing.normalized_name = upper(r.name)
        );
        """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {

    }
}
