using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Conciliacao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "conciliacoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CriadaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conciliacoes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "extrato",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdExterno = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Documento = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_extrato", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "lancamentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdExterno = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Documento = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lancamentos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "itens_conciliados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExtratoId = table.Column<Guid>(type: "uuid", nullable: true),
                    LancamentoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Situacao = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Motivo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Regra = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Justificativa = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ResolvidaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConciliacaoId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_itens_conciliados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_itens_conciliados_conciliacoes_ConciliacaoId",
                        column: x => x.ConciliacaoId,
                        principalTable: "conciliacoes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_itens_conciliados_extrato_ExtratoId",
                        column: x => x.ExtratoId,
                        principalTable: "extrato",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_itens_conciliados_lancamentos_LancamentoId",
                        column: x => x.LancamentoId,
                        principalTable: "lancamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_conciliacoes_CriadaEm",
                table: "conciliacoes",
                column: "CriadaEm");

            migrationBuilder.CreateIndex(
                name: "IX_extrato_IdExterno",
                table: "extrato",
                column: "IdExterno",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_itens_conciliados_ConciliacaoId",
                table: "itens_conciliados",
                column: "ConciliacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_itens_conciliados_ExtratoId",
                table: "itens_conciliados",
                column: "ExtratoId");

            migrationBuilder.CreateIndex(
                name: "IX_itens_conciliados_LancamentoId",
                table: "itens_conciliados",
                column: "LancamentoId");

            migrationBuilder.CreateIndex(
                name: "IX_lancamentos_IdExterno",
                table: "lancamentos",
                column: "IdExterno",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "itens_conciliados");

            migrationBuilder.DropTable(
                name: "conciliacoes");

            migrationBuilder.DropTable(
                name: "extrato");

            migrationBuilder.DropTable(
                name: "lancamentos");
        }
    }
}
