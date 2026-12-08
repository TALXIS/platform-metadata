using TALXIS.Platform.Metadata.DataMigration;
using TALXIS.Platform.Metadata.Serialization.Xml;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Unified validation entry point for a whole workspace. Discovers every solution root, runs the file checks once over
/// the whole tree, checks each solution's model, then adds the checks that only make sense across solutions:
/// cross-solution duplicate GUIDs, relationships whose columns another solution defines, and the combined model.
/// </summary>
public sealed class WorkspaceValidator
{
    private readonly SourceFileChecks _files = new();

    /// <summary>
    /// Runs all validation checks on a solution workspace directory.
    /// </summary>
    /// <param name="workspacePath">Path to the unpacked SolutionPackager workspace.</param>
    /// <returns>A validation report containing all findings and the loaded workspace when loading succeeded.</returns>
    public WorkspaceValidationReport ValidateDirectory(string workspacePath)
    {
        var results = new List<Diagnostic>();

        if (!Directory.Exists(workspacePath))
        {
            results.Add(Diagnostic.Error(ReadDiagnosticCodes.PathNotFound, $"Directory not found: {workspacePath}", new SourceLocation(workspacePath)));
            return new WorkspaceValidationReport(results, null);
        }

        var solutionRoots = DiscoverSolutionRoots(workspacePath);
        if (solutionRoots.Count == 0)
            solutionRoots = new[] { workspacePath };

        _files.Run(workspacePath, solutionRoots, results);

        var loaded = solutionRoots.Select(root => (Root: root, Workspace: ModelChecks.TryLoad(root, results))).ToList();
        foreach (var (root, solution) in loaded)
        {
            if (solution != null)
                ModelChecks.Run(solution, root, results);
        }

        CollectRelationshipFindings(loaded, results);

        var workspace = Combine(workspacePath, loaded, results);
        return new WorkspaceValidationReport(results, workspace);
    }

    private static void CollectRelationshipFindings(List<(string Root, Workspace? Workspace)> loaded, List<Diagnostic> results)
    {
        var workspaceColumns = BuildWorkspaceColumnSet(loaded.Select(l => l.Workspace).OfType<Workspace>());

        foreach (var (root, solution) in loaded)
        {
            if (solution == null) continue;

            try
            {
                results.AddRange(new RelationshipValidator().Validate(solution, workspaceColumns));
            }
            catch (Exception ex)
            {
                results.Add(ModelChecks.Failed(ex, root));
            }
        }
    }

    private static Workspace? Combine(string workspacePath, List<(string Root, Workspace? Workspace)> loaded, List<Diagnostic> results)
    {
        if (loaded.Any(l => l.Workspace == null)) return null;
        if (loaded.Count == 1) return loaded[0].Workspace;

        try
        {
            return XmlWorkspaceReader.Combine(loaded.Select((l, index) => (new SolutionWorkspaceSource(l.Root, index), l.Workspace!)));
        }
        catch (Exception ex)
        {
            results.Add(ModelChecks.Failed(ex, workspacePath));
            return null;
        }
    }

    private static HashSet<string> BuildWorkspaceColumnSet(IEnumerable<Workspace> workspaces)
    {
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var workspace in workspaces)
            foreach (var entity in workspace.GetComponents(SolutionComponentTypes.Entity))
                foreach (var attribute in entity.Attributes)
                    columns.Add(RelationshipValidator.ColumnKey(entity.LogicalName, attribute.LogicalName));
        return columns;
    }

    private static IReadOnlyList<string> DiscoverSolutionRoots(string workspacePath)
    {
        if (File.Exists(Path.Combine(workspacePath, "Other", "Solution.xml")))
            return System.Array.Empty<string>();

        var roots = new List<string>();
        var pending = new Stack<string>();
        pending.Push(workspacePath);

        while (pending.Count > 0)
        {
            var dir = pending.Pop();
            foreach (var child in Directory.EnumerateDirectories(dir))
            {
                if (SourceFiles.IgnoredDirectories.Contains(Path.GetFileName(child)))
                    continue;

                if (File.Exists(Path.Combine(child, "Other", "Solution.xml")))
                    roots.Add(child);
                else
                    pending.Push(child);
            }
        }

        return roots;
    }
}

/// <summary>
/// Results from a full workspace validation run.
/// </summary>
public sealed class WorkspaceValidationReport
{
    /// <summary>
    /// Gets the individual validation findings.
    /// </summary>
    public IReadOnlyList<Diagnostic> Diagnostics { get; }

    /// <summary>
    /// Gets the loaded workspace when model loading succeeded; otherwise <see langword="null"/>.
    /// </summary>
    public Workspace? Workspace { get; }

    /// <summary>
    /// Gets the number of error-level findings.
    /// </summary>
    public int ErrorCount => Diagnostics.Count(r => r.Severity == DiagnosticSeverity.Error);

    /// <summary>
    /// Gets the number of warning-level findings.
    /// </summary>
    public int WarningCount => Diagnostics.Count(r => r.Severity == DiagnosticSeverity.Warning);

    /// <summary>
    /// Summary of components loaded into the model (null if loading failed).
    /// </summary>
    public ComponentSummary? LoadedComponents { get; }

    /// <summary>
    /// Creates a validation report.
    /// </summary>
    /// <param name="results">Validation results produced by the run.</param>
    /// <param name="workspace">Loaded workspace, or <see langword="null"/> when model loading failed.</param>
    public WorkspaceValidationReport(IReadOnlyList<Diagnostic> diagnostics, Workspace? workspace)
    {
        Diagnostics = diagnostics;
        Workspace = workspace;
        if (workspace != null)
        {
            LoadedComponents = new ComponentSummary(workspace);
        }
    }
}

/// <summary>
/// How many solutions and components of each type a workspace holds.
/// </summary>
public sealed class ComponentSummary
{
    private readonly Dictionary<string, int> _components = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Counts what <paramref name="workspace"/> holds.
    /// </summary>
    public ComponentSummary(Workspace workspace)
    {
        if (workspace == null) throw new ArgumentNullException(nameof(workspace));

        Solutions = workspace.Solutions.Count;
        SolutionComponentMemberships = workspace.SolutionComponentMemberships.Count;
        ComponentSourceSnapshots = workspace.ComponentSourceSnapshots.Count;
        foreach (var type in workspace.Types.All)
        {
            var count = workspace.GetComponents(type).Count;
            if (count > 0) _components.Add(type.Name, count);
        }
    }

    /// <summary>The number of solution manifests.</summary>
    public int Solutions { get; }

    /// <summary>The number of solution membership rows.</summary>
    public int SolutionComponentMemberships { get; }

    /// <summary>The number of solutions' copies of components.</summary>
    public int ComponentSourceSnapshots { get; }

    /// <summary>The number of components of each type the workspace holds any of, by type name.</summary>
    public IReadOnlyDictionary<string, int> Components => _components;

    /// <summary>The number of components of every type.</summary>
    public int Total => _components.Values.Sum();

    /// <summary>The number of components of <paramref name="type"/>.</summary>
    public int this[SolutionComponentType type] =>
        _components.TryGetValue((type ?? throw new ArgumentNullException(nameof(type))).Name, out var count) ? count : 0;

    /// <summary>A one-line summary for logs and command-line output.</summary>
    public override string ToString()
    {
        var parts = new List<string>();
        if (Solutions > 0) parts.Add($"{Solutions} solutions");
        if (SolutionComponentMemberships > 0) parts.Add($"{SolutionComponentMemberships} solution component memberships");
        if (ComponentSourceSnapshots > 0) parts.Add($"{ComponentSourceSnapshots} component source snapshots");
        parts.AddRange(_components.Select(c => $"{c.Value} {c.Key}"));
        return string.Join(", ", parts);
    }
}
