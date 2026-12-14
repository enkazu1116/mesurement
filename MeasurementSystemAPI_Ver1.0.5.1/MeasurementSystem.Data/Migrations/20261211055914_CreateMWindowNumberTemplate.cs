using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MeasurementSystemAPI.Migrations
{
    /// <inheritdoc />
    public partial class CreateMWindowNumberTemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "m_window_number_template",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    floor_plan_template_id = table.Column<int>(type: "integer", nullable: false),
                    wall_number = table.Column<int>(type: "integer", nullable: false),
                    position_number = table.Column<int>(type: "integer", nullable: false),
                    window_number = table.Column<int>(type: "integer", nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_window_number_template_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_window_number_template_floor_plan_template",
                        column: x => x.floor_plan_template_id,
                        principalTable: "m_floor_plan_template",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_m_window_number_template_floor_plan_template_id",
                table: "m_window_number_template",
                column: "floor_plan_template_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "m_window_number_template");
        }
    }
}
