#pragma warning disable CA1861
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CommunityMonitor.Api.Migrations
{
    /// <inheritdoc />
    public partial class AnimalCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "report_categories",
                columns: new[] { "id", "key", "name_i18n_json" },
                values: new object[] { 5, "animals", "{\"es\":\"Animales\",\"en\":\"Animals\"}" });

            migrationBuilder.InsertData(
                table: "severity_options",
                columns: new[] { "id", "category_id", "key", "name_i18n_json", "sort_order" },
                values: new object[,]
                {
                    { 13, 5, "low", "{\"es\":\"Baja\",\"en\":\"Low\"}", 1 },
                    { 14, 5, "medium", "{\"es\":\"Media\",\"en\":\"Medium\"}", 2 },
                    { 15, 5, "high", "{\"es\":\"Alta\",\"en\":\"High\"}", 3 }
                });

            migrationBuilder.InsertData(
                table: "report_templates",
                columns: new[] { "id", "category_id", "description_i18n_json", "key", "severity_option_id", "sort_order", "title_i18n_json" },
                values: new object[,]
                {
                    { 16, 5, "{\"es\":\"Perro, gato u otro animal en la calle sin dueño.\",\"en\":\"Dog, cat or other animal on the street with no owner.\"}", "stray", 14, 1, "{\"es\":\"Animal callejero\",\"en\":\"Stray animal\"}" },
                    { 17, 5, "{\"es\":\"Animal lastimado o atropellado que necesita atención.\",\"en\":\"Injured or run-over animal that needs attention.\"}", "injured", 15, 2, "{\"es\":\"Animal herido\",\"en\":\"Injured animal\"}" },
                    { 18, 5, "{\"es\":\"Animal sufriendo maltrato o abandono.\",\"en\":\"Animal suffering abuse or neglect.\"}", "abuse", 15, 3, "{\"es\":\"Maltrato animal\",\"en\":\"Animal abuse\"}" },
                    { 19, 5, "{\"es\":\"Animal muerto en la vía pública.\",\"en\":\"Dead animal on public property.\"}", "dead-animal", 14, 4, "{\"es\":\"Animal muerto\",\"en\":\"Dead animal\"}" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "report_templates",
                keyColumn: "id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "report_templates",
                keyColumn: "id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "report_templates",
                keyColumn: "id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "report_templates",
                keyColumn: "id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "severity_options",
                keyColumn: "id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "severity_options",
                keyColumn: "id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "severity_options",
                keyColumn: "id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "report_categories",
                keyColumn: "id",
                keyValue: 5);
        }
    }
}
