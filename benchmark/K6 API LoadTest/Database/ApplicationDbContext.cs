using K6_API_LoadTest.Entities;
using Microsoft.EntityFrameworkCore;

namespace K6_API_LoadTest.Database;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(builder =>
        {
            builder.ToTable("users");

            builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
            builder.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();

            builder.HasIndex(x => x.Email).IsUnique();
        });
    }
}
