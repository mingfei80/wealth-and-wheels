using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WealthAndWheels.Api.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StatementImports",
                schema: "expenses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SpendingAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PeriodStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ImportedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StatementImports", x => x.Id);
                    table.CheckConstraint("CK_StatementImports_PeriodIsInOrder", "[PeriodStartDate] <= [PeriodEndDate]");
                    table.ForeignKey(
                        name: "FK_StatementImports_SpendingAccounts_SpendingAccountId",
                        column: x => x.SpendingAccountId,
                        principalSchema: "expenses",
                        principalTable: "SpendingAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Payments",
                schema: "expenses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SpendingAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StatementImportId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PaymentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AmountGbp = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SourceCategory = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SourceReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.Id);
                    table.CheckConstraint("CK_Payments_ImportedHasReferenceOrHash", "[StatementImportId] IS NULL OR [SourceReference] IS NOT NULL OR [RowHash] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_Payments_SpendingAccounts_SpendingAccountId",
                        column: x => x.SpendingAccountId,
                        principalSchema: "expenses",
                        principalTable: "SpendingAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Payments_StatementImports_StatementImportId",
                        column: x => x.StatementImportId,
                        principalSchema: "expenses",
                        principalTable: "StatementImports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_SpendingAccountId_RowHash",
                schema: "expenses",
                table: "Payments",
                columns: new[] { "SpendingAccountId", "RowHash" });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_SpendingAccountId_SourceReference",
                schema: "expenses",
                table: "Payments",
                columns: new[] { "SpendingAccountId", "SourceReference" },
                unique: true,
                filter: "[SourceReference] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_StatementImportId",
                schema: "expenses",
                table: "Payments",
                column: "StatementImportId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_UserId",
                schema: "expenses",
                table: "Payments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_StatementImports_SpendingAccountId",
                schema: "expenses",
                table: "StatementImports",
                column: "SpendingAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_StatementImports_UserId",
                schema: "expenses",
                table: "StatementImports",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Payments",
                schema: "expenses");

            migrationBuilder.DropTable(
                name: "StatementImports",
                schema: "expenses");
        }
    }
}
