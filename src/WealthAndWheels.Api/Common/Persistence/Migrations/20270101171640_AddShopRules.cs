using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WealthAndWheels.Api.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddShopRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSetByHand",
                schema: "expenses",
                table: "Payments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ShopName",
                schema: "expenses",
                table: "Payments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ShopRules",
                schema: "expenses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    MatchText = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ShopName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShopRules", x => x.Id);
                    table.CheckConstraint("CK_ShopRules_HasMatchText", "[MatchText] <> ''");
                    table.CheckConstraint("CK_ShopRules_OnlySpendingHasCategory", "[CategoryId] IS NULL OR [Type] = 'Spending'");
                    table.ForeignKey(
                        name: "FK_ShopRules_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalSchema: "expenses",
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShopRules_CategoryId",
                schema: "expenses",
                table: "ShopRules",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ShopRules_UserId",
                schema: "expenses",
                table: "ShopRules",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ShopRules_UserId_MatchText",
                schema: "expenses",
                table: "ShopRules",
                columns: new[] { "UserId", "MatchText" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShopRules",
                schema: "expenses");

            migrationBuilder.DropColumn(
                name: "IsSetByHand",
                schema: "expenses",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ShopName",
                schema: "expenses",
                table: "Payments");
        }
    }
}
