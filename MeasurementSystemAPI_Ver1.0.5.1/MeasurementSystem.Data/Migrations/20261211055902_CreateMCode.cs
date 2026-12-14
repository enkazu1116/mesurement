using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MeasurementSystemAPI.Migrations
{
    /// <inheritdoc />
    public partial class CreateMCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "m_code",
                columns: table => new
                {
                    type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    value = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    name = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_code_pkey", x => new { x.type, x.value });
                });

            migrationBuilder.InsertData(
                table: "m_code",
                columns: new[] { "type", "value", "delete_flag", "insert_date_time", "insert_user", "name", "update_date_time", "update_user" },
                values: new object[,]
                {
                    { "direction", "1", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "右吊元(R)", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "direction", "2", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "左吊元(L)", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "existence", "0", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "有", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "existence", "1", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "無", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "quantity", "0", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "少", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "quantity", "1", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "普", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "quantity", "2", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "多", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "status", "1", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "未着工", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "status", "2", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "着工中", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "status", "3", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "完工", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "window_type", "0", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "引き違い", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "window_type", "1", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "FIX", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "window_type", "2", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "ドア", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { "window_type", "3", false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "すべり出し", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "m_code");
        }
    }
}
