using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MeasurementSystemAPI.Migrations
{
    /// <inheritdoc />
    public partial class CreateMSashManufacturer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "m_sash_manufacturer",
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
                    table.PrimaryKey("m_sash_manufacturer_pkey", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "m_sash_manufacturer",
                columns: new[] { "id", "delete_flag", "insert_date_time", "insert_user", "name", "update_date_time", "update_user" },
                values: new object[,]
                {
                    { 1, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "三協", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { 2, true, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "東邦", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { 3, true, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "明治", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { 4, true, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "伊達", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { 5, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "LIXIL", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { 6, true, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "アイシン", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { 7, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "YKK", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { 8, true, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "FVR", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" }
                });

            // HasData は ID を明示して INSERT するため、identity の採番位置を進めておく
            // （進めないとアプリからの最初の INSERT が ID 重複になる）
            migrationBuilder.Sql("SELECT setval(pg_get_serial_sequence('m_sash_manufacturer', 'id'), (SELECT MAX(id) FROM m_sash_manufacturer));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "m_sash_manufacturer");
        }
    }
}
