using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OS.Repository.Migrations
{
    /// <inheritdoc />
    public partial class AddZadanieOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssignedToId",
                table: "Zadania",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedById",
                table: "Zadania",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Zadania_AssignedToId",
                table: "Zadania",
                column: "AssignedToId");

            migrationBuilder.CreateIndex(
                name: "IX_Zadania_CreatedById",
                table: "Zadania",
                column: "CreatedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Zadania_Grzybiarze_AssignedToId",
                table: "Zadania",
                column: "AssignedToId",
                principalTable: "Grzybiarze",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Zadania_Grzybiarze_CreatedById",
                table: "Zadania",
                column: "CreatedById",
                principalTable: "Grzybiarze",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Zadania_Grzybiarze_AssignedToId",
                table: "Zadania");

            migrationBuilder.DropForeignKey(
                name: "FK_Zadania_Grzybiarze_CreatedById",
                table: "Zadania");

            migrationBuilder.DropIndex(
                name: "IX_Zadania_AssignedToId",
                table: "Zadania");

            migrationBuilder.DropIndex(
                name: "IX_Zadania_CreatedById",
                table: "Zadania");

            migrationBuilder.DropColumn(
                name: "AssignedToId",
                table: "Zadania");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "Zadania");
        }
    }
}
