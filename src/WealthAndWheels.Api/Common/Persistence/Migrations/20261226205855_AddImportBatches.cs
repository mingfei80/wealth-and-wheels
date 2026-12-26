using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WealthAndWheels.Api.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddImportBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ImportBatchId",
                schema: "trades",
                table: "AccountTransactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ImportBatches",
                schema: "trades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileKind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FileHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PeriodStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ImportedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportBatches", x => x.Id);
                    table.CheckConstraint("CK_ImportBatches_PeriodIsInOrder", "[PeriodStartDate] <= [PeriodEndDate]");
                    table.ForeignKey(
                        name: "FK_ImportBatches_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "trades",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountTransactions_ImportBatchId",
                schema: "trades",
                table: "AccountTransactions",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_AccountId",
                schema: "trades",
                table: "ImportBatches",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_UserId",
                schema: "trades",
                table: "ImportBatches",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AccountTransactions_ImportBatches_ImportBatchId",
                schema: "trades",
                table: "AccountTransactions",
                column: "ImportBatchId",
                principalSchema: "trades",
                principalTable: "ImportBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountTransactions_ImportBatches_ImportBatchId",
                schema: "trades",
                table: "AccountTransactions");

            migrationBuilder.DropTable(
                name: "ImportBatches",
                schema: "trades");

            migrationBuilder.DropIndex(
                name: "IX_AccountTransactions_ImportBatchId",
                schema: "trades",
                table: "AccountTransactions");

            migrationBuilder.DropColumn(
                name: "ImportBatchId",
                schema: "trades",
                table: "AccountTransactions");
        }
    }
}
