using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChefExpress.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProposalByHour : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "HourlyRate",
                table: "order_proposals",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IngredientsCost",
                table: "order_proposals",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Proposals sent before: the hourly rate is what makes their price (price / hours), and no ingredients
            // cost, so their totals do not change.
            migrationBuilder.Sql("UPDATE order_proposals SET HourlyRate = ROUND(ServicePrice / Hours, 2);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HourlyRate",
                table: "order_proposals");

            migrationBuilder.DropColumn(
                name: "IngredientsCost",
                table: "order_proposals");
        }
    }
}
