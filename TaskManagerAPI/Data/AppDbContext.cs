using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Department> Departments => Set<Department>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // User
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Role).HasDefaultValue("Employee");
        });

        // TaskItem - soft delete filter
        modelBuilder.Entity<TaskItem>(e =>
        {
            e.HasQueryFilter(t => !t.IsDeleted);
            e.Property(t => t.Status).HasConversion<string>();
        });

        // Seed admin user (password: Admin@123)
        modelBuilder.Entity<Department>().HasData(
            new Department { Id = 1, Name = "Engineering", CreatedAt = DateTime.UtcNow },
            new Department { Id = 2, Name = "HR", CreatedAt = DateTime.UtcNow }
        );

        modelBuilder.Entity<User>().HasData(new User
        {
            Id = 1,
            Name = "Admin User",
            Email = "admin@taskmanager.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            Role = "Admin",
            DepartmentId = 1,
            CreatedAt = DateTime.UtcNow
        });
    }
}
