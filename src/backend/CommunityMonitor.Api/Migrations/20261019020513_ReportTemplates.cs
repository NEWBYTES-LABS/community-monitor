#pragma warning disable CA1861
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814

namespace CommunityMonitor.Api.Migrations
{

    public partial class ReportTemplates : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "report_templates",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    category_id = table.Column<int>(type: "integer", nullable: false),
                    key = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    title_i18n_json = table.Column<string>(type: "jsonb", nullable: false),
                    description_i18n_json = table.Column<string>(type: "jsonb", nullable: false),
                    severity_option_id = table.Column<int>(type: "integer", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_report_templates", x => x.id);
                    table.ForeignKey(
                        name: "FK_report_templates_report_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "report_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_report_templates_severity_options_severity_option_id",
                        column: x => x.severity_option_id,
                        principalTable: "severity_options",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "report_templates",
                columns: new[] { "id", "category_id", "description_i18n_json", "key", "severity_option_id", "sort_order", "title_i18n_json" },
                values: new object[,]
                {
                    { 1, 1, "{\"es\":\"No hay suministro eléctrico en la zona.\",\"en\":\"No power supply in the area.\"}", "outage", 3, 1, "{\"es\":\"Apagón / sin luz\",\"en\":\"Power outage\"}" },
                    { 2, 1, "{\"es\":\"Cable eléctrico caído o suelto; riesgo de electrocución.\",\"en\":\"Fallen or loose power cable; electrocution risk.\"}", "fallen-cable", 3, 2, "{\"es\":\"Cable caído\",\"en\":\"Fallen cable\"}" },
                    { 3, 1, "{\"es\":\"La luz se va y regresa constantemente.\",\"en\":\"Power keeps cutting in and out.\"}", "intermittent", 2, 3, "{\"es\":\"Cortes intermitentes\",\"en\":\"Intermittent cuts\"}" },
                    { 4, 1, "{\"es\":\"Bajo voltaje: las luces parpadean o los aparatos no funcionan bien.\",\"en\":\"Low voltage: flickering lights or appliances not working properly.\"}", "low-voltage", 1, 4, "{\"es\":\"Bajo voltaje\",\"en\":\"Low voltage\"}" },
                    { 5, 2, "{\"es\":\"No hay suministro de agua en la zona.\",\"en\":\"No water supply in the area.\"}", "no-service", 6, 1, "{\"es\":\"Sin servicio\",\"en\":\"No service\"}" },
                    { 6, 2, "{\"es\":\"La presión del agua es muy baja o intermitente.\",\"en\":\"Water pressure is very low or intermittent.\"}", "low-pressure", 5, 2, "{\"es\":\"Baja presión\",\"en\":\"Low pressure\"}" },
                    { 7, 2, "{\"es\":\"Fuga visible de agua en la vía pública.\",\"en\":\"Visible water leak on public property.\"}", "water-leak", 6, 3, "{\"es\":\"Fuga de agua\",\"en\":\"Water leak\"}" },
                    { 8, 2, "{\"es\":\"El agua sale turbia, con color u olor extraño.\",\"en\":\"Water comes out cloudy, discolored or smelly.\"}", "water-quality", 5, 4, "{\"es\":\"Agua turbia\",\"en\":\"Dirty water\"}" },
                    { 9, 3, "{\"es\":\"Sin conexión a internet en la zona.\",\"en\":\"No internet connection in the area.\"}", "no-service", 9, 1, "{\"es\":\"Sin servicio\",\"en\":\"No service\"}" },
                    { 10, 3, "{\"es\":\"La conexión se cae constantemente.\",\"en\":\"Connection drops constantly.\"}", "intermittent", 8, 2, "{\"es\":\"Servicio intermitente\",\"en\":\"Intermittent service\"}" },
                    { 11, 3, "{\"es\":\"La velocidad es mucho menor a la contratada.\",\"en\":\"Speed is much lower than contracted.\"}", "slow", 8, 3, "{\"es\":\"Velocidad lenta\",\"en\":\"Slow speed\"}" },
                    { 12, 4, "{\"es\":\"Bache en la calle que puede dañar vehículos.\",\"en\":\"Pothole in the street that can damage vehicles.\"}", "pothole", 11, 1, "{\"es\":\"Bache\",\"en\":\"Pothole\"}" },
                    { 13, 4, "{\"es\":\"Luminaria pública apagada o descompuesta.\",\"en\":\"Public streetlight off or broken.\"}", "streetlight", 10, 2, "{\"es\":\"Luminaria apagada\",\"en\":\"Broken streetlight\"}" },
                    { 14, 4, "{\"es\":\"Acumulación de agua que obstruye el paso.\",\"en\":\"Water accumulation blocking the way.\"}", "flooding", 12, 3, "{\"es\":\"Encharcamiento\",\"en\":\"Flooding\"}" },
                    { 15, 4, "{\"es\":\"Señal de tránsito caída, dañada o faltante.\",\"en\":\"Traffic sign fallen, damaged or missing.\"}", "signage", 10, 4, "{\"es\":\"Señalización dañada\",\"en\":\"Damaged signage\"}" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_report_templates_category_id_key",
                table: "report_templates",
                columns: new[] { "category_id", "key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_report_templates_severity_option_id",
                table: "report_templates",
                column: "severity_option_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "report_templates");
        }
    }
}
