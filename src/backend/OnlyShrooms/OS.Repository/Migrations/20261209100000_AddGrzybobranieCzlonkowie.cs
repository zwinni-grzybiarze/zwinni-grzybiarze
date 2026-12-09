using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OS.Repository.Migrations
{
    [DbContext(typeof(OsDbContext))]
    [Migration("20261209100000_AddGrzybobranieCzlonkowie")]
    public partial class AddGrzybobranieCzlonkowie : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GrzybobranieCzlonkowie",
                columns: table => new
                {
                    GrzybobranieId = table.Column<int>(type: "INTEGER", nullable: false),
                    GrzybiarzId = table.Column<int>(type: "INTEGER", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GrzybobranieCzlonkowie", x => new { x.GrzybobranieId, x.GrzybiarzId });
                    table.ForeignKey(
                        name: "FK_GrzybobranieCzlonkowie_Grzybobrania_GrzybobranieId",
                        column: x => x.GrzybobranieId,
                        principalTable: "Grzybobrania",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GrzybobranieCzlonkowie_Grzybiarze_GrzybiarzId",
                        column: x => x.GrzybiarzId,
                        principalTable: "Grzybiarze",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GrzybobranieCzlonkowie_GrzybiarzId",
                table: "GrzybobranieCzlonkowie",
                column: "GrzybiarzId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GrzybobranieCzlonkowie");
        }
    }
}
