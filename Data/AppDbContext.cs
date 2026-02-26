using DigContMngtAndSubsPtfrmApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DigContMngtAndSubsPtfrmApi
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // Core entities
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Subscription> Subscriptions { get; set; } = null!;
        public DbSet<Podcast> Podcasts { get; set; } = null!;
        public DbSet<Video> Videos { get; set; } = null!;
        public DbSet<Article> Articles { get; set; } = null!;

        // Engagement entities (content)
        public DbSet<Like> Likes { get; set; } = null!;
        public DbSet<Comment> Comments { get; set; } = null!;
        public DbSet<ContentEngagementCounter> ContentEngagementCounters { get; set; } = null!;

        // Creator follow module
        public DbSet<CreatorFollow> CreatorFollows { get; set; } = null!;
        public DbSet<CreatorEngagementCounter> CreatorEngagementCounters { get; set; } = null!;

        // Growth analytics (event stream)
        public DbSet<ContentEngagementEvent> ContentEngagementEvents { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // -------------------------
            // Subscription (billing) config
            // -------------------------
            modelBuilder.Entity<Subscription>()
                .Property(s => s.Amount)
                .HasPrecision(18, 2);

            // Users.CurrentSubscriptionId -> Subscriptions (nullable FK)
            modelBuilder.Entity<User>()
                .HasOne(u => u.CurrentSubscription)
                .WithMany()
                .HasForeignKey(u => u.CurrentSubscriptionId)
                .OnDelete(DeleteBehavior.NoAction);

            // ---------------------------------------
            // Engagement models: enum & index config
            // ---------------------------------------
            var contentKindConverter = new EnumToStringConverter<ContentKind>();

            modelBuilder.Entity<Like>(b =>
            {
                b.Property(x => x.ContentType)
                 .HasConversion(contentKindConverter)
                 .HasMaxLength(20);

                // Prefer UTC on SQL Server
                b.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                b.HasIndex(x => new { x.ContentType, x.ContentId, x.UserId }).IsUnique();
            });

            modelBuilder.Entity<Comment>(b =>
            {
                b.Property(x => x.ContentType)
                 .HasConversion(contentKindConverter)
                 .HasMaxLength(20);

                b.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
                b.Property(x => x.Body).HasMaxLength(4000);

                // Lookups by content & time
                b.HasIndex(x => new { x.ContentType, x.ContentId, x.CreatedAt });

                // Additional moderation query support
                b.HasIndex(x => new { x.IsReviewed, x.CreatedAt });
            });

            modelBuilder.Entity<ContentEngagementCounter>(b =>
            {
                b.Property(x => x.ContentType)
                 .HasConversion(contentKindConverter)
                 .HasMaxLength(20);

                b.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

                b.HasIndex(x => new { x.ContentType, x.ContentId }).IsUnique();

                // NOTE: Keeping SubscribersCount mapped so per-content subscriptions are available
            });

            // CreatorFollow
            modelBuilder.Entity<CreatorFollow>(b =>
            {
                b.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
                b.HasIndex(x => new { x.CreatorUserId, x.FollowerUserId }).IsUnique();
            });

            // CreatorEngagementCounter
            modelBuilder.Entity<CreatorEngagementCounter>(b =>
            {
                b.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
                b.HasIndex(x => x.CreatorUserId).IsUnique();
            });

            // -------------------------
            // Content Engagement Events
            // -------------------------
            modelBuilder.Entity<ContentEngagementEvent>(b =>
            {
                var eventTypeConverter = new EnumToStringConverter<EngagementEventType>();

                b.Property(x => x.ContentType)
                 .HasConversion(contentKindConverter)
                 .HasMaxLength(20);

                b.Property(x => x.EventType)
                 .HasConversion(eventTypeConverter)
                 .HasMaxLength(20);

                b.Property(x => x.OccurredAt).HasDefaultValueSql("GETUTCDATE()");

                b.HasIndex(x => new { x.ContentType, x.ContentId, x.OccurredAt });
                b.HasIndex(x => new { x.ActorUserId, x.OccurredAt });

                // Optional: enable if you plan to enforce idempotency
                // b.HasIndex(x => x.IdempotencyKey);
            });
        }
    }
}