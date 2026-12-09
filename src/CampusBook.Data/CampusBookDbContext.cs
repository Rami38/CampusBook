using CampusBook.Core;
using CampusBook.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace CampusBook.Data;

public class CampusBookDbContext(DbContextOptions<CampusBookDbContext> options) : DbContext(options)
{
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Building>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(10).IsRequired();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
        });

        b.Entity<Category>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(60).IsRequired();
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<Resource>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Ignore(x => x.IsActive);
            // Nothing is ever hard-deleted, so never cascade.
            e.HasOne(x => x.Category).WithMany(c => c.Resources).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Building).WithMany(c => c.Resources).HasForeignKey(x => x.BuildingId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Reservation>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Purpose).HasMaxLength(200);
            e.Ignore(x => x.IsActive);
            e.HasOne(x => x.Resource).WithMany(r => r.Reservations).HasForeignKey(x => x.ResourceId).OnDelete(DeleteBehavior.Restrict);
            // Speeds up the conflict check.
            e.HasIndex(x => new { x.ResourceId, x.Start, x.End });
            e.HasIndex(x => x.UserId);
        });

        Seed(b);
    }

    private static void Seed(ModelBuilder b)
    {
        b.Entity<Building>().HasData(
            new Building { Id = 1, Code = "A", Name = "Building A" },
            new Building { Id = 2, Code = "B", Name = "Building B" });

        b.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Study Room", Kind = ResourceKind.Room },
            new Category { Id = 2, Name = "Computer Lab", Kind = ResourceKind.Room },
            new Category { Id = 3, Name = "Meeting Room", Kind = ResourceKind.Room },
            new Category { Id = 4, Name = "Laptop", Kind = ResourceKind.Equipment },
            new Category { Id = 5, Name = "Projector", Kind = ResourceKind.Equipment },
            new Category { Id = 6, Name = "Camera", Kind = ResourceKind.Equipment },
            new Category { Id = 7, Name = "Tripod", Kind = ResourceKind.Equipment });

        // 8 rooms
        b.Entity<Resource>().HasData(
            new Resource { Id = 1, Name = "A-101", Description = "Quiet study room", Capacity = 4, CategoryId = 1, BuildingId = 1 },
            new Resource { Id = 2, Name = "A-102", Description = "Study room with whiteboard", Capacity = 6, CategoryId = 1, BuildingId = 1 },
            new Resource { Id = 3, Name = "A-201", Description = "Computer lab, 30 PCs", Capacity = 30, CategoryId = 2, BuildingId = 1 },
            new Resource { Id = 4, Name = "A-202", Description = "Meeting room with TV", Capacity = 12, CategoryId = 3, BuildingId = 1 },
            new Resource { Id = 5, Name = "B-101", Description = "Quiet study room", Capacity = 4, CategoryId = 1, BuildingId = 2 },
            new Resource { Id = 6, Name = "B-102", Description = "Group study room", Capacity = 8, CategoryId = 1, BuildingId = 2 },
            new Resource { Id = 7, Name = "B-201", Description = "Computer lab, 24 PCs", Capacity = 24, CategoryId = 2, BuildingId = 2 },
            new Resource { Id = 8, Name = "B-301", Description = "Large meeting room", Capacity = 20, CategoryId = 3, BuildingId = 2 },
            // 10 equipment items
            new Resource { Id = 9, Name = "Laptop #1", Description = "Dell Latitude", CategoryId = 4, BuildingId = 1 },
            new Resource { Id = 10, Name = "Laptop #2", Description = "Dell Latitude", CategoryId = 4, BuildingId = 1 },
            new Resource { Id = 11, Name = "Laptop #3", Description = "MacBook Air", CategoryId = 4, BuildingId = 2 },
            new Resource { Id = 12, Name = "Laptop #4", Description = "MacBook Air", CategoryId = 4, BuildingId = 2 },
            new Resource { Id = 13, Name = "Projector #1", Description = "Epson HD", CategoryId = 5, BuildingId = 1 },
            new Resource { Id = 14, Name = "Projector #2", Description = "Epson HD", CategoryId = 5, BuildingId = 2 },
            new Resource { Id = 15, Name = "Camera #1", Description = "Canon EOS", CategoryId = 6, BuildingId = 1 },
            new Resource { Id = 16, Name = "Camera #2", Description = "Sony Alpha", CategoryId = 6, BuildingId = 2 },
            new Resource { Id = 17, Name = "Tripod #1", Description = "Manfrotto", CategoryId = 7, BuildingId = 1 },
            new Resource { Id = 18, Name = "Tripod #2", Description = "Manfrotto", CategoryId = 7, BuildingId = 2 },
            new Resource { Id = 100001, Name = "Laptop #5", Description = "Dell Latitude", CategoryId = 4, BuildingId = 1 },
            new Resource { Id = 100002, Name = "Projector #3", Description = "Epson HD", CategoryId = 5, BuildingId = 2 });

        var created = new DateTime(2026, 11, 20, 12, 0, 0);
        b.Entity<Reservation>().HasData(
            // Back-to-back on A-101: both valid, used to demo/test the conflict rule.
            new Reservation { Id = 1, ResourceId = 1, UserId = SeedIds.Member1UserId, Start = new DateTime(2026, 12, 8, 9, 0, 0), End = new DateTime(2026, 12, 8, 10, 0, 0), Purpose = "Group study", CreatedAt = created },
            new Reservation { Id = 2, ResourceId = 1, UserId = SeedIds.Member2UserId, Start = new DateTime(2026, 12, 8, 10, 0, 0), End = new DateTime(2026, 12, 8, 11, 0, 0), Purpose = "Exam prep", CreatedAt = created },
            new Reservation { Id = 3, ResourceId = 9, UserId = SeedIds.Member3UserId, Start = new DateTime(2026, 12, 8, 13, 0, 0), End = new DateTime(2026, 12, 8, 15, 0, 0), Purpose = "Presentation", CreatedAt = created },
            new Reservation { Id = 4, ResourceId = 4, UserId = SeedIds.Member1UserId, Start = new DateTime(2026, 12, 9, 14, 0, 0), End = new DateTime(2026, 12, 9, 16, 0, 0), Purpose = "Team meeting", CreatedAt = created },
            // Cancelled: must NOT block the slot.
            new Reservation { Id = 5, ResourceId = 3, UserId = SeedIds.Member2UserId, Start = new DateTime(2026, 12, 9, 9, 0, 0), End = new DateTime(2026, 12, 9, 11, 0, 0), Purpose = "Lab practice", CreatedAt = created, CancelledAt = created.AddDays(1) });
    }
}
