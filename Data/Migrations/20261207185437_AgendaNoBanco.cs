using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControleEstoque.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgendaNoBanco : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "agenda_itens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tarefa = table.Column<bool>(type: "boolean", nullable: false),
                    data = table.Column<DateTime>(type: "date", nullable: false),
                    titulo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    horario = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    observacoes = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    participantes = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agenda_itens", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "entregadores",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_entregadores", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "escala_entregas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    data = table.Column<DateTime>(type: "date", nullable: false),
                    entregador = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    turno = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_escala_entregas", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_agenda_itens_tarefa_data",
                table: "agenda_itens",
                columns: new[] { "tarefa", "data" });

            migrationBuilder.CreateIndex(
                name: "ix_entregadores_nome",
                table: "entregadores",
                column: "nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_escala_entregas_data",
                table: "escala_entregas",
                column: "data");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agenda_itens");

            migrationBuilder.DropTable(
                name: "entregadores");

            migrationBuilder.DropTable(
                name: "escala_entregas");
        }
    }
}
