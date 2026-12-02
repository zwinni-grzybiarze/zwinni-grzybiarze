using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OS.Repository.Migrations
{
    /// <inheritdoc />
    public partial class AddRolesAndMembership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CreatedById",
                table: "Grzybobrania",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Rola",
                table: "Grzybiarze",
                type: "TEXT",
                maxLength: 32,
                nullable: false,
                defaultValue: "Uzytkownik");

            migrationBuilder.CreateTable(
                name: "GrzybobranieMembers",
                columns: table => new
                {
                    GrzybobranieId = table.Column<int>(type: "INTEGER", nullable: false),
                    GrzybiarzId = table.Column<int>(type: "INTEGER", nullable: false),
                    Rola = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    JoinedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GrzybobranieMembers", x => new { x.GrzybobranieId, x.GrzybiarzId });
                    table.ForeignKey(
                        name: "FK_GrzybobranieMembers_Grzybiarze_GrzybiarzId",
                        column: x => x.GrzybiarzId,
                        principalTable: "Grzybiarze",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GrzybobranieMembers_Grzybobrania_GrzybobranieId",
                        column: x => x.GrzybobranieId,
                        principalTable: "Grzybobrania",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Grzybobrania_CreatedById",
                table: "Grzybobrania",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_GrzybobranieMembers_GrzybiarzId",
                table: "GrzybobranieMembers",
                column: "GrzybiarzId");

            migrationBuilder.AddForeignKey(
                name: "FK_Grzybobrania_Grzybiarze_CreatedById",
                table: "Grzybobrania",
                column: "CreatedById",
                principalTable: "Grzybiarze",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Preserve access and ownership for forays that predate membership tracking.
            // Task creators are the strongest available ownership signal.
            migrationBuilder.Sql(
                """
                INSERT OR IGNORE INTO GrzybobranieMembers
                    (GrzybobranieId, GrzybiarzId, Rola, JoinedAtUtc)
                SELECT DISTINCT
                    z.GrzybobranieId,
                    z.CreatedById,
                    CASE WHEN z.CreatedById = (
                        SELECT MIN(z2.CreatedById)
                        FROM Zadania z2
                        WHERE z2.GrzybobranieId = z.GrzybobranieId
                          AND z2.CreatedById IS NOT NULL
                    ) THEN 'Organizator' ELSE 'Grzybiarz' END,
                    strftime('%Y-%m-%dT%H:%M:%fZ', 'now')
                FROM Zadania z
                WHERE z.GrzybobranieId IS NOT NULL
                  AND z.CreatedById IS NOT NULL;
                """);

            // Forays with no task ownership data get a deterministic fallback organizer.
            migrationBuilder.Sql(
                """
                INSERT OR IGNORE INTO GrzybobranieMembers
                    (GrzybobranieId, GrzybiarzId, Rola, JoinedAtUtc)
                SELECT
                    g.Id,
                    (SELECT MIN(u.Id) FROM Grzybiarze u),
                    'Organizator',
                    strftime('%Y-%m-%dT%H:%M:%fZ', 'now')
                FROM Grzybobrania g
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM GrzybobranieMembers m
                    WHERE m.GrzybobranieId = g.Id
                )
                  AND EXISTS (SELECT 1 FROM Grzybiarze u);
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Grzybobrania_Grzybiarze_CreatedById",
                table: "Grzybobrania");

            migrationBuilder.DropTable(
                name: "GrzybobranieMembers");

            migrationBuilder.DropIndex(
                name: "IX_Grzybobrania_CreatedById",
                table: "Grzybobrania");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "Grzybobrania");

            migrationBuilder.DropColumn(
                name: "Rola",
                table: "Grzybiarze");
        }
    }
}
