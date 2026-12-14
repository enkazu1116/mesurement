using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MeasurementSystemAPI.Migrations
{
    /// <inheritdoc />
    public partial class CreateTWindowPlacementTemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "t_window_placement_template",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    window_number_template_id = table.Column<int>(type: "integer", nullable: false),
                    cell_row = table.Column<int>(type: "integer", nullable: false),
                    cell_col = table.Column<int>(type: "integer", nullable: false),
                    edge_type = table.Column<int>(type: "integer", nullable: false),
                    position_index = table.Column<int>(type: "integer", nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("t_window_placement_template_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_window_placement_template_window_number_template",
                        column: x => x.window_number_template_id,
                        principalTable: "m_window_number_template",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_t_window_placement_template_window_number_template_id",
                table: "t_window_placement_template",
                column: "window_number_template_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "t_window_placement_template");
        }
    }
}
