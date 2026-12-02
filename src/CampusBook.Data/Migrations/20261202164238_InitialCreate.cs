using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CampusBook.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Buildings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Buildings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Resources",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Capacity = table.Column<int>(type: "int", nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    BuildingId = table.Column<int>(type: "int", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Resources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Resources_Buildings_BuildingId",
                        column: x => x.BuildingId,
                        principalTable: "Buildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Resources_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ResourceId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Start = table.Column<DateTime>(type: "datetime2", nullable: false),
                    End = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reservations_Resources_ResourceId",
                        column: x => x.ResourceId,
                        principalTable: "Resources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Buildings",
                columns: new[] { "Id", "Code", "EndDate", "Name" },
                values: new object[,]
                {
                    { 1, "A", null, "Building A" },
                    { 2, "B", null, "Building B" }
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "EndDate", "Kind", "Name" },
                values: new object[,]
                {
                    { 1, null, "Room", "Study Room" },
                    { 2, null, "Room", "Computer Lab" },
                    { 3, null, "Room", "Meeting Room" },
                    { 4, null, "Equipment", "Laptop" },
                    { 5, null, "Equipment", "Projector" },
                    { 6, null, "Equipment", "Camera" },
                    { 7, null, "Equipment", "Tripod" }
                });

            migrationBuilder.InsertData(
                table: "Resources",
                columns: new[] { "Id", "BuildingId", "Capacity", "CategoryId", "Description", "EndDate", "Name" },
                values: new object[,]
                {
                    { 1, 1, 4, 1, "Quiet study room", null, "A-101" },
                    { 2, 1, 6, 1, "Study room with whiteboard", null, "A-102" },
                    { 3, 1, 30, 2, "Computer lab, 30 PCs", null, "A-201" },
                    { 4, 1, 12, 3, "Meeting room with TV", null, "A-202" },
                    { 5, 2, 4, 1, "Quiet study room", null, "B-101" },
                    { 6, 2, 8, 1, "Group study room", null, "B-102" },
                    { 7, 2, 24, 2, "Computer lab, 24 PCs", null, "B-201" },
                    { 8, 2, 20, 3, "Large meeting room", null, "B-301" },
                    { 9, 1, null, 4, "Dell Latitude", null, "Laptop #1" },
                    { 10, 1, null, 4, "Dell Latitude", null, "Laptop #2" },
                    { 11, 2, null, 4, "MacBook Air", null, "Laptop #3" },
                    { 12, 2, null, 4, "MacBook Air", null, "Laptop #4" },
                    { 13, 1, null, 5, "Epson HD", null, "Projector #1" },
                    { 14, 2, null, 5, "Epson HD", null, "Projector #2" },
                    { 15, 1, null, 6, "Canon EOS", null, "Camera #1" },
                    { 16, 2, null, 6, "Sony Alpha", null, "Camera #2" },
                    { 17, 1, null, 7, "Manfrotto", null, "Tripod #1" },
                    { 18, 2, null, 7, "Manfrotto", null, "Tripod #2" }
                });

            migrationBuilder.InsertData(
                table: "Reservations",
                columns: new[] { "Id", "ArchivedAt", "CancelledAt", "CreatedAt", "End", "Purpose", "ResourceId", "Start", "UserId" },
                values: new object[,]
                {
                    { 1, null, null, new DateTime(2026, 11, 20, 12, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 8, 10, 0, 0, 0, DateTimeKind.Unspecified), "Group study", 1, new DateTime(2026, 12, 8, 9, 0, 0, 0, DateTimeKind.Unspecified), "9e224968-33e4-4652-b7b7-8f1b4d4e1a01" },
                    { 2, null, null, new DateTime(2026, 11, 20, 12, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 8, 11, 0, 0, 0, DateTimeKind.Unspecified), "Exam prep", 1, new DateTime(2026, 12, 8, 10, 0, 0, 0, DateTimeKind.Unspecified), "9e224968-33e4-4652-b7b7-8f1b4d4e1a02" },
                    { 3, null, null, new DateTime(2026, 11, 20, 12, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 8, 15, 0, 0, 0, DateTimeKind.Unspecified), "Presentation", 9, new DateTime(2026, 12, 8, 13, 0, 0, 0, DateTimeKind.Unspecified), "9e224968-33e4-4652-b7b7-8f1b4d4e1a03" },
                    { 4, null, null, new DateTime(2026, 11, 20, 12, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 9, 16, 0, 0, 0, DateTimeKind.Unspecified), "Team meeting", 4, new DateTime(2026, 12, 9, 14, 0, 0, 0, DateTimeKind.Unspecified), "9e224968-33e4-4652-b7b7-8f1b4d4e1a01" },
                    { 5, null, new DateTime(2026, 11, 21, 12, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 20, 12, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 9, 11, 0, 0, 0, DateTimeKind.Unspecified), "Lab practice", 3, new DateTime(2026, 12, 9, 9, 0, 0, 0, DateTimeKind.Unspecified), "9e224968-33e4-4652-b7b7-8f1b4d4e1a02" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Buildings_Code",
                table: "Buildings",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_ResourceId_Start_End",
                table: "Reservations",
                columns: new[] { "ResourceId", "Start", "End" });

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_UserId",
                table: "Reservations",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_BuildingId",
                table: "Resources",
                column: "BuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_CategoryId",
                table: "Resources",
                column: "CategoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Reservations");

            migrationBuilder.DropTable(
                name: "Resources");

            migrationBuilder.DropTable(
                name: "Buildings");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
