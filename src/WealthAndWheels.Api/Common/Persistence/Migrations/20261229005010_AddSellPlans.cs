using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WealthAndWheels.Api.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSellPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SellPlans",
                schema: "trades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SecurityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetPrice = table.Column<decimal>(type: "decimal(28,10)", precision: 28, scale: 10, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SellPlans", x => x.Id);
                    table.CheckConstraint("CK_SellPlans_TargetPriceIsPositive", "[TargetPrice] > 0");
                    table.ForeignKey(
                        name: "FK_SellPlans_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "trades",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SellPlans_Securities_SecurityId",
                        column: x => x.SecurityId,
                        principalSchema: "trades",
                        principalTable: "Securities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SellPlans_AccountId_SecurityId",
                schema: "trades",
                table: "SellPlans",
                columns: new[] { "AccountId", "SecurityId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SellPlans_SecurityId",
                schema: "trades",
                table: "SellPlans",
                column: "SecurityId");

            migrationBuilder.CreateIndex(
                name: "IX_SellPlans_UserId",
                schema: "trades",
                table: "SellPlans",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SellPlans",
                schema: "trades");
        }
    }
}
