using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ResuMatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddQualityWarningToJobApplication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "QualityWarning",
                table: "Applications",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "QualityWarning",
                table: "Applications");
        }
    }
}
