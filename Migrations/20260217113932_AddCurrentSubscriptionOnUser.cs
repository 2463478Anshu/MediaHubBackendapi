using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigContMngtAndSubsPtfrmApi.Migrations
{
    public partial class AddCurrentSubscriptionOnUser : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1) Add column if missing
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Users', 'CurrentSubscriptionId') IS NULL
    ALTER TABLE [dbo].[Users] ADD [CurrentSubscriptionId] uniqueidentifier NULL;
");

            // 2) Create index if missing
            migrationBuilder.Sql(@"
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes 
    WHERE name = N'IX_Users_CurrentSubscriptionId'
      AND object_id = OBJECT_ID(N'dbo.Users')
)
CREATE INDEX [IX_Users_CurrentSubscriptionId] ON [dbo].[Users] ([CurrentSubscriptionId]);
");

            // 3) Drop FK if exists (clean slate)
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_Users_Subscriptions_CurrentSubscriptionId'
      AND parent_object_id = OBJECT_ID(N'dbo.Users')
)
ALTER TABLE [dbo].[Users] DROP CONSTRAINT [FK_Users_Subscriptions_CurrentSubscriptionId];
");

            // 4) Add FK with NO ACTION to avoid multiple cascade paths
            migrationBuilder.Sql(@"
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_Users_Subscriptions_CurrentSubscriptionId'
      AND parent_object_id = OBJECT_ID(N'dbo.Users')
)
ALTER TABLE [dbo].[Users] 
ADD CONSTRAINT [FK_Users_Subscriptions_CurrentSubscriptionId]
    FOREIGN KEY ([CurrentSubscriptionId]) 
    REFERENCES [dbo].[Subscriptions] ([SubscriptionId]) 
    ON DELETE NO ACTION;
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop FK if exists
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_Users_Subscriptions_CurrentSubscriptionId'
      AND parent_object_id = OBJECT_ID(N'dbo.Users')
)
ALTER TABLE [dbo].[Users] DROP CONSTRAINT [FK_Users_Subscriptions_CurrentSubscriptionId];
");

            // Drop index if exists
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM sys.indexes 
    WHERE name = N'IX_Users_CurrentSubscriptionId'
      AND object_id = OBJECT_ID(N'dbo.Users')
)
DROP INDEX [IX_Users_CurrentSubscriptionId] ON [dbo].[Users];
");

            // Drop column if exists
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Users', 'CurrentSubscriptionId') IS NOT NULL
    ALTER TABLE [dbo].[Users] DROP COLUMN [CurrentSubscriptionId];
");
        }
    }
}