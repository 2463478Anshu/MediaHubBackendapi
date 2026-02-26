using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigContMngtAndSubsPtfrmApi.Migrations
{
    /// <inheritdoc />
    public partial class AddViewsCountToContentEngagementCounter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ViewsCount",
                table: "ContentEngagementCounters",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ViewsCount",
                table: "ContentEngagementCounters");
        }
    }
}
