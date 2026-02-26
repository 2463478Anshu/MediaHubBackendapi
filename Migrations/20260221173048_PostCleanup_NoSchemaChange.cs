using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigContMngtAndSubsPtfrmApi.Migrations
{
    /// <inheritdoc />
    public partial class PostCleanup_NoSchemaChange : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CreatorEngagementCounters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscribersCount = table.Column<long>(type: "bigint", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CreatorEngagementCounters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CreatorFollows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FollowerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CreatorFollows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CreatorEngagementCounters_CreatorUserId",
                table: "CreatorEngagementCounters",
                column: "CreatorUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CreatorFollows_CreatorUserId_FollowerUserId",
                table: "CreatorFollows",
                columns: new[] { "CreatorUserId", "FollowerUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CreatorEngagementCounters");

            migrationBuilder.DropTable(
                name: "CreatorFollows");
        }
    }
}
