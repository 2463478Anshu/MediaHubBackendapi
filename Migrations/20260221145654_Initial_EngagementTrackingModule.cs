using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigContMngtAndSubsPtfrmApi.Migrations
{
    /// <inheritdoc />
    public partial class Initial_EngagementTrackingModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------- 1) Switch Podcasts.Id from INT IDENTITY to GUID ----------
            // Add a temporary GUID column and populate existing rows with NEWID()
            migrationBuilder.AddColumn<Guid>(
                name: "NewId",
                table: "Podcasts",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            // Drop current primary key so we can drop the old Id column
            migrationBuilder.DropPrimaryKey(
                name: "PK_Podcasts",
                table: "Podcasts");

            // Drop the old INT IDENTITY column
            migrationBuilder.DropColumn(
                name: "Id",
                table: "Podcasts");

            // Rename NewId -> Id
            migrationBuilder.RenameColumn(
                name: "NewId",
                table: "Podcasts",
                newName: "Id");

            // Recreate primary key on the new GUID Id
            migrationBuilder.AddPrimaryKey(
                name: "PK_Podcasts",
                table: "Podcasts",
                column: "Id");

            // ---------- 2) Engagement tables (use UTC defaults on SQL Server) ----------

            migrationBuilder.CreateTable(
                name: "Comments",
                columns: table => new
                {
                    CommentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ContentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Comments", x => x.CommentId);
                });

            migrationBuilder.CreateTable(
                name: "ContentEngagementCounters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ContentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LikesCount = table.Column<long>(type: "bigint", nullable: false),
                    CommentsCount = table.Column<long>(type: "bigint", nullable: false),
                    SubscribersCount = table.Column<long>(type: "bigint", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentEngagementCounters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Likes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ContentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Likes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SubscriptionEngagements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ContentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriptionEngagements", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Comments_ContentType_ContentId_CreatedAt",
                table: "Comments",
                columns: new[] { "ContentType", "ContentId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ContentEngagementCounters_ContentType_ContentId",
                table: "ContentEngagementCounters",
                columns: new[] { "ContentType", "ContentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Likes_ContentType_ContentId_UserId",
                table: "Likes",
                columns: new[] { "ContentType", "ContentId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionEngagements_ContentType_ContentId_UserId",
                table: "SubscriptionEngagements",
                columns: new[] { "ContentType", "ContentId", "UserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop engagement tables
            migrationBuilder.DropTable(name: "Comments");
            migrationBuilder.DropTable(name: "ContentEngagementCounters");
            migrationBuilder.DropTable(name: "Likes");
            migrationBuilder.DropTable(name: "SubscriptionEngagements");

            // Revert Podcasts.Id back to INT IDENTITY (dev convenience)
            migrationBuilder.DropPrimaryKey(
                name: "PK_Podcasts",
                table: "Podcasts");

            // Drop the GUID Id column
            migrationBuilder.DropColumn(
                name: "Id",
                table: "Podcasts");

            // Recreate INT IDENTITY Id
            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "Podcasts",
                type: "int",
                nullable: false,
                defaultValue: 0)
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Podcasts",
                table: "Podcasts",
                column: "Id");
        }
    }
}
