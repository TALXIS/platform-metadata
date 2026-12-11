using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace TALXIS.Platform.Metadata.Analyzers;

/// <summary>
/// Holds type names and documents to docs/platform/glossary.md. The glossary, the baseline and the documents to check
/// arrive as additional files (see Directory.Build.props). TXA001: a type name uses a word of "Words never used alone"
/// outside the identifiers it allows. TXA002: a line of eng/GlossaryBaseline.txt no longer matches. TXA003: a document
/// breaks "Words never used alone" or "Words not used".
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GlossaryAnalyzer : DiagnosticAnalyzer
{
    private const string GlossaryFileName = "glossary.md";
    private const string BaselineFileName = "GlossaryBaseline.txt";
    private const string CheckMetadata = "build_metadata.AdditionalFiles.GlossaryCheck";
    private const string RepositoryProperty = "build_property.GlossaryRepository";

    public static readonly DiagnosticDescriptor TypeName = new(
        "TXA001", "A type name breaks the glossary",
        "'{0}' uses '{1}' outside the identifiers docs/platform/glossary.md allows for it: {2}. Name the type after the term in the glossary's column \"In code\".",
        "Naming", DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor StaleBaseline = new(
        "TXA002", "A line of the glossary baseline no longer matches",
        "'{0}' is in eng/GlossaryBaseline.txt, but no type breaks the glossary that way any more. Remove the line.",
        "Naming", DiagnosticSeverity.Error, isEnabledByDefault: true, customTags: WellKnownDiagnosticTags.CompilationEnd);

    public static readonly DiagnosticDescriptor DocumentTerm = new(
        "TXA003", "A document breaks the glossary",
        "{0} (docs/platform/glossary.md)",
        "Terms", DiagnosticSeverity.Error, isEnabledByDefault: true, customTags: WellKnownDiagnosticTags.CompilationEnd);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(TypeName, StaleBaseline, DocumentTerm);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var files = start.Options.AdditionalFiles;
            var glossaryFile = files.FirstOrDefault(f => Path.GetFileName(f.Path) == GlossaryFileName);
            var glossaryText = glossaryFile?.GetText(start.CancellationToken)?.ToString();
            if (glossaryText is null) return;
            var glossary = Glossary.Parse(glossaryText);

            var assembly = start.Compilation.AssemblyName ?? "";
            var baseline = new HashSet<string>(
                files.Where(f => Path.GetFileName(f.Path) == BaselineFileName)
                    .SelectMany(f => f.GetText(start.CancellationToken)?.Lines.Select(l => l.ToString().Trim()) ?? Enumerable.Empty<string>())
                    .Where(l => l.StartsWith(assembly + ": ", StringComparison.Ordinal))
                    .Select(l => l.Substring(assembly.Length + 2)),
                StringComparer.Ordinal);
            var matched = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);

            start.RegisterSymbolAction(symbolContext =>
            {
                var type = (INamedTypeSymbol)symbolContext.Symbol;
                var location = type.Locations.FirstOrDefault(l => l.IsInSource);
                if (location is null) return;
                foreach (var word in glossary.CheckTypeName(type.Name))
                {
                    var key = $"{FullName(type)}: {word}";
                    if (baseline.Contains(key))
                    {
                        matched[key] = true;
                        continue;
                    }
                    var allowed = glossary.Alone.First(r => r.CodeWord == word).Identifiers;
                    symbolContext.ReportDiagnostic(Diagnostic.Create(TypeName, location, type.Name, word, string.Join(", ", allowed)));
                }
            }, SymbolKind.NamedType);

            start.RegisterCompilationEndAction(end =>
            {
                foreach (var key in baseline.Where(k => !matched.ContainsKey(k)).OrderBy(k => k, StringComparer.Ordinal))
                    end.ReportDiagnostic(Diagnostic.Create(StaleBaseline, Location.None, $"{assembly}: {key}"));

                var repository = end.Options.AnalyzerConfigOptionsProvider.GlobalOptions
                    .TryGetValue(RepositoryProperty, out var name) ? name.Trim().ToLowerInvariant() : "";
                foreach (var file in files)
                {
                    if (Path.GetFileName(file.Path) == GlossaryFileName) continue;
                    var options = end.Options.AnalyzerConfigOptionsProvider.GetOptions(file);
                    if (!options.TryGetValue(CheckMetadata, out var check) || !string.Equals(check, "true", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var text = file.GetText(end.CancellationToken);
                    if (text is null) continue;
                    CheckDocument(end, glossary, file.Path, text, repository);
                }
            });
        });
    }

    private static void CheckDocument(CompilationAnalysisContext context, Glossary glossary, string path, SourceText text, string repository)
    {
        var fenced = false;
        foreach (var line in text.Lines)
        {
            var content = line.ToString();
            if (content.StartsWith("```", StringComparison.Ordinal))
            {
                fenced = !fenced;
                continue;
            }
            if (fenced) continue;
            foreach (var (column, length, message) in glossary.CheckLine(Glossary.Prose(content), repository))
            {
                var span = new TextSpan(line.Start + column, length);
                var location = Location.Create(path, span, text.Lines.GetLinePositionSpan(span));
                context.ReportDiagnostic(Diagnostic.Create(DocumentTerm, location, message));
            }
        }
    }

    /// <summary>Namespace and type names as in reflection's FullName, without generic arity: Ns.Outer+Inner.</summary>
    private static string FullName(INamedTypeSymbol type)
    {
        var names = new Stack<string>();
        for (var t = type; t is not null; t = t.ContainingType) names.Push(t.Name);
        var ns = type.ContainingNamespace is { IsGlobalNamespace: false } n ? n.ToDisplayString() + "." : "";
        return ns + string.Join("+", names);
    }
}
