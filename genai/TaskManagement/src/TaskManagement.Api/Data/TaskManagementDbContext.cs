using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Tasks;
using TaskManagement.Api.Users;

namespace TaskManagement.Api.Data;

public sealed class TaskManagementDbContext(DbContextOptions<TaskManagementDbContext> options)
    : DbContext(options)
{
    // Demo users only. Both hashes are PasswordHasher<User> hashes of "Passw0rd!",
    // generated once so the seed data is the same on every run.
    private const string AlicePasswordHash =
        "AQAAAAIAAYagAAAAEDIww1lpn24PVIQZubEbANld/9VxxeW7qL99jNQ56dKncuqwaUG7wv51gg0CTDVa5Q==";
    private const string BobPasswordHash =
        "AQAAAAIAAYagAAAAEEE4gsh14hjdEG3HDJRw7qys9vAeuoPNfkqu34AG1j7VszO2AVqAvn7MMq07A2druw==";

    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Email).IsRequired();
            user.HasIndex(u => u.Email).IsUnique();
            user.Property(u => u.PasswordHash).IsRequired();
            user.HasData(
                new { Id = 1, Email = "alice@example.com", PasswordHash = AlicePasswordHash },
                new { Id = 2, Email = "bob@example.com", PasswordHash = BobPasswordHash });
        });

        modelBuilder.Entity<TaskItem>(task =>
        {
            task.Property(t => t.Title).IsRequired().HasMaxLength(TaskItem.TitleMaxLength);
            task.Property(t => t.Description).HasMaxLength(TaskItem.DescriptionMaxLength);
            task.Property(t => t.Status).HasConversion<string>();
            // Soft delete: every query skips deleted tasks unless it calls IgnoreQueryFilters().
            task.HasQueryFilter(t => t.DeletedAt == null);
            task.HasOne<User>()
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .IsRequired();
        });
    }
}
