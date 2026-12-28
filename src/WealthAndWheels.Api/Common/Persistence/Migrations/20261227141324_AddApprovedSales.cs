using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WealthAndWheels.Api.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddApprovedSales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApprovedSales",
                schema: "trades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CompanyEventId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SaleDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(28,10)", precision: 28, scale: 10, nullable: false),
                    ProceedsGbp = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CostGbp = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    DaysHeld = table.Column<int>(type: "int", nullable: false),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovedSales", x => x.Id);
                    table.CheckConstraint("CK_ApprovedSales_HasOneSource", "([AccountTransactionId] IS NULL AND [CompanyEventId] IS NOT NULL) OR ([AccountTransactionId] IS NOT NULL AND [CompanyEventId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_ApprovedSales_AccountTransactions_AccountTransactionId",
                        column: x => x.AccountTransactionId,
                        principalSchema: "trades",
                        principalTable: "AccountTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApprovedSales_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "trades",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApprovedSales_CompanyEvents_CompanyEventId",
                        column: x => x.CompanyEventId,
                        principalSchema: "trades",
                        principalTable: "CompanyEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovedSales_AccountId",
                schema: "trades",
                table: "ApprovedSales",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovedSales_AccountTransactionId",
                schema: "trades",
                table: "ApprovedSales",
                column: "AccountTransactionId",
                unique: true,
                filter: "[AccountTransactionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovedSales_CompanyEventId_AccountId",
                schema: "trades",
                table: "ApprovedSales",
                columns: new[] { "CompanyEventId", "AccountId" },
                unique: true,
                filter: "[CompanyEventId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovedSales_UserId",
                schema: "trades",
                table: "ApprovedSales",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApprovedSales",
                schema: "trades");
        }
    }
}
