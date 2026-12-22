using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KurumiConcursos.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddStudyActivityType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "activity_type",
                schema: "kurumi_concursos",
                table: "study_timer_session",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "activity_type",
                schema: "kurumi_concursos",
                table: "focus_session",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "activity_type",
                schema: "kurumi_concursos",
                table: "study_timer_session");

            migrationBuilder.DropColumn(
                name: "activity_type",
                schema: "kurumi_concursos",
                table: "focus_session");
        }
    }
}
