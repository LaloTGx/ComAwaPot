using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ComAwaPot.Migrations
{
    /// <inheritdoc />
    public partial class EliminarModuloAportaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AportacionesPersonas");

            migrationBuilder.DropTable(
                name: "PagosAportacion");

            migrationBuilder.DropTable(
                name: "AportacionesExtraordinarias");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AportacionesExtraordinarias",
                columns: table => new
                {
                    AportacionExtraordinariaId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Concepto = table.Column<string>(type: "TEXT", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "TEXT", nullable: false),
                    FechaLimite = table.Column<DateTime>(type: "TEXT", nullable: true),
                    MontoPorPersona = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Observaciones = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AportacionesExtraordinarias", x => x.AportacionExtraordinariaId);
                });

            migrationBuilder.CreateTable(
                name: "AportacionesPersonas",
                columns: table => new
                {
                    AportacionPersonaId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AportacionExtraordinariaId = table.Column<int>(type: "INTEGER", nullable: false),
                    PersonaId = table.Column<int>(type: "INTEGER", nullable: false),
                    MontoEsperado = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    PersonaId1 = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AportacionesPersonas", x => x.AportacionPersonaId);
                    table.ForeignKey(
                        name: "FK_AportacionesPersonas_AportacionesExtraordinarias_AportacionExtraordinariaId",
                        column: x => x.AportacionExtraordinariaId,
                        principalTable: "AportacionesExtraordinarias",
                        principalColumn: "AportacionExtraordinariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AportacionesPersonas_Personas_PersonaId",
                        column: x => x.PersonaId,
                        principalTable: "Personas",
                        principalColumn: "PersonaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AportacionesPersonas_Personas_PersonaId1",
                        column: x => x.PersonaId1,
                        principalTable: "Personas",
                        principalColumn: "PersonaId");
                });

            migrationBuilder.CreateTable(
                name: "PagosAportacion",
                columns: table => new
                {
                    PagoAportacionId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AportacionExtraordinariaId = table.Column<int>(type: "INTEGER", nullable: false),
                    PersonaId = table.Column<int>(type: "INTEGER", nullable: false),
                    FechaPago = table.Column<DateTime>(type: "TEXT", nullable: false),
                    MontoPagado = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Observaciones = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagosAportacion", x => x.PagoAportacionId);
                    table.ForeignKey(
                        name: "FK_PagosAportacion_AportacionesExtraordinarias_AportacionExtraordinariaId",
                        column: x => x.AportacionExtraordinariaId,
                        principalTable: "AportacionesExtraordinarias",
                        principalColumn: "AportacionExtraordinariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PagosAportacion_Personas_PersonaId",
                        column: x => x.PersonaId,
                        principalTable: "Personas",
                        principalColumn: "PersonaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AportacionesPersonas_AportacionExtraordinariaId_PersonaId",
                table: "AportacionesPersonas",
                columns: new[] { "AportacionExtraordinariaId", "PersonaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AportacionesPersonas_PersonaId",
                table: "AportacionesPersonas",
                column: "PersonaId");

            migrationBuilder.CreateIndex(
                name: "IX_AportacionesPersonas_PersonaId1",
                table: "AportacionesPersonas",
                column: "PersonaId1");

            migrationBuilder.CreateIndex(
                name: "IX_PagosAportacion_AportacionExtraordinariaId",
                table: "PagosAportacion",
                column: "AportacionExtraordinariaId");

            migrationBuilder.CreateIndex(
                name: "IX_PagosAportacion_PersonaId",
                table: "PagosAportacion",
                column: "PersonaId");
        }
    }
}
