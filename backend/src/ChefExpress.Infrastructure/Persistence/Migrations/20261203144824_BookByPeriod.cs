using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChefExpress.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Booking by period: IsBooked (whole day) becomes BookedPeriods (flags, always inside Periods).
    /// Edited by hand so the data is converted before the old column is dropped (docs/reserva-por-periodo).
    /// </summary>
    public partial class BookByPeriod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "BookedPeriods",
                table: "available_dates",
                type: "tinyint unsigned",
                nullable: false,
                defaultValue: (byte)0);

            // A whole booked day becomes every period that day offered (not all three: booked stays inside Periods).
            migrationBuilder.Sql("UPDATE available_dates SET BookedPeriods = Periods WHERE IsBooked = 1;");

            migrationBuilder.DropIndex(
                name: "IX_available_dates_Date_IsBooked",
                table: "available_dates");

            migrationBuilder.DropColumn(
                name: "IsBooked",
                table: "available_dates");

            migrationBuilder.CreateIndex(
                name: "IX_available_dates_Date",
                table: "available_dates",
                column: "Date");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBooked",
                table: "available_dates",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            // The old column only knows "whole day": any booked period books the day again.
            migrationBuilder.Sql("UPDATE available_dates SET IsBooked = 1 WHERE BookedPeriods <> 0;");

            migrationBuilder.DropIndex(
                name: "IX_available_dates_Date",
                table: "available_dates");

            migrationBuilder.DropColumn(
                name: "BookedPeriods",
                table: "available_dates");

            migrationBuilder.CreateIndex(
                name: "IX_available_dates_Date_IsBooked",
                table: "available_dates",
                columns: new[] { "Date", "IsBooked" });
        }
    }
}
