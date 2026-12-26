using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WealthAndWheels.Api.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Securities",
                schema: "trades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Ticker = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Isin = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    QuoteCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    DelistedDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Securities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AccountTransactions",
                schema: "trades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SecurityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TradeDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SettleDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(28,10)", precision: 28, scale: 10, nullable: true),
                    UnitPrice = table.Column<decimal>(type: "decimal(28,10)", precision: 28, scale: 10, nullable: true),
                    PriceCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    DisplayPriceUsd = table.Column<decimal>(type: "decimal(28,10)", precision: 28, scale: 10, nullable: true),
                    FxRateToGbp = table.Column<decimal>(type: "decimal(28,10)", precision: 28, scale: 10, nullable: true),
                    FeesGbp = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    AmountGbp = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    SourceReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OriginalValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountTransactions", x => x.Id);
                    table.CheckConstraint("CK_AccountTransactions_FeesAreNotNegative", "[FeesGbp] >= 0");
                    table.CheckConstraint("CK_AccountTransactions_PriceHasCurrency", "[UnitPrice] IS NULL OR [PriceCurrency] IS NOT NULL");
                    table.CheckConstraint("CK_AccountTransactions_QuantityIsPositive", "[Quantity] > 0");
                    table.CheckConstraint("CK_AccountTransactions_TradeHasSecurityAndQuantity", "[Type] NOT IN ('Buy', 'Sell') OR ([SecurityId] IS NOT NULL AND [Quantity] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_AccountTransactions_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "trades",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountTransactions_Securities_SecurityId",
                        column: x => x.SecurityId,
                        principalSchema: "trades",
                        principalTable: "Securities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SecurityAliases",
                schema: "trades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SecurityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BrokerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecurityAliases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SecurityAliases_Brokers_BrokerId",
                        column: x => x.BrokerId,
                        principalSchema: "trades",
                        principalTable: "Brokers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SecurityAliases_Securities_SecurityId",
                        column: x => x.SecurityId,
                        principalSchema: "trades",
                        principalTable: "Securities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountTransactions_AccountId_RowHash",
                schema: "trades",
                table: "AccountTransactions",
                columns: new[] { "AccountId", "RowHash" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountTransactions_AccountId_SourceReference",
                schema: "trades",
                table: "AccountTransactions",
                columns: new[] { "AccountId", "SourceReference" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountTransactions_SecurityId",
                schema: "trades",
                table: "AccountTransactions",
                column: "SecurityId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountTransactions_UserId",
                schema: "trades",
                table: "AccountTransactions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Securities_UserId",
                schema: "trades",
                table: "Securities",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityAliases_BrokerId_Name",
                schema: "trades",
                table: "SecurityAliases",
                columns: new[] { "BrokerId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SecurityAliases_SecurityId",
                schema: "trades",
                table: "SecurityAliases",
                column: "SecurityId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityAliases_UserId",
                schema: "trades",
                table: "SecurityAliases",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountTransactions",
                schema: "trades");

            migrationBuilder.DropTable(
                name: "SecurityAliases",
                schema: "trades");

            migrationBuilder.DropTable(
                name: "Securities",
                schema: "trades");
        }
    }
}
