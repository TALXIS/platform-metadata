using TALXIS.Platform.Metadata.Serialization.Xml;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Validates a single solution root with every rule that needs no cross-solution knowledge: the file checks (XSD and
/// JSON schemas, saved query FetchXML, CMT packages, duplicate GUIDs), the problems found while loading the model, and
/// the solution manifest rules. Relationship rules are workspace-scoped (a relationship and the entity it references may
/// ship in different solutions), so they live in <see cref="WorkspaceValidator"/>. Build pipelines call this directly on
/// one solution source folder.
/// </summary>
public sealed class SolutionValidator
{
    private readonly SourceFileChecks _files = new();

    /// <summary>
    /// Validates the solution in <paramref name="solutionRootPath"/>.
    /// </summary>
    /// <param name="solutionRootPath">Root of the unpacked solution (contains Other/Solution.xml).</param>
    /// <returns>The findings, and the loaded model when it could be loaded.</returns>
    public WorkspaceValidationReport Validate(string solutionRootPath)
    {
        var results = new List<Diagnostic>();

        if (!Directory.Exists(solutionRootPath))
        {
            results.Add(Diagnostic.Error(ReadDiagnosticCodes.PathNotFound, $"Directory not found: {solutionRootPath}", new SourceLocation(solutionRootPath)));
            return new WorkspaceValidationReport(results, null);
        }

        if (!File.Exists(Path.Combine(solutionRootPath, "Other", "Solution.xml")))
        {
            results.Add(Diagnostic.Warning(ValidationDiagnostics.SolutionManifestFileAbsent,
                $"No Other/Solution.xml found under '{solutionRootPath}'. If this directory holds multiple solutions, validate it with {nameof(WorkspaceValidator)} instead.",
                new SourceLocation(solutionRootPath)));
        }

        _files.Run(solutionRootPath, new[] { solutionRootPath }, results);

        var workspace = ModelChecks.TryLoad(solutionRootPath, results);
        if (workspace != null)
            ModelChecks.Run(workspace, solutionRootPath, results);

        return new WorkspaceValidationReport(results, workspace);
    }
}

/// <summary>Loading one solution into the model, and the rules that check one loaded solution.</summary>
internal static class ModelChecks
{
    /// <summary>Loads the solution, reporting a failure instead of throwing.</summary>
    public static Workspace? TryLoad(string solutionRootPath, List<Diagnostic> results)
    {
        try
        {
            return new XmlWorkspaceReader().Load(solutionRootPath);
        }
        catch (Exception ex)
        {
            results.Add(Failed(ex, solutionRootPath));
            return null;
        }
    }

    /// <summary>
    /// Reports the problems found while loading, other than those about whole files, which the file checks report, and
    /// runs the solution manifest rules.
    /// </summary>
    public static void Run(Workspace workspace, string solutionRootPath, List<Diagnostic> results)
    {
        results.AddRange(workspace.Diagnostics.Where(d => !SourceFileChecks.IsReportedByFileChecks(d)));

        try
        {
            results.AddRange(new SolutionManifestValidator().Validate(workspace));
        }
        catch (Exception ex)
        {
            results.Add(Failed(ex, solutionRootPath));
        }
    }

    /// <summary>A rule or the reader failed unexpectedly; the findings it would have made are missing.</summary>
    public static Diagnostic Failed(Exception ex, string path) =>
        Diagnostic.Error(ValidationDiagnostics.ModelCheckFailed, $"Failed to load or check the model: {ex.Message}", new SourceLocation(path));
}
