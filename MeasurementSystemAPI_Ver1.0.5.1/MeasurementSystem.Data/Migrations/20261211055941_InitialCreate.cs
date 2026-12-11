using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MeasurementSystemAPI.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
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

            migrationBuilder.CreateTable(
                name: "m_customer",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    representative_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    postal_code = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    prefectures = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    municipalities = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    street_address = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    building_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    phone_number = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_customer_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "m_floor_plan_template",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    wall_number = table.Column<int>(type: "integer", nullable: false),
                    entrance_position_number = table.Column<int>(type: "integer", nullable: false),
                    floor_plan_template_name = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_floor_plan_template_pkey", x => x.id);
                });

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

            migrationBuilder.CreateTable(
                name: "t_floor_pdf",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    floor_id = table.Column<int>(type: "integer", nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    filename = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    original_filename = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("t_floor_pdf_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "t_floor_plan_disabled_cell",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    floor_plan_id = table.Column<int>(type: "integer", nullable: false),
                    row_number = table.Column<int>(type: "integer", nullable: false),
                    col_number = table.Column<int>(type: "integer", nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("t_floor_plan_disabled_cell_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "t_floor_plan_template_disabled_cell",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    floor_plan_template_id = table.Column<int>(type: "integer", nullable: false),
                    row_number = table.Column<int>(type: "integer", nullable: false),
                    col_number = table.Column<int>(type: "integer", nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("t_floor_plan_template_disabled_cell_pkey", x => x.id);
                });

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

            migrationBuilder.CreateTable(
                name: "m_site",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    postal_code = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    prefectures = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    municipalities = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    street_address = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    building_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    manager_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    site_status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    complete = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_site_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_site_customer",
                        column: x => x.customer_id,
                        principalTable: "m_customer",
                        principalColumn: "id");
                });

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

            migrationBuilder.CreateTable(
                name: "m_user",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    login_id = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    password = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    role_id = table.Column<int>(type: "integer", nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_user_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_role",
                        column: x => x.role_id,
                        principalTable: "m_role",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "m_building",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    site_id = table.Column<int>(type: "integer", nullable: false),
                    building_number = table.Column<int>(type: "integer", nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    building_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_building_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_building_site",
                        column: x => x.site_id,
                        principalTable: "m_site",
                        principalColumn: "id");
                });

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

            migrationBuilder.CreateTable(
                name: "m_assignment",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    site_id = table.Column<int>(type: "integer", nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_assignment_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_assignment_site",
                        column: x => x.site_id,
                        principalTable: "m_site",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_assignment_user",
                        column: x => x.user_id,
                        principalTable: "m_user",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "m_floor",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    building_id = table.Column<int>(type: "integer", nullable: false),
                    floor_number = table.Column<int>(type: "integer", nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_floor_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_floor_building",
                        column: x => x.building_id,
                        principalTable: "m_building",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "m_room",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    floor_id = table.Column<int>(type: "integer", nullable: false),
                    room_number = table.Column<int>(type: "integer", nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_room_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_room_floor",
                        column: x => x.floor_id,
                        principalTable: "m_floor",
                        principalColumn: "id");
                });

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

            migrationBuilder.CreateTable(
                name: "m_window_number",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    floor_plan_id = table.Column<int>(type: "integer", nullable: false),
                    window_number = table.Column<int>(type: "integer", nullable: false),
                    wall_number = table.Column<int>(type: "integer", nullable: false),
                    position_number = table.Column<int>(type: "integer", nullable: false),
                    complete_flag = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("m_window_number_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_window_number_floor_plan",
                        column: x => x.floor_plan_id,
                        principalTable: "m_floor_plan",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "t_window_photo",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    window_number_id = table.Column<int>(type: "integer", nullable: false),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    delete_flag = table.Column<bool>(type: "boolean", nullable: false),
                    insert_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    insert_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    update_user = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    update_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("t_window_photo_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_window_number_photo",
                        column: x => x.window_number_id,
                        principalTable: "m_window_number",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "t_window_placement",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    window_number_id = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("t_window_placement_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_window_placement_window_number",
                        column: x => x.window_number_id,
                        principalTable: "m_window_number",
                        principalColumn: "id");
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

            migrationBuilder.InsertData(
                table: "m_role",
                columns: new[] { "id", "delete_flag", "insert_date_time", "insert_user", "name", "update_date_time", "update_user" },
                values: new object[,]
                {
                    { 1, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "ROLE_WORKER", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" },
                    { 2, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration", "ROLE_MANAGER", new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), "migration" }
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

            migrationBuilder.CreateIndex(
                name: "IX_m_assignment_site_id",
                table: "m_assignment",
                column: "site_id");

            migrationBuilder.CreateIndex(
                name: "IX_m_assignment_user_id",
                table: "m_assignment",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_m_building_site_id",
                table: "m_building",
                column: "site_id");

            migrationBuilder.CreateIndex(
                name: "IX_m_floor_building_id",
                table: "m_floor",
                column: "building_id");

            migrationBuilder.CreateIndex(
                name: "IX_m_floor_plan_room_id",
                table: "m_floor_plan",
                column: "room_id");

            migrationBuilder.CreateIndex(
                name: "IX_m_room_floor_id",
                table: "m_room",
                column: "floor_id");

            migrationBuilder.CreateIndex(
                name: "IX_m_site_customer_id",
                table: "m_site",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_m_user_role_id",
                table: "m_user",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_m_window_number_floor_plan_id",
                table: "m_window_number",
                column: "floor_plan_id");

            migrationBuilder.CreateIndex(
                name: "IX_m_window_number_template_floor_plan_template_id",
                table: "m_window_number_template",
                column: "floor_plan_template_id");

            migrationBuilder.CreateIndex(
                name: "IX_t_window_photo_window_number_id",
                table: "t_window_photo",
                column: "window_number_id");

            migrationBuilder.CreateIndex(
                name: "IX_t_window_placement_window_number_id",
                table: "t_window_placement",
                column: "window_number_id");

            migrationBuilder.CreateIndex(
                name: "IX_t_window_placement_template_window_number_template_id",
                table: "t_window_placement_template",
                column: "window_number_template_id");

            // HasData は ID を明示して INSERT するため、identity の採番位置を進めておく
            // （進めないとアプリからの最初の INSERT が ID 重複になる）
            migrationBuilder.Sql("SELECT setval(pg_get_serial_sequence('m_role', 'id'), (SELECT MAX(id) FROM m_role));");
            migrationBuilder.Sql("SELECT setval(pg_get_serial_sequence('m_sash_manufacturer', 'id'), (SELECT MAX(id) FROM m_sash_manufacturer));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "m_assignment");

            migrationBuilder.DropTable(
                name: "m_code");

            migrationBuilder.DropTable(
                name: "m_sash_manufacturer");

            migrationBuilder.DropTable(
                name: "t_floor_pdf");

            migrationBuilder.DropTable(
                name: "t_floor_plan_disabled_cell");

            migrationBuilder.DropTable(
                name: "t_floor_plan_template_disabled_cell");

            migrationBuilder.DropTable(
                name: "t_window_detail");

            migrationBuilder.DropTable(
                name: "t_window_photo");

            migrationBuilder.DropTable(
                name: "t_window_placement");

            migrationBuilder.DropTable(
                name: "t_window_placement_template");

            migrationBuilder.DropTable(
                name: "m_user");

            migrationBuilder.DropTable(
                name: "m_window_number");

            migrationBuilder.DropTable(
                name: "m_window_number_template");

            migrationBuilder.DropTable(
                name: "m_role");

            migrationBuilder.DropTable(
                name: "m_floor_plan");

            migrationBuilder.DropTable(
                name: "m_floor_plan_template");

            migrationBuilder.DropTable(
                name: "m_room");

            migrationBuilder.DropTable(
                name: "m_floor");

            migrationBuilder.DropTable(
                name: "m_building");

            migrationBuilder.DropTable(
                name: "m_site");

            migrationBuilder.DropTable(
                name: "m_customer");
        }
    }
}
