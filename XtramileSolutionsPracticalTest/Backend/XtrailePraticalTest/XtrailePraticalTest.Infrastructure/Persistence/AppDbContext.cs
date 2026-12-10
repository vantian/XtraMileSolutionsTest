using Microsoft.EntityFrameworkCore;
using XtrailePraticalTest.Domain.Entities;

namespace XtrailePraticalTest.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options) {

    public DbSet<Country> Countries => Set<Country>();

    public DbSet<City> Cities => Set<City>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.Entity<Country>(country => {
            country.HasKey(c => c.Id);
            country.Property(c => c.ThreeCode).HasMaxLength(3).IsRequired();
            country.Property(c => c.Name).HasMaxLength(100).IsRequired();
            country.HasIndex(c => c.ThreeCode).IsUnique();
        });

        modelBuilder.Entity<City>(city => {
            city.HasKey(c => c.Id);
            city.Property(c => c.Name).HasMaxLength(100).IsRequired();
            city.HasOne<Country>()
                .WithMany()
                .HasForeignKey(c => c.CountryId)
                .OnDelete(DeleteBehavior.Cascade);
            city.HasIndex(c => new { c.CountryId, c.Name }).IsUnique();
        });
    }
}
