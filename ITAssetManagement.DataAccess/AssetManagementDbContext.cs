using ITAssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.DataAccess
{
    public class AssetManagementDbContext : IdentityDbContext<IdentityUser>
    {
        public AssetManagementDbContext(
            DbContextOptions<AssetManagementDbContext> options)
            : base(options)
        {
        }

        public DbSet<AssetType> AssetTypes => Set<AssetType>();
        public DbSet<Asset> Assets => Set<Asset>();
        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<Assignment> Assignments => Set<Assignment>();
        public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
        public DbSet<AssetStatusHistory> AssetStatusHistory => Set<AssetStatusHistory>();
        public DbSet<Tag> Tags => Set<Tag>();
        public DbSet<AssetTagLink> AssetTagLinks => Set<AssetTagLink>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Required for Identity: it configures the Identity tables
            base.OnModelCreating(modelBuilder);

            var asset = modelBuilder.Entity<Asset>();
            asset.HasIndex(a => a.AssetTag).IsUnique();
            asset.HasIndex(a => a.SerialNumber).IsUnique();
            asset.Property(a => a.PurchaseCost).HasPrecision(18, 2);

            // Optimistic concurrency: SQL Server updates this value on every change
            asset.Property(a => a.RowVersion).IsRowVersion();

            modelBuilder.Entity<Employee>()
                .HasIndex(e => e.Email)
                .IsUnique();

            // Only one open assignment per asset at any time
            modelBuilder.Entity<Assignment>()
                .HasIndex(a => a.AssetId)
                .IsUnique()
                .HasFilter("[ReturnedAt] IS NULL");

            // Only one open maintenance record per asset at any time
            modelBuilder.Entity<MaintenanceRecord>()
                .HasIndex(m => m.AssetId)
                .IsUnique()
                .HasFilter("[CompletedAt] IS NULL");

            // Tag names must be unique
            modelBuilder.Entity<Tag>()
                .HasIndex(t => t.Name)
                .IsUnique();

            // Many-to-many Asset <-> Tag through AssetTagLink (composite key)
            modelBuilder.Entity<AssetTagLink>()
                .HasKey(l => new { l.AssetId, l.TagId });

            modelBuilder.Entity<AssetTagLink>()
                .HasOne(l => l.Asset)
                .WithMany(a => a.AssetTagLinks)
                .HasForeignKey(l => l.AssetId);

            modelBuilder.Entity<AssetTagLink>()
                .HasOne(l => l.Tag)
                .WithMany(t => t.AssetTagLinks)
                .HasForeignKey(l => l.TagId);

            // Keep history: never cascade-delete assets, assignments, maintenance or status history
            modelBuilder.Entity<Asset>()
                .HasOne(a => a.AssetType)
                .WithMany()
                .HasForeignKey(a => a.AssetTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Employee)
                .WithMany()
                .HasForeignKey(a => a.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Asset)
                .WithMany()
                .HasForeignKey(a => a.AssetId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MaintenanceRecord>()
                .HasOne(m => m.Asset)
                .WithMany()
                .HasForeignKey(m => m.AssetId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetStatusHistory>()
                .HasOne(h => h.Asset)
                .WithMany()
                .HasForeignKey(h => h.AssetId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}