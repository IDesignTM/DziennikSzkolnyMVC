using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DziennikSzkolnyMVC.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTeachersAndTutors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TutorId",
                table: "SchoolClasses",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ApplicationUserSubject",
                columns: table => new
                {
                    TaughtSubjectsId = table.Column<int>(type: "INTEGER", nullable: false),
                    TeachersId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationUserSubject", x => new { x.TaughtSubjectsId, x.TeachersId });
                    table.ForeignKey(
                        name: "FK_ApplicationUserSubject_AspNetUsers_TeachersId",
                        column: x => x.TeachersId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ApplicationUserSubject_Subjects_TaughtSubjectsId",
                        column: x => x.TaughtSubjectsId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolClasses_TutorId",
                table: "SchoolClasses",
                column: "TutorId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationUserSubject_TeachersId",
                table: "ApplicationUserSubject",
                column: "TeachersId");

            migrationBuilder.AddForeignKey(
                name: "FK_SchoolClasses_AspNetUsers_TutorId",
                table: "SchoolClasses",
                column: "TutorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SchoolClasses_AspNetUsers_TutorId",
                table: "SchoolClasses");

            migrationBuilder.DropTable(
                name: "ApplicationUserSubject");

            migrationBuilder.DropIndex(
                name: "IX_SchoolClasses_TutorId",
                table: "SchoolClasses");

            migrationBuilder.DropColumn(
                name: "TutorId",
                table: "SchoolClasses");
        }
    }
}
