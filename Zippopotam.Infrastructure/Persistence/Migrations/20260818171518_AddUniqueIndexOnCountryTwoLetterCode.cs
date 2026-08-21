using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Zippopotam.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueIndexOnCountryTwoLetterCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Countries_TwoLetterCode",
                table: "Countries",
                column: "TwoLetterCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Countries_TwoLetterCode",
                table: "Countries");
        }
    }
}
