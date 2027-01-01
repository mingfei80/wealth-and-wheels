using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WealthAndWheels.Api.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                schema: "expenses",
                table: "Payments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CategoryGroups",
                schema: "expenses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoryGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                schema: "expenses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CategoryGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Categories_CategoryGroups_CategoryGroupId",
                        column: x => x.CategoryGroupId,
                        principalSchema: "expenses",
                        principalTable: "CategoryGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_CategoryId",
                schema: "expenses",
                table: "Payments",
                column: "CategoryId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_OnlySpendingHasCategory",
                schema: "expenses",
                table: "Payments",
                sql: "[CategoryId] IS NULL OR [Type] = 'Spending'");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_CategoryGroupId",
                schema: "expenses",
                table: "Categories",
                column: "CategoryGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_UserId",
                schema: "expenses",
                table: "Categories",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_UserId_Name",
                schema: "expenses",
                table: "Categories",
                columns: new[] { "UserId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoryGroups_UserId",
                schema: "expenses",
                table: "CategoryGroups",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CategoryGroups_UserId_Name",
                schema: "expenses",
                table: "CategoryGroups",
                columns: new[] { "UserId", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Categories_CategoryId",
                schema: "expenses",
                table: "Payments",
                column: "CategoryId",
                principalSchema: "expenses",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Categories_CategoryId",
                schema: "expenses",
                table: "Payments");

            migrationBuilder.DropTable(
                name: "Categories",
                schema: "expenses");

            migrationBuilder.DropTable(
                name: "CategoryGroups",
                schema: "expenses");

            migrationBuilder.DropIndex(
                name: "IX_Payments_CategoryId",
                schema: "expenses",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_OnlySpendingHasCategory",
                schema: "expenses",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                schema: "expenses",
                table: "Payments");
        }
    }
}
