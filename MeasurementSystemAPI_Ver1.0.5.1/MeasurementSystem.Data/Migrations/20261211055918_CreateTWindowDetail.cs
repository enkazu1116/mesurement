using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MeasurementSystemAPI.Migrations
{
    /// <inheritdoc />
    public partial class CreateTWindowDetail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "t_window_detail",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    window_number_id = table.Column<int>(type: "integer", nullable: false),
                    manufacturer = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    model_number = table.Column<string>(type: "character varying", nullable: true),
                    frame_estimate = table.Column<double>(type: "double precision", nullable: true),
                    window_type1 = table.Column<string>(type: "character varying", nullable: true),
                    g_type_mesh1 = table.Column<string>(type: "character varying", nullable: true),
                    w1 = table.Column<double>(type: "double precision", nullable: true),
                    vertical1 = table.Column<string>(type: "character varying", nullable: true),
                    window_type2 = table.Column<string>(type: "character varying", nullable: true),
                    g_type_mesh2 = table.Column<string>(type: "character varying", nullable: true),
                    w2 = table.Column<double>(type: "double precision", nullable: true),
                    vertical2 = table.Column<string>(type: "character varying", nullable: true),
                    window_type3 = table.Column<string>(type: "character varying", nullable: true),
                    g_type_mesh3 = table.Column<string>(type: "character varying", nullable: true),
                    w3 = table.Column<double>(type: "double precision", nullable: true),
                    h1 = table.Column<double>(type: "double precision", nullable: true),
                    crescent_below = table.Column<double>(type: "double precision", nullable: true),
                    nakasan_above = table.Column<double>(type: "double precision", nullable: true),
                    external_height = table.Column<double>(type: "double precision", nullable: true),
                    internal_shift_bottom = table.Column<double>(type: "double precision", nullable: true),
                    floor_height = table.Column<double>(type: "double precision", nullable: true),
                    bottom_angle_appearance = table.Column<double>(type: "double precision", nullable: true),
                    three_way_angle_appearance = table.Column<double>(type: "double precision", nullable: true),
                    shoji_inner_sash = table.Column<string>(type: "character varying", nullable: true),
                    internal_member_gap = table.Column<double>(type: "double precision", nullable: true),
                    internal_shift_left = table.Column<double>(type: "double precision", nullable: true),
                    internal_shift_top = table.Column<double>(type: "double precision", nullable: true),
                    internal_shift_right = table.Column<double>(type: "double precision", nullable: true),
                    internal_picture_frame_function = table.Column<double>(type: "double precision", nullable: true),
                    nd1_1 = table.Column<double>(type: "double precision", nullable: true),
                    nd1_2 = table.Column<double>(type: "double precision", nullable: true),
                    external_shift_left = table.Column<double>(type: "double precision", nullable: true),
                    external_shift_top = table.Column<double>(type: "double precision", nullable: true),
                    external_shift_right = table.Column<double>(type: "double precision", nullable: true),
                    chin = table.Column<double>(type: "double precision", nullable: true),
                    chin_slope = table.Column<double>(type: "double precision", nullable: true),
                    ventilation_fan_with_small_window = table.Column<string>(type: "character varying", nullable: true),
                    wac_ac = table.Column<string>(type: "character varying", nullable: true),
                    external_grid = table.Column<string>(type: "character varying", nullable: true),
                    baggage_status = table.Column<string>(type: "character varying", nullable: true),
                    remarks = table.Column<string>(type: "character varying", nullable: true),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    h2 = table.Column<double>(type: "double precision", nullable: true),
                    h3 = table.Column<double>(type: "double precision", nullable: true),
                    transom = table.Column<string>(type: "character varying", nullable: true),
                    direction = table.Column<string>(type: "character varying", nullable: true),
                    external_shift_bottomframe_top = table.Column<double>(type: "double precision", nullable: true),
                    external_shift_bottomframe_bottom = table.Column<double>(type: "double precision", nullable: true),
                    gd_up = table.Column<double>(type: "double precision", nullable: true),
                    gd_left = table.Column<double>(type: "double precision", nullable: true),
                    gd_right = table.Column<double>(type: "double precision", nullable: true),
                    gd_wateredge_overhang = table.Column<double>(type: "double precision", nullable: true),
                    gd_wateredge_eaves = table.Column<double>(type: "double precision", nullable: true),
                    wm = table.Column<double>(type: "double precision", nullable: true),
                    an = table.Column<double>(type: "double precision", nullable: true),
                    nh1 = table.Column<double>(type: "double precision", nullable: true),
                    nh2 = table.Column<double>(type: "double precision", nullable: true),
                    nh3 = table.Column<double>(type: "double precision", nullable: true),
                    gh1 = table.Column<double>(type: "double precision", nullable: true),
                    gh2 = table.Column<double>(type: "double precision", nullable: true),
                    gh3 = table.Column<double>(type: "double precision", nullable: true),
                    nw1 = table.Column<double>(type: "double precision", nullable: true),
                    nw2 = table.Column<double>(type: "double precision", nullable: true),
                    nw3 = table.Column<double>(type: "double precision", nullable: true),
                    gw1 = table.Column<double>(type: "double precision", nullable: true),
                    gw2 = table.Column<double>(type: "double precision", nullable: true),
                    gw3 = table.Column<double>(type: "double precision", nullable: true),
                    external_shift_bottom = table.Column<double>(type: "double precision", nullable: true),
                    nd2_1 = table.Column<double>(type: "double precision", nullable: true),
                    nd2_2 = table.Column<double>(type: "double precision", nullable: true),
                    nd3_1 = table.Column<double>(type: "double precision", nullable: true),
                    nd3_2 = table.Column<double>(type: "double precision", nullable: true),
                    nd4_1 = table.Column<double>(type: "double precision", nullable: true),
                    nd4_2 = table.Column<double>(type: "double precision", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("t_window_detail_pkey", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "t_window_detail");
        }
    }
}
