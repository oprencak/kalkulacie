using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kalkulacie.Core.Migrations
{
    /// <inheritdoc />
    public partial class AddPriceII : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PriceIICashPayment",
                table: "PricingSettings",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PriceIILaborCoefficient",
                table: "PricingSettings",
                type: "TEXT",
                nullable: false,
                defaultValue: 1m); // koeficient 1 = práca bez zmeny; existujúci riadok s koeficientmi sa inak nemení

            migrationBuilder.AddColumn<decimal>(
                name: "PriceIITransport",
                table: "PricingSettings",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            // Uložené zostavy vznikli bez Ceny II: nové stĺpce (Cena II a jej rozpis) v nich ostávajú vypnuté,
            // aby sa ich tlač a export nezmenili. Používateľ si ich zapne cez „Stĺpce…“ (kľúče sú v PriceListForm).
            migrationBuilder.Sql(
                "UPDATE CalculationEditions SET HiddenColumns = " +
                "CASE WHEN HiddenColumns = '' THEN '' ELSE HiddenColumns || ',' END || " +
                "'labor2,uvn2,transport,cash,price2';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceIICashPayment",
                table: "PricingSettings");

            migrationBuilder.DropColumn(
                name: "PriceIILaborCoefficient",
                table: "PricingSettings");

            migrationBuilder.DropColumn(
                name: "PriceIITransport",
                table: "PricingSettings");
        }
    }
}
