using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyFinance.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class OrigemEImpressaoDasTransacoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Impressao",
                table: "Transactions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Origem",
                table: "Transactions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_Impressao",
                table: "Transactions",
                column: "Impressao");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transactions_Impressao",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "Impressao",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "Origem",
                table: "Transactions");
        }
    }
}
