using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WeatherExplorer.Api.Domain.Entities;
using WeatherExplorer.Api.Domain.ValueObjects;

namespace WeatherExplorer.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// Relational mapping for <see cref="WeatherNote"/>.
/// SQLite ignores declared column lengths, so length and format rules are also enforced with CHECK constraints —
/// the database rejects invalid rows even if a code path bypassed the Domain factory.
/// </summary>
public sealed class WeatherNoteConfiguration : IEntityTypeConfiguration<WeatherNote>
{
    /// <summary>Configures table, columns, constraints and indexes.</summary>
    /// <param name="builder">Entity builder.</param>
    public void Configure(EntityTypeBuilder<WeatherNote> builder)
    {
        builder.ToTable("WeatherNotes", table =>
        {
            table.HasCheckConstraint("CK_WeatherNotes_CountryCode", "length(\"CountryCode\") = 2 AND \"CountryCode\" GLOB '[A-Z][A-Z]'");
            table.HasCheckConstraint("CK_WeatherNotes_CityName", $"length(trim(\"CityName\")) BETWEEN 1 AND {WeatherNote.MaxCityNameLength}");
            table.HasCheckConstraint("CK_WeatherNotes_Note", $"length(trim(\"Note\")) BETWEEN 1 AND {WeatherNote.MaxNoteLength}");
        });

        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever(); // GUID v7 assigned by the Domain factory

        builder.Property(n => n.CountryCode).IsRequired().HasMaxLength(CountryCode.Length).IsFixedLength();

        // NOCASE makes "bogor" and "Bogor" match in location filters without lower-casing in queries.
        builder.Property(n => n.CityName).IsRequired().HasMaxLength(WeatherNote.MaxCityNameLength).UseCollation("NOCASE");

        builder.Property(n => n.Note).IsRequired().HasMaxLength(WeatherNote.MaxNoteLength);

        // SQLite has no timestamp type and returns DateTimeKind.Unspecified; the converter restores the UTC kind on read.
        builder.Property(n => n.CreatedAtUtc)
            .IsRequired()
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        // Supports the notes list: filter by location, newest first.
        builder.HasIndex(n => new { n.CountryCode, n.CityName, n.CreatedAtUtc });
    }
}
