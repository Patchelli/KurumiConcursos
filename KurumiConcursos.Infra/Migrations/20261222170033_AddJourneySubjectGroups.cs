using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KurumiConcursos.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddJourneySubjectGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "journey_subject_group",
                schema: "kurumi_concursos",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    journey_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    minimum_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    minimum_metric = table.Column<int>(type: "integer", nullable: false),
                    creation_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_update_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journey_subject_group", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "journey_subject_group_area",
                schema: "kurumi_concursos",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    journey_subject_group_id = table.Column<long>(type: "bigint", nullable: false),
                    knowledge_area_id = table.Column<long>(type: "bigint", nullable: false),
                    creation_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_update_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journey_subject_group_area", x => x.id);
                    table.ForeignKey(
                        name: "FK_journey_subject_group_area_journey_subject_group_journey_su~",
                        column: x => x.journey_subject_group_id,
                        principalSchema: "kurumi_concursos",
                        principalTable: "journey_subject_group",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_journey_subject_group_user_id_journey_id_name",
                schema: "kurumi_concursos",
                table: "journey_subject_group",
                columns: new[] { "user_id", "journey_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journey_subject_group_area_journey_subject_group_id_knowled~",
                schema: "kurumi_concursos",
                table: "journey_subject_group_area",
                columns: new[] { "journey_subject_group_id", "knowledge_area_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "journey_subject_group_area",
                schema: "kurumi_concursos");

            migrationBuilder.DropTable(
                name: "journey_subject_group",
                schema: "kurumi_concursos");
        }
    }
}
