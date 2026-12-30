using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Conciliacao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NumeroEVersaoDaConciliacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_conciliacoes_CriadaEm",
                table: "conciliacoes");

            migrationBuilder.AddColumn<int>(
                name: "Numero",
                table: "conciliacoes",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Versao",
                table: "conciliacoes",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // As conciliações que já existem recebem o número pela ordem em que foram feitas.
            migrationBuilder.Sql("""
                UPDATE conciliacoes c SET "Numero" = n.numero
                FROM (SELECT "Id", row_number() OVER (ORDER BY "CriadaEm", "Id") AS numero FROM conciliacoes) n
                WHERE n."Id" = c."Id";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_conciliacoes_Numero",
                table: "conciliacoes",
                column: "Numero",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_conciliacoes_Numero",
                table: "conciliacoes");

            migrationBuilder.DropColumn(
                name: "Numero",
                table: "conciliacoes");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "conciliacoes");

            migrationBuilder.CreateIndex(
                name: "IX_conciliacoes_CriadaEm",
                table: "conciliacoes",
                column: "CriadaEm");
        }
    }
}
