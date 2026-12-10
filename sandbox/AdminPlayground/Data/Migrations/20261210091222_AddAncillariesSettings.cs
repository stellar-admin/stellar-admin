using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AdminPlayground.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAncillariesSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AncillariesSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Domain = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Provider = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AncillariesSettings", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "AncillariesSettings",
                columns: new[] { "Id", "Domain", "Provider" },
                values: new object[,]
                {
                    { 1, "AU NZ", "Alpha" },
                    { 2, "US CA", "Beta" },
                    { 3, "JP", "Alpha" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AncillariesSettings");
        }
    }
}
