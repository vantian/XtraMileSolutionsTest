using System.Reflection;
using WeatherExplorer.Api.Endpoints;
using WeatherExplorer.Application.Modules.Weather.Services;
using WeatherExplorer.Domain.Entities;
using WeatherExplorer.Infrastructure.Persistence;

namespace WeatherExplorer.UnitTests.Architecture;

/// <summary>
/// Enforces the Onion/Clean dependency rule (assessment §1). Each layer is its own project, so the compiler already
/// forbids reverse <c>ProjectReference</c>s; these tests also pin down what each assembly may use:
/// <list type="number">
/// <item>Assembly level: the referenced assemblies of each compiled layer (the IL's actual dependencies), so e.g.
/// Domain cannot gain a NuGet dependency and Infrastructure cannot start using ASP.NET Core.</item>
/// <item>Type level: every type signature in a layer's namespaces, so e.g. endpoints cannot bypass Application by
/// using Domain entities or Infrastructure types even though the Api project can see them for DI composition.</item>
/// </list>
/// </summary>
public sealed class LayerDependencyTests
{
    private const BindingFlags AllMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly Assembly DomainAssembly = typeof(WeatherNote).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(IWeatherService).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(WeatherExplorerDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(WeatherEndpoints).Assembly;

    /// <summary>Layer assembly name and the assembly-name prefixes it may reference (BCL/runtime always allowed).</summary>
    public static TheoryData<string, string[]> AssemblyRules => new()
    {
        // Domain: nothing but the base class library.
        { "WeatherExplorer.Domain", [] },

        // Application: Domain plus the CQRS/validation libraries and DI abstractions.
        { "WeatherExplorer.Application", ["WeatherExplorer.Domain", "Mediator", "FluentValidation", "Microsoft.Extensions.DependencyInjection"] },

        // Infrastructure: Application + Domain, EF Core/SQLite, HttpClient/resilience, options, caching, logging.
        // Never the Api project and never ASP.NET Core.
        {
            "WeatherExplorer.Infrastructure",
            ["WeatherExplorer.Application", "WeatherExplorer.Domain", "Microsoft.EntityFrameworkCore", "Microsoft.Data.Sqlite", "Microsoft.Extensions", "Polly"]
        },

        // Api: Application (requests/DTOs via Mediator) and Infrastructure (composition only), plus ASP.NET Core.
        {
            "WeatherExplorer.Api",
            ["WeatherExplorer.Application", "WeatherExplorer.Infrastructure", "WeatherExplorer.Domain", "Mediator", "FluentValidation", "Microsoft.AspNetCore", "Microsoft.Extensions", "Microsoft.OpenApi", "Scalar.AspNetCore"]
        },
    };

    /// <summary>Layer namespace and the namespace prefixes its type signatures may use (System.* is always allowed).</summary>
    public static TheoryData<string, string, string[]> NamespaceRules => new()
    {
        { "WeatherExplorer.Domain", "WeatherExplorer.Domain", ["WeatherExplorer.Domain"] },
        {
            "WeatherExplorer.Application", "WeatherExplorer.Application",
            ["WeatherExplorer.Application", "WeatherExplorer.Domain", "Mediator", "FluentValidation", "Microsoft.Extensions.DependencyInjection"]
        },
        {
            "WeatherExplorer.Infrastructure", "WeatherExplorer.Infrastructure",
            ["WeatherExplorer.Infrastructure", "WeatherExplorer.Application", "WeatherExplorer.Domain", "Microsoft.EntityFrameworkCore", "Microsoft.Data.Sqlite", "Microsoft.Extensions", "Polly"]
        },

        // Endpoints are thin HTTP adapters over Application requests/DTOs: no Domain entities, no Infrastructure.
        {
            "WeatherExplorer.Api", "WeatherExplorer.Api.Endpoints",
            ["WeatherExplorer.Api", "WeatherExplorer.Application", "Mediator", "Microsoft.AspNetCore", "Microsoft.Extensions"]
        },
    };

    /// <summary>The compiled assembly references only the layers and frameworks its rule allows.</summary>
    /// <param name="assemblyName">Layer assembly.</param>
    /// <param name="allowedPrefixes">Allowed referenced-assembly name prefixes.</param>
    [Theory]
    [MemberData(nameof(AssemblyRules))]
    public void LayerAssembly_ReferencesOnlyAllowedAssemblies(string assemblyName, string[] allowedPrefixes)
    {
        // Arrange
        var assembly = LayerAssemblies().Single(a => a.GetName().Name == assemblyName);

        // Act
        var violations = assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => !IsRuntimeAssembly(name) && !allowedPrefixes.Any(prefix => name == prefix || name.StartsWith(prefix + ".", StringComparison.Ordinal)))
            .ToList();

        // Assert
        Assert.Empty(violations);
    }

    /// <summary>The dependency direction between WeatherExplorer projects: inward only.</summary>
    [Fact]
    public void ProjectReferences_PointInwardOnly()
    {
        // Arrange: layer → WeatherExplorer assemblies it is allowed to reference.
        var allowed = new Dictionary<string, string[]>
        {
            ["WeatherExplorer.Domain"] = [],
            ["WeatherExplorer.Application"] = ["WeatherExplorer.Domain"],
            ["WeatherExplorer.Infrastructure"] = ["WeatherExplorer.Application", "WeatherExplorer.Domain"],
            ["WeatherExplorer.Api"] = ["WeatherExplorer.Application", "WeatherExplorer.Infrastructure", "WeatherExplorer.Domain"],
        };

        // Act
        var violations = LayerAssemblies()
            .SelectMany(a => a.GetReferencedAssemblies()
                .Where(r => r.Name?.StartsWith("WeatherExplorer.", StringComparison.Ordinal) == true)
                .Where(r => !allowed[a.GetName().Name!].Contains(r.Name))
                .Select(r => $"{a.GetName().Name} -> {r.Name}"))
            .ToList();

        // Assert
        Assert.Empty(violations);
    }

    /// <summary>Every type in the layer's namespace references only allowed namespaces in its signatures.</summary>
    /// <param name="assemblyName">Assembly that contains the layer.</param>
    /// <param name="layerNamespace">Namespace prefix identifying the checked types.</param>
    /// <param name="allowedPrefixes">Allowed dependency namespace prefixes.</param>
    [Theory]
    [MemberData(nameof(NamespaceRules))]
    public void LayerTypes_ReferenceOnlyAllowedNamespaces(string assemblyName, string layerNamespace, string[] allowedPrefixes)
    {
        // Arrange: generated code (e.g. Mediator's source-generated types in namespace "Mediator") is excluded by the
        // namespace filter; it is configuration, not layer code.
        var layerTypes = LayerAssemblies().Single(a => a.GetName().Name == assemblyName).GetTypes()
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

    /// <summary>
    /// Query composition stays inside Infrastructure: no type in another layer may mention <see cref="IQueryable"/>,
    /// <c>DbContext</c> or <c>DbSet</c> in its signatures (System.* is otherwise allowed, so this needs its own check).
    /// </summary>
    [Fact]
    public void OnlyInfrastructure_UsesQueryablesOrDbContext()
    {
        // Arrange
        var outsideInfrastructure = new[] { DomainAssembly, ApplicationAssembly, ApiAssembly }
            .SelectMany(a => a.GetTypes())
            .Where(t => t.Namespace?.StartsWith("WeatherExplorer.", StringComparison.Ordinal) == true);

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

    private static Assembly[] LayerAssemblies() => [DomainAssembly, ApplicationAssembly, InfrastructureAssembly, ApiAssembly];

    /// <summary>Base class library / runtime facades every assembly references.</summary>
    private static bool IsRuntimeAssembly(string name) =>
        name is "System" or "netstandard" or "mscorlib" || name.StartsWith("System.", StringComparison.Ordinal);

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
