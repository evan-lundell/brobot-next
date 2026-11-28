using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Brobot.Migrations
{
    /// <inheritdoc />
    public partial class MoveIdentityTablesToBrobotSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[] { "users", "roles", "user_roles", "user_claims", "user_logins", "user_tokens", "role_claims" })
            {
                migrationBuilder.Sql($"ALTER TABLE IF EXISTS public.{table} SET SCHEMA brobot;");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
