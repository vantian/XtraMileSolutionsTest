namespace XtrailePraticalTest.Domain.Entities;

public sealed class Country {
    public const int ThreeCodeLength = 3;
    public const int MaxNameLength = 100;

    public Guid Id { get; private set; }
    public string ThreeCode { get; private set; }
    public string Name { get; private set; }

    private Country(string threeCode, string name) {
        Id = Guid.Empty;
        ThreeCode = threeCode;
        Name = name;
    }

    public static Country Create(string threeCode, string name) {
        ArgumentException.ThrowIfNullOrWhiteSpace(threeCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new Country(threeCode, name);
    }
}
