using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HunarLink.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddChatImage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageDataUrl",
                table: "ChatMessages",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageDataUrl",
                table: "ChatMessages");
        }
    }
}
