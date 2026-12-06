using System.Reflection;
using NetArchTest.Rules;

namespace WorkOS.Core.Tests.Architecture;

/// <summary>
/// The code is grouped by feature (Tasks, Notes, ...), each with the same layer folders.
/// Folders don't enforce anything, so these tests do: they fail the build when a layer reaches where it shouldn't,
/// in any feature. Red here stops the line: fix the dependency, or change the rule on purpose with a comment.
/// </summary>
public class LayerRules
{
    private static readonly Assembly Core = typeof(Entity).Assembly;

    private static readonly string[] Features = Core.GetTypes()
        .Select(t => t.Namespace)
        .Where(ns => ns is not null && ns.StartsWith("WorkOS.Core.", StringComparison.Ordinal))
        .Select(ns => ns!.Split('.')[2])
        .Distinct()
        .ToArray();

    /// <summary>Every namespace for one layer across all features, e.g. WorkOS.Core.Notes.Dal, WorkOS.Core.Tasks.Dal, ...</summary>
    private static string[] Layer(string layer) => Features.Select(f => $"WorkOS.Core.{f}.{layer}").ToArray();

    private static readonly string[] Storage = ["SQLite", "SQLitePCL"];
    private static readonly string[] Http = ["System.Net.Http"];
    private static readonly string[] Mvvm = ["CommunityToolkit"];

    [Fact]
    public void Every_type_lives_in_a_known_layer_folder()
    {
        string[] layers = ["Entities", "Dto", "Interfaces", "Logic", "Dal", "ViewModels"];
        var strays = Core.GetTypes()
            .Where(t => t.Namespace?.StartsWith("WorkOS.Core.", StringComparison.Ordinal) == true
                        && !t.Name.StartsWith('<')                  // compiler-generated
                        && t.Namespace.Split('.') is var parts
                        && (parts.Length < 4 || !layers.Contains(parts[3])))
            .Select(t => t.FullName)
            .ToList();
        strays.Should().BeEmpty("every type belongs in <Feature>/<Layer>/");
    }

    [Fact]
    public void Entities_depend_on_nothing_but_entities() =>
        Check(InLayer("Entities").ShouldNot().HaveDependencyOnAny(
            [.. Layer("Dto"), .. Layer("Interfaces"), .. Layer("Logic"), .. Layer("Dal"), .. Layer("ViewModels"),
             .. Storage, .. Http, .. Mvvm, "System.Text.Json"]));

    [Fact]
    public void Dtos_only_use_entities() =>
        Check(InLayer("Dto").ShouldNot().HaveDependencyOnAny(
            [.. Layer("Interfaces"), .. Layer("Logic"), .. Layer("Dal"), .. Layer("ViewModels"), .. Storage, .. Http, .. Mvvm]));

    [Fact]
    public void Interfaces_never_name_implementations() =>
        Check(InLayer("Interfaces").ShouldNot().HaveDependencyOnAny(
            [.. Layer("Logic"), .. Layer("Dal"), .. Layer("ViewModels"), .. Storage, .. Http, .. Mvvm]));

    [Fact]
    public void Logic_never_touches_storage_http_or_screens() =>
        Check(InLayer("Logic").ShouldNot().HaveDependencyOnAny(
            [.. Layer("Dal"), .. Layer("ViewModels"), .. Storage, .. Http, .. Mvvm]));

    [Fact]
    public void Dal_never_reaches_up_to_logic_or_screens() =>
        Check(InLayer("Dal").ShouldNot().HaveDependencyOnAny([.. Layer("Logic"), .. Layer("ViewModels"), .. Mvvm]));

    [Fact]
    public void ViewModels_use_logic_not_storage() =>
        Check(InLayer("ViewModels").ShouldNot().HaveDependencyOnAny(
            [.. Layer("Dal"), .. Storage, .. Http,
             "WorkOS.Core.Sync.Dto", "WorkOS.Core.Auth.Dto"]));
    // AI suggestion DTOs (Inbox.Dto) are allowed: the Inbox shows and edits them

    [Fact]
    public void ViewModels_never_use_repositories_or_the_api_directly()
    {
        var forbidden = Core.GetTypes()
            .Where(t => t.IsInterface && t.Namespace?.EndsWith(".Interfaces", StringComparison.Ordinal) == true
                        && (t.Name.EndsWith("Repository", StringComparison.Ordinal) || t.Name.EndsWith("Repository`1", StringComparison.Ordinal)
                            || t.Name is "ISyncStore" or "IApiGateway" or "ITokenStore"))
            .Select(t => t.FullName!)
            .ToArray();
        forbidden.Should().NotBeEmpty();
        Check(InLayer("ViewModels").ShouldNot().HaveDependencyOnAny(forbidden));
    }

    [Fact]
    public void Nothing_in_core_references_maui() =>
        Check(Types.InAssembly(Core).ShouldNot().HaveDependencyOn("Microsoft.Maui"));

    private static PredicateList InLayer(string layer)
    {
        var namespaces = Layer(layer);
        return Types.InAssembly(Core).That().ResideInNamespaceMatching(
            "^(" + string.Join("|", namespaces.Select(System.Text.RegularExpressions.Regex.Escape)) + ")$");
    }

    private static void Check(ConditionList rule)
    {
        var result = rule.GetResult();
        result.IsSuccessful.Should().BeTrue(
            "these types break the layer rules: " + string.Join(", ", result.FailingTypeNames ?? []));
    }
}
