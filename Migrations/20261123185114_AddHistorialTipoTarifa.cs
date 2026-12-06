using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ComAwaPot.Migrations
{
    /// <inheritdoc />
    public partial class AddHistorialTipoTarifa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HistorialTiposTarifa",
                columns: table => new
                {
                    HistorialTipoTarifaId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TomaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                    FechaInicio = table.Column<DateTime>(type: "TEXT", nullable: false),
                    FechaFin = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialTiposTarifa", x => x.HistorialTipoTarifaId);
                    table.ForeignKey(
                        name: "FK_HistorialTiposTarifa_Tomas_TomaId",
                        column: x => x.TomaId,
                        principalTable: "Tomas",
                        principalColumn: "TomaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HistorialTiposTarifa_TomaId",
                table: "HistorialTiposTarifa",
                column: "TomaId",
                unique: true,
                filter: "[FechaFin] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialTiposTarifa_TomaId_FechaInicio",
                table: "HistorialTiposTarifa",
                columns: new[] { "TomaId", "FechaInicio" },
                unique: true);

            migrationBuilder.Sql(
			    """
			    INSERT INTO HistorialTiposTarifa
			        (TomaId, Tipo, FechaInicio, FechaFin)
			    SELECT
			        TomaId,
			        TipoTarifa,
			        FechaRegistro,
			        NULL
			    FROM Tomas;
			    """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HistorialTiposTarifa");
        }
    }
}
