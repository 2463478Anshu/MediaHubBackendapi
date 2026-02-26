using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigContMngtAndSubsPtfrmApi.Migrations
{
    /// <inheritdoc />
    public partial class Initial_Admin_Dashboard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // --- Add moderation columns to Comments (if missing) ---
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Comments', 'IsReviewed') IS NULL
BEGIN
    ALTER TABLE [dbo].[Comments] ADD [IsReviewed] bit NOT NULL CONSTRAINT [DF_Comments_IsReviewed] DEFAULT(0);
END
");

            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Comments', 'ReviewedByUserId') IS NULL
BEGIN
    ALTER TABLE [dbo].[Comments] ADD [ReviewedByUserId] uniqueidentifier NULL;
END
");

            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Comments', 'ReviewedAt') IS NULL
BEGIN
    ALTER TABLE [dbo].[Comments] ADD [ReviewedAt] datetime2 NULL;
END
");

            // --- Add SubscribersCount to ContentEngagementCounters (if missing) ---
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.ContentEngagementCounters', 'SubscribersCount') IS NULL
BEGIN
    ALTER TABLE [dbo].[ContentEngagementCounters]
        ADD [SubscribersCount] bigint NOT NULL CONSTRAINT [DF_CEC_SubscribersCount] DEFAULT(0);
END
");

            // --- Create ContentEngagementEvents table (if missing) ---
            migrationBuilder.Sql(@"
IF OBJECT_ID('dbo.ContentEngagementEvents', 'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ContentEngagementEvents](
        [Id] uniqueidentifier NOT NULL,
        [ContentType] nvarchar(20) NOT NULL,
        [ContentId] uniqueidentifier NOT NULL,
        [ActorUserId] uniqueidentifier NULL,
        [EventType] nvarchar(20) NOT NULL,
        [OccurredAt] datetime2 NOT NULL CONSTRAINT [DF_CEE_OccurredAt] DEFAULT (GETUTCDATE()),
        [IdempotencyKey] nvarchar(100) NULL,
        CONSTRAINT [PK_ContentEngagementEvents] PRIMARY KEY ([Id])
    );
END
");

            // --- Index on Comments(IsReviewed, CreatedAt) (if missing) ---
            migrationBuilder.Sql(@"
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_Comments_IsReviewed_CreatedAt'
      AND object_id = OBJECT_ID('dbo.Comments')
)
BEGIN
    CREATE INDEX [IX_Comments_IsReviewed_CreatedAt] ON [dbo].[Comments] ([IsReviewed], [CreatedAt]);
END
");

            // --- Indexes on ContentEngagementEvents (if missing) ---
            migrationBuilder.Sql(@"
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_ContentEngagementEvents_ActorUserId_OccurredAt'
      AND object_id = OBJECT_ID('dbo.ContentEngagementEvents')
)
BEGIN
    CREATE INDEX [IX_ContentEngagementEvents_ActorUserId_OccurredAt]
        ON [dbo].[ContentEngagementEvents] ([ActorUserId], [OccurredAt]);
END
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_ContentEngagementEvents_ContentType_ContentId_OccurredAt'
      AND object_id = OBJECT_ID('dbo.ContentEngagementEvents')
)
BEGIN
    CREATE INDEX [IX_ContentEngagementEvents_ContentType_ContentId_OccurredAt]
        ON [dbo].[ContentEngagementEvents] ([ContentType], [ContentId], [OccurredAt]);
END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop indexes if they exist
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_Comments_IsReviewed_CreatedAt'
      AND object_id = OBJECT_ID('dbo.Comments')
)
BEGIN
    DROP INDEX [IX_Comments_IsReviewed_CreatedAt] ON [dbo].[Comments];
END
");

            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM sys.objects
    WHERE object_id = OBJECT_ID('dbo.ContentEngagementEvents') AND type = 'U'
)
BEGIN
    DROP TABLE [dbo].[ContentEngagementEvents];
END
");

            // Drop columns if they exist
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Comments', 'ReviewedAt') IS NOT NULL
BEGIN
    ALTER TABLE [dbo].[Comments] DROP COLUMN [ReviewedAt];
END
");

            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Comments', 'ReviewedByUserId') IS NOT NULL
BEGIN
    ALTER TABLE [dbo].[Comments] DROP COLUMN [ReviewedByUserId];
END
");

            // Drop default constraint first if exists, then the column
            migrationBuilder.Sql(@"
DECLARE @dfName nvarchar(128);
SELECT @dfName = df.name
FROM sys.default_constraints df
JOIN sys.columns c ON c.default_object_id = df.object_id
JOIN sys.tables t ON t.object_id = df.parent_object_id
WHERE t.name = 'Comments' AND c.name = 'IsReviewed';

IF @dfName IS NOT NULL
    EXEC('ALTER TABLE [dbo].[Comments] DROP CONSTRAINT [' + @dfName + ']');

IF COL_LENGTH('dbo.Comments', 'IsReviewed') IS NOT NULL
    ALTER TABLE [dbo].[Comments] DROP COLUMN [IsReviewed];
");

            migrationBuilder.Sql(@"
DECLARE @dfName2 nvarchar(128);
SELECT @dfName2 = df.name
FROM sys.default_constraints df
JOIN sys.columns c ON c.default_object_id = df.object_id
JOIN sys.tables t ON t.object_id = df.parent_object_id
WHERE t.name = 'ContentEngagementCounters' AND c.name = 'SubscribersCount';

IF @dfName2 IS NOT NULL
    EXEC('ALTER TABLE [dbo].[ContentEngagementCounters] DROP CONSTRAINT [' + @dfName2 + ']');

IF COL_LENGTH('dbo.ContentEngagementCounters', 'SubscribersCount') IS NOT NULL
    ALTER TABLE [dbo].[ContentEngagementCounters] DROP COLUMN [SubscribersCount];
");
        }
    }
}