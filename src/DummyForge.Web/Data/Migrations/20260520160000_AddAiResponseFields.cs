using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DummyForge.Web.Data.Migrations
{
    public partial class AddAiResponseFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "UseAiResponse",
                table: "Endpoints",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AiHint",
                table: "Endpoints",
                type: "TEXT",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "UseAiResponse", table: "Endpoints");
            migrationBuilder.DropColumn(name: "AiHint", table: "Endpoints");
        }
    }
}
