using Microsoft.EntityFrameworkCore;
using XtrailePraticalTest.Domain.Entities;

namespace XtrailePraticalTest.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options) {

    public DbSet<Country> Countries => Set<Country>();

    public DbSet<City> Cities => Set<City>();

    public DbSet<WeatherNote> WeatherNotes => Set<WeatherNote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.Entity<Country>(country => {
            country.HasKey(c => c.Id);
            country.Property(c => c.ThreeCode).HasMaxLength(Country.ThreeCodeLength).IsRequired();
            country.Property(c => c.Name).HasMaxLength(Country.MaxNameLength).IsRequired();
            country.HasIndex(c => c.ThreeCode).IsUnique();
        });

        modelBuilder.Entity<City>(city => {
            city.HasKey(c => c.Id);
            city.Property(c => c.Name).HasMaxLength(City.MaxNameLength).IsRequired();
            city.HasOne<Country>()
                .WithMany()
                .HasForeignKey(c => c.CountryId)
                .OnDelete(DeleteBehavior.Cascade);
            city.HasIndex(c => new { c.CountryId, c.Name }).IsUnique();
        });

        modelBuilder.Entity<WeatherNote>(weatherNote => {
            weatherNote.HasKey(n => n.Id);
            weatherNote.Property(n => n.Note).HasMaxLength(WeatherNote.MaxNoteLength).IsRequired();
            weatherNote.Property(n => n.CreatedAtUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            weatherNote.HasOne<City>()
                .WithMany()
                .HasForeignKey(n => n.CityId)
                .OnDelete(DeleteBehavior.Cascade);
            weatherNote.HasIndex(n => new { n.CityId, n.CreatedAtUtc });
        });
    }
}
