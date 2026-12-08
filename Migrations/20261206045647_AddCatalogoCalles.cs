using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ComAwaPot.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogoCalles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CalleId",
                table: "Tomas",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Calles",
                columns: table => new
                {
                    CalleId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Calles", x => x.CalleId);
                });

			// Transferir las calles existentes al nuevo catálogo.
			migrationBuilder.Sql("""
			    INSERT INTO "Calles" ("Nombre")
			    SELECT MIN(TRIM("Calle"))
			    FROM "Tomas"
			    WHERE "Calle" IS NOT NULL
			      AND TRIM("Calle") <> ''
			    GROUP BY TRIM("Calle") COLLATE NOCASE;
			    """);

			// Relacionar cada toma con su calle del catálogo.
			migrationBuilder.Sql("""
			    UPDATE "Tomas"
			    SET "CalleId" = (
			        SELECT c."CalleId"
			        FROM "Calles" c
			        WHERE TRIM("Tomas"."Calle") COLLATE NOCASE =
			              c."Nombre" COLLATE NOCASE
			        LIMIT 1
			    )
			    WHERE "Calle" IS NOT NULL
			      AND TRIM("Calle") <> '';
			    """);

            migrationBuilder.CreateIndex(
                name: "IX_Tomas_CalleId",
                table: "Tomas",
                column: "CalleId");

            migrationBuilder.CreateIndex(
                name: "IX_Calles_Nombre",
                table: "Calles",
                column: "Nombre",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Tomas_Calles_CalleId",
                table: "Tomas",
                column: "CalleId",
                principalTable: "Calles",
                principalColumn: "CalleId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tomas_Calles_CalleId",
                table: "Tomas");

            migrationBuilder.DropTable(
                name: "Calles");

            migrationBuilder.DropIndex(
                name: "IX_Tomas_CalleId",
                table: "Tomas");

            migrationBuilder.DropColumn(
                name: "CalleId",
                table: "Tomas");
        }
    }
}
