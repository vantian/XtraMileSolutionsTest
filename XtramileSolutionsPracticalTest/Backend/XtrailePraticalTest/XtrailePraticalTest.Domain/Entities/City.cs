using System;
using System.Collections.Generic;
using System.Text;

namespace XtrailePraticalTest.Domain.Entities;

public sealed class City {
    public Guid Id { get; private set; }
    public Guid CountryId { get; private set; }
    public string Name { get; private set; }

    private City(Guid countryId, string name) {
        Id = Guid.Empty;
        CountryId = countryId;
        Name = name;
    }

    public static City Create(Guid countryId, string name) {
        if (countryId == Guid.Empty) {
            throw new ArgumentException("Country id is required.", nameof(countryId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new City(countryId, name);
    }
}
