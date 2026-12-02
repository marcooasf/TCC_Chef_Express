using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChefExpress.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAvailabilityPeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "Periods",
                table: "available_dates",
                type: "tinyint unsigned",
                nullable: false,
                defaultValue: (byte)7);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Periods",
                table: "available_dates");
        }
    }
}
