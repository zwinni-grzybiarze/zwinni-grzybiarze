using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OS.Repository.Migrations
{
    /// <inheritdoc />
    public partial class AddGrzybiarzGoogleSubject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GoogleSubject",
                table: "Grzybiarze",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Grzybiarze_Email",
                table: "Grzybiarze",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Grzybiarze_GoogleSubject",
                table: "Grzybiarze",
                column: "GoogleSubject",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Grzybiarze_Email",
                table: "Grzybiarze");

            migrationBuilder.DropIndex(
                name: "IX_Grzybiarze_GoogleSubject",
                table: "Grzybiarze");

            migrationBuilder.DropColumn(
                name: "GoogleSubject",
                table: "Grzybiarze");
        }
    }
}
