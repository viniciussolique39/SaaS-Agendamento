using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendamentoLocal.Server.Dados.Migrations
{
    /// <inheritdoc />
    public partial class ConfiguracaoSincronizacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IntervaloSincronizacaoMinutos",
                table: "Negocios",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IntervaloSincronizacaoMinutos",
                table: "Negocios");
        }
    }
}
