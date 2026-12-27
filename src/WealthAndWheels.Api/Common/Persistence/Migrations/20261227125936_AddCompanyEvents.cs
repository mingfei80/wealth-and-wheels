using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WealthAndWheels.Api.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompanyEvents",
                schema: "trades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SecurityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SharesBefore = table.Column<decimal>(type: "decimal(28,10)", precision: 28, scale: 10, nullable: true),
                    SharesAfter = table.Column<decimal>(type: "decimal(28,10)", precision: 28, scale: 10, nullable: true),
                    NewSecurityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CashAccountTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(28,10)", precision: 28, scale: 10, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyEvents", x => x.Id);
                    table.CheckConstraint("CK_CompanyEvents_OnlyBuyoutHasCash", "([Type] = 'Buyout' AND [CashAccountTransactionId] IS NOT NULL) OR ([Type] <> 'Buyout' AND [CashAccountTransactionId] IS NULL)");
                    table.CheckConstraint("CK_CompanyEvents_OnlyMergerHasNewSecurity", "([Type] = 'Merger' AND [NewSecurityId] IS NOT NULL) OR ([Type] <> 'Merger' AND [NewSecurityId] IS NULL)");
                    table.CheckConstraint("CK_CompanyEvents_SharesArePositive", "[SharesBefore] > 0 AND [SharesAfter] > 0 AND [Quantity] > 0");
                    table.CheckConstraint("CK_CompanyEvents_SplitOrMergerHasShares", "[Type] NOT IN ('Split', 'Merger') OR ([SharesBefore] IS NOT NULL AND [SharesAfter] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_CompanyEvents_AccountTransactions_CashAccountTransactionId",
                        column: x => x.CashAccountTransactionId,
                        principalSchema: "trades",
                        principalTable: "AccountTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompanyEvents_Securities_NewSecurityId",
                        column: x => x.NewSecurityId,
                        principalSchema: "trades",
                        principalTable: "Securities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompanyEvents_Securities_SecurityId",
                        column: x => x.SecurityId,
                        principalSchema: "trades",
                        principalTable: "Securities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompanyEvents_CashAccountTransactionId",
                schema: "trades",
                table: "CompanyEvents",
                column: "CashAccountTransactionId",
                unique: true,
                filter: "[CashAccountTransactionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyEvents_NewSecurityId",
                schema: "trades",
                table: "CompanyEvents",
                column: "NewSecurityId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyEvents_SecurityId",
                schema: "trades",
                table: "CompanyEvents",
                column: "SecurityId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyEvents_UserId",
                schema: "trades",
                table: "CompanyEvents",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanyEvents",
                schema: "trades");
        }
    }
}
