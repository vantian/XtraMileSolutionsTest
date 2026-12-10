using System.Reflection;
using WeatherExplorer.Api.Domain.Entities;

namespace WeatherExplorer.UnitTests.Architecture;

/// <summary>
/// Enforces the Onion/Clean dependency rule (assessment §1). Layers are folders in a single project, so the compiler
/// cannot stop e.g. Domain from referencing EF Core; reflection inspects every type signature in a layer's namespace
/// and fails with the offending dependency when it points to a namespace outside the layer's allow-list.
/// </summary>
public sealed class LayerDependencyTests
{
    private const string Root = "WeatherExplorer.Api";

    private const BindingFlags AllMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Layer namespace and the namespace prefixes it may depend on (System.* is always allowed).</summary>
    public static TheoryData<string, string[]> Layers => new()
    {
        // Domain: zero framework dependencies.
        { $"{Root}.Domain", [$"{Root}.Domain"] },

        // Application: Domain plus the CQRS/validation libraries and DI abstractions; never Infrastructure,
        // Presentation, EF Core or ASP.NET Core.
        {
            $"{Root}.Application",
            [$"{Root}.Application", $"{Root}.Domain", "Mediator", "FluentValidation", "Microsoft.Extensions.DependencyInjection"]
        },

        // Infrastructure: implements Application interfaces with EF Core, SQLite, HttpClient and resilience;
        // must never reach up into Presentation or ASP.NET Core.
        {
            $"{Root}.Infrastructure",
            [
                $"{Root}.Infrastructure", $"{Root}.Application", $"{Root}.Domain",
                "Microsoft.EntityFrameworkCore", "Microsoft.Data.Sqlite", "Microsoft.Extensions", "Polly",
            ]
        },

        // Presentation endpoints: thin HTTP adapters over Application requests/DTOs via Mediator. They must not reach
        // Infrastructure (only the composition extensions do) or Domain entities.
        {
            $"{Root}.Presentation.Endpoints",
            [$"{Root}.Presentation", $"{Root}.Application", "Mediator", "Microsoft.AspNetCore", "Microsoft.Extensions"]
        },
    };

    /// <summary>
    /// Query composition stays inside Infrastructure: no type in another layer may mention <see cref="IQueryable"/>,
    /// <c>DbContext</c> or <c>DbSet</c> in its signatures (System.* is otherwise allowed, so this needs its own check).
    /// </summary>
    [Fact]
    public void OnlyInfrastructure_UsesQueryablesOrDbContext()
    {
        // Arrange
        var outsideInfrastructure = typeof(WeatherNote).Assembly.GetTypes()
            .Where(t => t.Namespace?.StartsWith(Root, StringComparison.Ordinal) == true
                && t.Namespace?.StartsWith($"{Root}.Infrastructure", StringComparison.Ordinal) != true);

        // Act
        var violations = outsideInfrastructure
            .SelectMany(t => ReferencedTypes(t).Select(dependency => (Owner: t, Dependency: dependency)))
            .Where(pair => IsPersistenceLeak(pair.Dependency))
            .Select(pair => $"{pair.Owner.FullName} -> {pair.Dependency}")
            .Distinct()
            .ToList();

        // Assert
        Assert.Empty(violations);
    }

    /// <summary>True for IQueryable/IQueryable&lt;T&gt; and EF Core context/set types, including inside generic arguments.</summary>
    private static bool IsPersistenceLeak(Type type)
    {
        if (type.HasElementType)
        {
            return IsPersistenceLeak(type.GetElementType()!);
        }

        if (type.IsGenericType && type.GetGenericArguments().Any(IsPersistenceLeak))
        {
            return true;
        }

        var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        return definition == typeof(IQueryable)
            || definition == typeof(IQueryable<>)
            || definition.Namespace?.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) == true;
    }

    /// <summary>Every type in the layer references only allowed namespaces.</summary>
    /// <param name="layerNamespace">Namespace prefix identifying the layer.</param>
    /// <param name="allowedPrefixes">Allowed dependency namespace prefixes.</param>
    [Theory]
    [MemberData(nameof(Layers))]
    public void LayerTypes_ReferenceOnlyAllowedNamespaces(string layerNamespace, string[] allowedPrefixes)
    {
        // Arrange
        var layerTypes = typeof(WeatherNote).Assembly.GetTypes()
            .Where(t => t.Namespace?.StartsWith(layerNamespace, StringComparison.Ordinal) == true)
            .ToList();

        // Act
        var violations = layerTypes
            .SelectMany(t => ReferencedTypes(t).Select(dependency => (Owner: t, Dependency: dependency)))
            .Where(pair => !IsAllowed(pair.Dependency, allowedPrefixes))
            .Select(pair => $"{pair.Owner.FullName} -> {pair.Dependency.FullName}")
            .Distinct()
            .ToList();

        // Assert
        Assert.NotEmpty(layerTypes); // guards against the namespace filter silently matching nothing
        Assert.Empty(violations);
    }

    /// <summary>Collects base types, interfaces, field, property, method and constructor signature types.</summary>
    private static IEnumerable<Type> ReferencedTypes(Type type)
    {
        if (type.BaseType is not null)
        {
            yield return type.BaseType;
        }

        foreach (var contract in type.GetInterfaces())
        {
            yield return contract;
        }

        foreach (var field in type.GetFields(AllMembers))
        {
            yield return field.FieldType;
        }

        foreach (var property in type.GetProperties(AllMembers))
        {
            yield return property.PropertyType;
        }

        foreach (var method in type.GetMethods(AllMembers))
        {
            yield return method.ReturnType;
            foreach (var parameter in method.GetParameters())
            {
                yield return parameter.ParameterType;
            }
        }

        foreach (var constructor in type.GetConstructors(AllMembers))
        {
            foreach (var parameter in constructor.GetParameters())
            {
                yield return parameter.ParameterType;
            }
        }
    }

    /// <summary>Unwraps arrays, by-ref and generic arguments, then checks the namespace against the allow-list.</summary>
    private static bool IsAllowed(Type type, string[] allowedPrefixes)
    {
        if (type.HasElementType)
        {
            return IsAllowed(type.GetElementType()!, allowedPrefixes);
        }

        if (type.IsGenericParameter)
        {
            return true;
        }

        if (type.IsGenericType && !type.GetGenericArguments().All(arg => IsAllowed(arg, allowedPrefixes)))
        {
            return false;
        }

        var ns = type.Namespace ?? string.Empty;
        return ns == "System"
            || ns.StartsWith("System.", StringComparison.Ordinal)
            || allowedPrefixes.Any(prefix => ns == prefix || ns.StartsWith(prefix + ".", StringComparison.Ordinal));
    }
}
