using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MeasurementSystemAPI.Migrations
{
    /// <inheritdoc />
    public partial class CreateMRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "m_role",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_role_pkey", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "m_role",
                columns: new[] { "id", "delete_flag", "insert_date_time", "insert_user", "name", "update_date_time", "update_user" },
                values: new object[,]
                {
                    { 1, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "ROLE_WORKER", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { 2, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "ROLE_MANAGER", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" }
                });

            // HasData は ID を明示して INSERT するため、identity の採番位置を進めておく
            // （進めないとアプリからの最初の INSERT が ID 重複になる）
            migrationBuilder.Sql("SELECT setval(pg_get_serial_sequence('m_role', 'id'), (SELECT MAX(id) FROM m_role));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "m_role");
        }
    }
}
