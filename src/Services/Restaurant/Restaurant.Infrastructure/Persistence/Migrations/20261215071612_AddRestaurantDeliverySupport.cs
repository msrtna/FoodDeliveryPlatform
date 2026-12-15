using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Restaurant.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRestaurantDeliverySupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MinimumOrderAmount",
                table: "Restaurants",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "RestaurantDeliveryAreas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RestaurantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Province = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DeliveryFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestaurantDeliveryAreas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RestaurantDeliveryAreas_Restaurants_RestaurantId",
                        column: x => x.RestaurantId,
                        principalTable: "Restaurants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RestaurantDeliverySlots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RestaurantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartTimeUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndTimeUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    ReservedOrders = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestaurantDeliverySlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RestaurantDeliverySlots_Restaurants_RestaurantId",
                        column: x => x.RestaurantId,
                        principalTable: "Restaurants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantDeliveryAreas_Restaurant_IsActive",
                table: "RestaurantDeliveryAreas",
                columns: new[] { "RestaurantId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantDeliveryAreas_Restaurant_Province_City",
                table: "RestaurantDeliveryAreas",
                columns: new[] { "RestaurantId", "Province", "City" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantDeliverySlots_Restaurant_IsActive_StartTime",
                table: "RestaurantDeliverySlots",
                columns: new[] { "RestaurantId", "IsActive", "StartTimeUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantDeliverySlots_Restaurant_StartTime",
                table: "RestaurantDeliverySlots",
                columns: new[] { "RestaurantId", "StartTimeUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RestaurantDeliveryAreas");

            migrationBuilder.DropTable(
                name: "RestaurantDeliverySlots");

            migrationBuilder.DropColumn(
                name: "MinimumOrderAmount",
                table: "Restaurants");
        }
    }
}
