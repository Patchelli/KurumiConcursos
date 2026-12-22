using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KurumiConcursos.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddJourneyTrajectory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "journey_reference_goal",
                schema: "kurumi_concursos",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    journey_id = table.Column<long>(type: "bigint", nullable: false),
                    metric = table.Column<int>(type: "integer", nullable: false),
                    reference_value = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    maximum_score = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    personal_deadline = table.Column<DateOnly>(type: "date", nullable: true),
                    creation_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_update_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journey_reference_goal", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "journey_trajectory_snapshot",
                schema: "kurumi_concursos",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    journey_id = table.Column<long>(type: "bigint", nullable: false),
                    exam_date = table.Column<DateOnly>(type: "date", nullable: true),
                    used_deadline = table.Column<DateOnly>(type: "date", nullable: true),
                    deadline_kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    formula_version = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    input_snapshot_json = table.Column<string>(type: "jsonb", nullable: false),
                    result_json = table.Column<string>(type: "jsonb", nullable: false),
                    creation_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_update_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journey_trajectory_snapshot", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_journey_reference_goal_user_id_journey_id",
                schema: "kurumi_concursos",
                table: "journey_reference_goal",
                columns: new[] { "user_id", "journey_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journey_trajectory_snapshot_user_id_journey_id_creation_date",
                schema: "kurumi_concursos",
                table: "journey_trajectory_snapshot",
                columns: new[] { "user_id", "journey_id", "creation_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "journey_reference_goal",
                schema: "kurumi_concursos");

            migrationBuilder.DropTable(
                name: "journey_trajectory_snapshot",
                schema: "kurumi_concursos");
        }
    }
}
