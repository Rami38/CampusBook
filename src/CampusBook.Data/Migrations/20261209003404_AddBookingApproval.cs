using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CampusBook.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Reservations",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Approved");

            migrationBuilder.UpdateData(
                table: "Reservations",
                keyColumn: "Id",
                keyValue: 1,
                column: "Status",
                value: "Approved");

            migrationBuilder.UpdateData(
                table: "Reservations",
                keyColumn: "Id",
                keyValue: 2,
                column: "Status",
                value: "Approved");

            migrationBuilder.UpdateData(
                table: "Reservations",
                keyColumn: "Id",
                keyValue: 3,
                column: "Status",
                value: "Approved");

            migrationBuilder.UpdateData(
                table: "Reservations",
                keyColumn: "Id",
                keyValue: 4,
                column: "Status",
                value: "Approved");

            migrationBuilder.UpdateData(
                table: "Reservations",
                keyColumn: "Id",
                keyValue: 5,
                column: "Status",
                value: "Approved");

            migrationBuilder.InsertData(
                table: "Resources",
                columns: new[] { "Id", "BuildingId", "Capacity", "CategoryId", "Description", "EndDate", "Name" },
                values: new object[,]
                {
                    { 100001, 1, null, 4, "Dell Latitude", null, "Laptop #5" },
                    { 100002, 2, null, 5, "Epson HD", null, "Projector #3" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Resources",
                keyColumn: "Id",
                keyValue: 100001);

            migrationBuilder.DeleteData(
                table: "Resources",
                keyColumn: "Id",
                keyValue: 100002);

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Reservations");
        }
    }
}
