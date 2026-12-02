using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HunarLink.Infrastructure.Migrations
{
    /// <summary>
    /// Requester and Provider stop being account types: every normal user is a
    /// Member who can both request and provide services. The column is the
    /// same string column, so this only rewrites existing values (Admin is
    /// untouched).
    /// </summary>
    public partial class MergeRequesterProviderIntoMember : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Users SET Role = 'Member' WHERE Role IN ('Requester', 'Provider');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Not recoverable exactly (Requester vs Provider was never stored
            // beyond the signup choice); Requester is the original default.
            migrationBuilder.Sql("UPDATE Users SET Role = 'Requester' WHERE Role = 'Member';");
        }
    }
}
