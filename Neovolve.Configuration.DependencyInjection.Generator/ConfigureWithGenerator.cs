namespace Neovolve.Configuration.DependencyInjection.Generator;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
///     The <see cref="ConfigureWithGenerator" /> class is a Roslyn incremental source generator that emits the strongly
///     typed configuration property accessors for each <c>ConfigureWith&lt;T&gt;</c> root type so the library can update
///     hot-reloaded configuration without runtime reflection.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ConfigureWithGenerator : IIncrementalGenerator
{
    private const string ConfigureWithMethodName = "ConfigureWith";

    private const string LibraryAssemblyName = "Neovolve.Configuration.DependencyInjection";

    private const string GenerateAccessorsAttributeName =
        "Neovolve.Configuration.DependencyInjection.Generator.GenerateConfigAccessorsAttribute";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Each ConfigureWith<T> call site is resolved and its configuration type graph is walked into an
        // equatable model in the transform. Because the model is value-equatable, the source output only
        // re-runs when the shape of a configuration type actually changes, not on every keystroke.
        var perInvocation = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => IsCandidateInvocation(node),
                static (syntaxContext, token) => Transform(syntaxContext, token))
            .Where(static root => string.IsNullOrEmpty(root.RootTypeFullyQualifiedName) == false);

        // [GenerateConfigAccessors] requests accessors for types that are not reachable from a ConfigureWith<T>
        // root, including closed generic types named at the assembly level.
        var perAttribute = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                GenerateAccessorsAttributeName,
                static (_, _) => true,
                static (attributeContext, token) => TransformAttribute(attributeContext, token))
            .Where(static types => types.Count > 0);

        var hasModuleInitializer = context.CompilationProvider.Select(
            static (compilation, _) => HasModuleInitializer(compilation));

        var collected = perInvocation.Collect()
            .Combine(perAttribute.Collect())
            .Combine(hasModuleInitializer);

        context.RegisterSourceOutput(collected, static (productionContext, input) =>
            Execute(productionContext, input.Left.Left, input.Left.Right, input.Right));

        // A separate diagnostic-only pipeline records each ConfigureWith call site with its containing scope so that
        // more than one root registration within the same scope can be reported. This is kept independent of the
        // emit pipeline because the emitter deduplicates roots by type and the generator sees every call site across
        // the whole compilation (where distinct roots in separate methods are legitimate).
        var callSites = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => IsCandidateInvocation(node),
                static (syntaxContext, token) => TransformCallSite(syntaxContext, token))
            .Where(static site => string.IsNullOrEmpty(site.RootTypeName) == false);

        context.RegisterSourceOutput(callSites.Collect(), static (productionContext, sites) =>
            ReportMultipleRoots(productionContext, sites));
    }

    private static void Execute(
        SourceProductionContext context,
        ImmutableArray<RootModel> roots,
        ImmutableArray<EquatableArray<ConfigTypeModel>> attributeTypes,
        bool hasModuleInitializer)
    {
        if (roots.IsDefaultOrEmpty && attributeTypes.IsDefaultOrEmpty)
        {
            return;
        }

        var distinctRoots = new Dictionary<string, RootModel>(StringComparer.Ordinal);

        foreach (var root in roots)
        {
            distinctRoots[root.RootTypeFullyQualifiedName] = root;
        }

        var extraTypes = new Dictionary<string, ConfigTypeModel>(StringComparer.Ordinal);

        foreach (var set in attributeTypes)
        {
            foreach (var configType in set)
            {
                extraTypes[configType.FullyQualifiedName] = configType;
            }
        }

        if (distinctRoots.Count == 0 && extraTypes.Count == 0)
        {
            return;
        }

        ReportNotHotReloadable(context, distinctRoots.Values);

        var source = ConfigSourceEmitter.Emit(
            distinctRoots.Values.ToImmutableArray(),
            extraTypes.Values.ToImmutableArray(),
            hasModuleInitializer);

        context.AddSource("NeovolveConfigurationBinders.g.cs", source);
    }

    private static void ReportNotHotReloadable(SourceProductionContext context, IEnumerable<RootModel> roots)
    {
        var reported = new HashSet<string>(StringComparer.Ordinal);
        var reportedProperties = new HashSet<string>(StringComparer.Ordinal);

        foreach (var root in roots)
        {
            var pathsByType = BuildConfigPathLookup(root);

            foreach (var configType in root.ConfigTypes)
            {
                if (configType.FullyQualifiedName == root.RootTypeFullyQualifiedName)
                {
                    // The root configuration type is not hot reloaded, so its mutability is irrelevant.
                    continue;
                }

                if (configType.IsReportOnly)
                {
                    // Report-only types are complex collection elements used for nested logging, not hot reloaded
                    // configuration types, so their mutability is irrelevant.
                    continue;
                }

                var typeDisplayName = StripGlobal(configType.FullyQualifiedName);

                var hasReadOnlyCollection = ReportReadOnlyCollections(context, configType, typeDisplayName, root,
                    reportedProperties);

                string reason;
                string fix;

                if (configType.IsValueType)
                {
                    reason = "is a value type";
                    fix = "convert it to a class to support hot reload";
                }
                else if (configType.Properties.Count > 0 && configType.HasWritableProperty == false)
                {
                    if (hasReadOnlyCollection)
                    {
                        // The only members are read only collections, which NCDI002 reports with a specific,
                        // actionable recommendation. Adding a setter there also satisfies NCDI001, so the generic
                        // "no writable properties" warning would be redundant and is suppressed.
                        continue;
                    }

                    reason = "has no writable properties";
                    fix = "add settable properties or convert it to a mutable class";
                }
                else
                {
                    continue;
                }

                if (reported.Add(configType.FullyQualifiedName) == false)
                {
                    continue;
                }

                var location = configType.DeclarationLocation?.ToLocation()
                    ?? root.InvocationLocation?.ToLocation()
                    ?? Location.None;

                var pathDescription = DescribeConfigPaths(root, configType.FullyQualifiedName, pathsByType);

                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.NotHotReloadable, location, typeDisplayName, reason, fix, pathDescription));
            }
        }
    }

    private static bool ReportReadOnlyCollections(SourceProductionContext context, ConfigTypeModel configType,
        string typeDisplayName, RootModel root, HashSet<string> reportedProperties)
    {
        if (configType.IsValueType)
        {
            // A value type is registered as a one-time snapshot and is never hot reloaded, so its read only collection
            // properties are not relevant to hot reload.
            return false;
        }

        var found = false;

        foreach (var property in configType.Properties)
        {
            if (property.IsReadOnlyMutableCollection == false)
            {
                continue;
            }

            found = true;

            var key = configType.FullyQualifiedName + "." + property.Name;

            if (reportedProperties.Add(key) == false)
            {
                continue;
            }

            var location = property.DeclarationLocation?.ToLocation()
                ?? configType.DeclarationLocation?.ToLocation()
                ?? root.InvocationLocation?.ToLocation()
                ?? Location.None;

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.ReadOnlyCollectionNotHotReloadable, location,
                typeDisplayName + "." + property.Name));
        }

        return found;
    }

    private static string StripGlobal(string fullyQualifiedName)
    {
        return fullyQualifiedName.StartsWith("global::", StringComparison.Ordinal)
            ? fullyQualifiedName.Substring("global::".Length)
            : fullyQualifiedName;
    }


    private static Dictionary<string, List<string>> BuildConfigPathLookup(RootModel root)
    {
        var pathsByType = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var registration in root.Registrations)
        {
            if (pathsByType.TryGetValue(registration.TypeFullyQualifiedName, out var paths) == false)
            {
                paths = new List<string>();
                pathsByType[registration.TypeFullyQualifiedName] = paths;
            }

            if (paths.Contains(registration.SectionPath) == false)
            {
                paths.Add(registration.SectionPath);
            }
        }

        return pathsByType;
    }

    private static string DescribeConfigPaths(RootModel root, string typeFullyQualifiedName,
        Dictionary<string, List<string>> pathsByType)
    {
        if (pathsByType.TryGetValue(typeFullyQualifiedName, out var paths) == false
            || paths.Count == 0)
        {
            return string.Empty;
        }

        var rootDisplay = root.RootTypeFullyQualifiedName.StartsWith("global::", StringComparison.Ordinal)
            ? root.RootTypeFullyQualifiedName.Substring("global::".Length)
            : root.RootTypeFullyQualifiedName;

        var orderedPaths = paths.ToList();

        orderedPaths.Sort(StringComparer.Ordinal);

        var quotedPaths = string.Join("', '", orderedPaths);
        var pathLabel = orderedPaths.Count == 1 ? "configuration path" : "configuration paths";

        return $". It is bound under root configuration type '{rootDisplay}' at {pathLabel} '{quotedPaths}'";
    }


    private static bool HasModuleInitializer(Compilation compilation)
    {
        var symbol = compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.ModuleInitializerAttribute");

        return symbol != null && compilation.IsSymbolAccessibleWithin(symbol, compilation.Assembly);
    }

    private static bool IsCandidateInvocation(SyntaxNode node)
    {
        return node is InvocationExpressionSyntax
        {
            Expression: MemberAccessExpressionSyntax
            {
                Name: SimpleNameSyntax { Identifier.ValueText: ConfigureWithMethodName }
            }
        };
    }

    private static RootModel Transform(GeneratorSyntaxContext context, CancellationToken token)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        if (context.SemanticModel.GetSymbolInfo(invocation, token).Symbol is not IMethodSymbol method)
        {
            return default;
        }

        if (method.Name != ConfigureWithMethodName
            || method.ContainingAssembly?.Name != LibraryAssemblyName
            || method.TypeArguments.Length != 1)
        {
            return default;
        }

        if (method.TypeArguments[0] is not INamedTypeSymbol rootType
            || rootType.TypeKind != TypeKind.Class)
        {
            return default;
        }

        var invocationLocation = LocationInfo.CreateFrom(invocation.GetLocation());

        return ConfigGraphWalker.WalkRoot(rootType, context.SemanticModel.Compilation, invocationLocation, token);
    }

    private static ConfigureWithCallSite TransformCallSite(GeneratorSyntaxContext context, CancellationToken token)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        if (context.SemanticModel.GetSymbolInfo(invocation, token).Symbol is not IMethodSymbol method)
        {
            return default;
        }

        if (method.Name != ConfigureWithMethodName
            || method.ContainingAssembly?.Name != LibraryAssemblyName
            || method.TypeArguments.Length != 1)
        {
            return default;
        }

        if (method.TypeArguments[0] is not INamedTypeSymbol rootType
            || rootType.TypeKind != TypeKind.Class)
        {
            return default;
        }

        var location = LocationInfo.CreateFrom(invocation.GetLocation());

        if (location == null)
        {
            return default;
        }

        return new ConfigureWithCallSite(ResolveScopeKey(invocation), rootType.ToDisplayString(), location.Value);
    }

    private static string ResolveScopeKey(InvocationExpressionSyntax invocation)
    {
        // Group call sites by the nearest enclosing method (or type, or file for top-level statements) so a single
        // ConfigureWith call in each of several methods is not treated as multiple roots, while two calls in the same
        // bootstrap scope are.
        SyntaxNode? scope = invocation.FirstAncestorOrSelf<BaseMethodDeclarationSyntax>();

        scope ??= invocation.FirstAncestorOrSelf<TypeDeclarationSyntax>();

        if (scope != null)
        {
            var span = scope.GetLocation().GetLineSpan();

            return span.Path + "|" + span.StartLinePosition;
        }

        return invocation.SyntaxTree.FilePath;
    }

    private static void ReportMultipleRoots(SourceProductionContext context,
        ImmutableArray<ConfigureWithCallSite> sites)
    {
        if (sites.IsDefaultOrEmpty)
        {
            return;
        }

        var byScope = new Dictionary<string, List<ConfigureWithCallSite>>(StringComparer.Ordinal);

        foreach (var site in sites)
        {
            if (byScope.TryGetValue(site.ScopeKey, out var scoped) == false)
            {
                scoped = new List<ConfigureWithCallSite>();
                byScope[site.ScopeKey] = scoped;
            }

            scoped.Add(site);
        }

        foreach (var scoped in byScope.Values)
        {
            if (scoped.Count < 2)
            {
                continue;
            }

            foreach (var site in scoped)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.MultipleRoots, site.Location.ToLocation(), StripGlobal(site.RootTypeName)));
            }
        }
    }

    private static EquatableArray<ConfigTypeModel> TransformAttribute(GeneratorAttributeSyntaxContext context,
        CancellationToken token)
    {
        var compilation = context.SemanticModel.Compilation;
        var collected = new Dictionary<string, ConfigTypeModel>(StringComparer.Ordinal);

        var explicitTypes = new List<INamedTypeSymbol>();

        foreach (var attribute in context.Attributes)
        {
            explicitTypes.AddRange(ExtractTypes(attribute));
        }

        if (explicitTypes.Count == 0 && context.TargetSymbol is INamedTypeSymbol targetType)
        {
            // Applied to a class with no explicit types: generate accessors for that class and its graph.
            explicitTypes.Add(targetType);
        }

        foreach (var type in explicitTypes)
        {
            foreach (var model in ConfigGraphWalker.WalkAccessors(type, compilation, token))
            {
                collected[model.FullyQualifiedName] = model;
            }
        }

        return new EquatableArray<ConfigTypeModel>(collected.Values.ToImmutableArray());
    }

    private static IEnumerable<INamedTypeSymbol> ExtractTypes(AttributeData attribute)
    {
        foreach (var argument in attribute.ConstructorArguments)
        {
            if (argument.Kind == TypedConstantKind.Array)
            {
                foreach (var element in argument.Values)
                {
                    if (element.Value is INamedTypeSymbol named)
                    {
                        yield return named;
                    }
                }
            }
            else if (argument.Value is INamedTypeSymbol single)
            {
                yield return single;
            }
        }
    }
}
