using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OS.Repository.Migrations
{
    /// <summary>
    /// Status is stored as the enum member name (PLANOWANE, W_TOKU, ...). Older rows hold PascalCase values
    /// (for example 'WToku'), which EF can no longer convert. Data-only migration, the schema does not change.
    /// </summary>
    [DbContext(typeof(OsDbContext))]
    [Migration("20261129200000_NormalizeGrzybobranieStatus")]
    public partial class NormalizeGrzybobranieStatus : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Grzybobrania"
                SET "Status" = CASE REPLACE(REPLACE(REPLACE(UPPER("Status"), '_', ''), 'ń', 'N'), 'Ń', 'N')
                    WHEN 'PLANOWANE' THEN 'PLANOWANE'
                    WHEN 'ODROCZONE' THEN 'ODROCZONE'
                    WHEN 'WTOKU' THEN 'W_TOKU'
                    WHEN 'ZAKONCZONE' THEN 'ZAKONCZONE'
                    WHEN 'ZARCHIWIZOWANE' THEN 'ZARCHIWIZOWANE'
                    ELSE "Status"
                END;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
