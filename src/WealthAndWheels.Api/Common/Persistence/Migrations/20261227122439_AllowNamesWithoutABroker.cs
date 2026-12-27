using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WealthAndWheels.Api.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowNamesWithoutABroker : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SecurityAliases_BrokerId_Name",
                schema: "trades",
                table: "SecurityAliases");

            migrationBuilder.AlterColumn<Guid>(
                name: "BrokerId",
                schema: "trades",
                table: "SecurityAliases",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityAliases_BrokerId",
                schema: "trades",
                table: "SecurityAliases",
                column: "BrokerId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityAliases_UserId_BrokerId_Name",
                schema: "trades",
                table: "SecurityAliases",
                columns: new[] { "UserId", "BrokerId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SecurityAliases_BrokerId",
                schema: "trades",
                table: "SecurityAliases");

            migrationBuilder.DropIndex(
                name: "IX_SecurityAliases_UserId_BrokerId_Name",
                schema: "trades",
                table: "SecurityAliases");

            migrationBuilder.AlterColumn<Guid>(
                name: "BrokerId",
                schema: "trades",
                table: "SecurityAliases",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SecurityAliases_BrokerId_Name",
                schema: "trades",
                table: "SecurityAliases",
                columns: new[] { "BrokerId", "Name" },
                unique: true);
        }
    }
}
