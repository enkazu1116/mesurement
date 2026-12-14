using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MeasurementSystemAPI.Migrations
{
    /// <inheritdoc />
    public partial class CreateMFloorPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "m_floor_plan",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    room_id = table.Column<int>(type: "integer", nullable: false),
                    wall_number = table.Column<int>(type: "integer", nullable: false),
                    entrance_position_number = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_floor_plan_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_floor_plan_room",
                        column: x => x.room_id,
                        principalTable: "m_room",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_m_floor_plan_room_id",
                table: "m_floor_plan",
                column: "room_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "m_floor_plan");
        }
    }
}
