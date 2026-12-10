using System;
using System.Collections.Generic;
using System.Text;

namespace XtrailePraticalTest.Domain.Entities;

public sealed class Country {
    public Guid Id { get; private set; }
    public string ThreeCode { get; private set; }
    public string Name { get; private set; }

    private Country(string threeCode, string name) {
        Id = Guid.Empty;
        ThreeCode = string.Empty;
        Name = string.Empty;
    }

    public static Country Create(string threeCode, string name) {
        ArgumentException.ThrowIfNullOrWhiteSpace(threeCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new Country(threeCode, name);
    }
}
