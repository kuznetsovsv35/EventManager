using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventsService.Database.Migrations
{
    /// <inheritdoc />
    public partial class FillRate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "FillRate",
                table: "Events",
                type: "numeric(5,2)",
                nullable: false,
                computedColumnSql: "COALESCE(\"ReservedSeats\" * 100.0 / NULLIF(\"TotalSeats\", 0), 0)",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_Events_FillRate_Desc",
                table: "Events",
                column: "FillRate",
                descending: new bool[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Events_FillRate_Desc",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "FillRate",
                table: "Events");
        }
    }
}
