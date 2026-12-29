using MadnessKitchen.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MadnessKitchen.Web.Data;

public sealed class RecipeRecord
{
    public Guid Id { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public Guid? PublishedRevisionId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class RevisionRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RecipeId { get; set; }
    public int Number { get; set; }
    public bool Frozen { get; set; }
    public string ContentJson { get; set; } = new RecipeContent().ToJson();
    public string[] ReviewedLocales { get; set; } = [];
    public string[] PublishedLocales { get; set; } = [];
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class SlugRecord
{
    public string Locale { get; set; } = "";
    public string Slug { get; set; } = "";
    public Guid RecipeId { get; set; }
}

public sealed class PublicationRecord
{
    public long Id { get; set; }
    public Guid RecipeId { get; set; }
    public Guid? RevisionId { get; set; }
    public string Action { get; set; } = "";
    public string AdministratorId { get; set; } = "";
    public Guid ReviewedVersion { get; set; }
    public DateTimeOffset At { get; set; } = DateTimeOffset.UtcNow;
    public string[] Locales { get; set; } = [];
}

public sealed class KitchenDb(DbContextOptions<KitchenDb> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<RecipeRecord> Recipes => Set<RecipeRecord>();
    public DbSet<RevisionRecord> Revisions => Set<RevisionRecord>();
    public DbSet<SlugRecord> Slugs => Set<SlugRecord>();
    public DbSet<PublicationRecord> Publications => Set<PublicationRecord>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<RecipeRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasOne<RevisionRecord>().WithMany().HasForeignKey(x => new { x.PublishedRevisionId, x.Id })
                .HasPrincipalKey(x => new { x.Id, x.RecipeId }).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<RevisionRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasAlternateKey(x => new { x.Id, x.RecipeId });
            e.HasOne<RecipeRecord>().WithMany().HasForeignKey(x => x.RecipeId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.RecipeId, x.Number }).IsUnique();
            e.HasIndex(x => x.RecipeId).IsUnique().HasFilter("NOT \"Frozen\"");
            e.Property(x => x.ContentJson).HasColumnType("jsonb");
            e.ToTable(t => t.HasCheckConstraint("CK_Revision_Number", "\"Number\" > 0"));
        });
        b.Entity<SlugRecord>(e =>
        {
            e.HasKey(x => new { x.Locale, x.Slug });
            e.Property(x => x.Locale).HasMaxLength(5);
            e.Property(x => x.Slug).HasMaxLength(100);
            e.HasOne<RecipeRecord>().WithMany().HasForeignKey(x => x.RecipeId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Slug_Locale", "\"Locale\" IN ('en', 'fr-CA')"));
        });
        b.Entity<PublicationRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.RecipeId, x.At });
            e.HasOne<RecipeRecord>().WithMany().HasForeignKey(x => x.RecipeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<RevisionRecord>().WithMany().HasForeignKey(x => x.RevisionId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
