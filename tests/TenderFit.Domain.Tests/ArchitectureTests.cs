using TenderFit.Domain.Verdicts;

namespace TenderFit.Domain.Tests;

/// <summary>
/// The "engine has no I/O" rule (spec 12, Phase 3), enforced on the compiled assembly:
/// the domain may reference the base class library only, and nothing that does I/O.
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly string[] ForbiddenPrefixes =
    [
        "Microsoft.", "TenderFit.", "System.Net", "System.Data", "System.IO.FileSystem", "System.Console",
        "System.Diagnostics.Process", "Npgsql",
    ];

    [Fact]
    public void Domain_ReferencesNoFrameworkOrIoAssemblies()
    {
        var references = typeof(VerdictEngine).Assembly.GetReferencedAssemblies().Select(name => name.Name ?? string.Empty);
        foreach (var reference in references)
        {
            Assert.DoesNotContain(ForbiddenPrefixes, prefix => reference.StartsWith(prefix, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Domain_UsesNoIoTypes()
    {
        var forbiddenNamespaces = new[] { "System.IO", "System.Net", "System.Data" };
        var usedTypes = typeof(VerdictEngine).Assembly.GetTypes()
            .SelectMany(type => type.GetFields(AllMembers).Select(field => field.FieldType)
                .Concat(type.GetProperties(AllMembers).Select(property => property.PropertyType))
                .Concat(type.GetMethods(AllMembers).SelectMany(method =>
                    method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType))));

        Assert.DoesNotContain(usedTypes, type => forbiddenNamespaces.Any(ns => type.Namespace?.StartsWith(ns, StringComparison.Ordinal) == true));
    }

    private const System.Reflection.BindingFlags AllMembers =
        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
        | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static
        | System.Reflection.BindingFlags.DeclaredOnly;
}
