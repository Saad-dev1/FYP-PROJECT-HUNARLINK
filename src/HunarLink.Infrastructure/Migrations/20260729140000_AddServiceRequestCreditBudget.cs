using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HunarLink.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceRequestCreditBudget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CreditBudget",
                table: "ServiceRequests",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreditBudget",
                table: "ServiceRequests");
        }
    }
}
