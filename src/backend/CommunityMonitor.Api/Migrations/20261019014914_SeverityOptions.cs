#pragma warning disable CA1861
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814

namespace CommunityMonitor.Api.Migrations
{

    public partial class SeverityOptions : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "severity_option_id",
                table: "reports",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "severity_options",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    category_id = table.Column<int>(type: "integer", nullable: false),
                    key = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name_i18n_json = table.Column<string>(type: "jsonb", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_severity_options", x => x.id);
                    table.ForeignKey(
                        name: "FK_severity_options_report_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "report_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "severity_options",
                columns: new[] { "id", "category_id", "key", "name_i18n_json", "sort_order" },
                values: new object[,]
                {
                    { 1, 1, "low", "{\"es\":\"Baja\",\"en\":\"Low\"}", 1 },
                    { 2, 1, "medium", "{\"es\":\"Media\",\"en\":\"Medium\"}", 2 },
                    { 3, 1, "high", "{\"es\":\"Alta\",\"en\":\"High\"}", 3 },
                    { 4, 2, "low", "{\"es\":\"Baja\",\"en\":\"Low\"}", 1 },
                    { 5, 2, "medium", "{\"es\":\"Media\",\"en\":\"Medium\"}", 2 },
                    { 6, 2, "high", "{\"es\":\"Alta\",\"en\":\"High\"}", 3 },
                    { 7, 3, "low", "{\"es\":\"Baja\",\"en\":\"Low\"}", 1 },
                    { 8, 3, "medium", "{\"es\":\"Media\",\"en\":\"Medium\"}", 2 },
                    { 9, 3, "high", "{\"es\":\"Alta\",\"en\":\"High\"}", 3 },
                    { 10, 4, "low", "{\"es\":\"Baja\",\"en\":\"Low\"}", 1 },
                    { 11, 4, "medium", "{\"es\":\"Media\",\"en\":\"Medium\"}", 2 },
                    { 12, 4, "high", "{\"es\":\"Alta\",\"en\":\"High\"}", 3 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_reports_severity_option_id",
                table: "reports",
                column: "severity_option_id");

            migrationBuilder.CreateIndex(
                name: "IX_severity_options_category_id_key",
                table: "severity_options",
                columns: new[] { "category_id", "key" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_reports_severity_options_severity_option_id",
                table: "reports",
                column: "severity_option_id",
                principalTable: "severity_options",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_reports_severity_options_severity_option_id",
                table: "reports");

            migrationBuilder.DropTable(
                name: "severity_options");

            migrationBuilder.DropIndex(
                name: "IX_reports_severity_option_id",
                table: "reports");

            migrationBuilder.DropColumn(
                name: "severity_option_id",
                table: "reports");
        }
    }
}
