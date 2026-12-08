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
            foreach (var entity in workspace.Entities)
                foreach (var attribute in entity.Attributes)
                    columns.Add($"{entity.LogicalName}|{attribute.LogicalName}");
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
/// Counts of each component type loaded from the workspace.
/// </summary>
public sealed class ComponentSummary
{
    /// <summary>
    /// Gets the number of solution manifests loaded into the workspace.
    /// </summary>
    public int Solutions { get; }

    /// <summary>
    /// Gets the number of solution/component membership rows loaded into the workspace.
    /// </summary>
    public int SolutionComponentMemberships { get; }

    /// <summary>
    /// Gets the number of source-owned component snapshots loaded into the workspace.
    /// </summary>
    public int ComponentSourceSnapshots { get; }

    /// <summary>
    /// Gets the number of entities loaded into the workspace.
    /// </summary>
    public int Entities { get; }

    /// <summary>
    /// Gets the total number of attributes across all entities.
    /// </summary>
    public int Attributes { get; }

    /// <summary>
    /// Gets the number of forms.
    /// </summary>
    public int Forms { get; }

    /// <summary>
    /// Gets the number of views.
    /// </summary>
    public int Views { get; }

    /// <summary>
    /// Gets the number of global option sets.
    /// </summary>
    public int GlobalOptionSets { get; }

    /// <summary>
    /// Gets the number of relationships.
    /// </summary>
    public int Relationships { get; }

    /// <summary>
    /// Gets the number of plugin assemblies.
    /// </summary>
    public int PluginAssemblies { get; }

    /// <summary>
    /// Gets the number of SDK message processing steps.
    /// </summary>
    public int SdkMessageProcessingSteps { get; }

    /// <summary>
    /// Gets the number of security roles.
    /// </summary>
    public int SecurityRoles { get; }

    /// <summary>
    /// Gets the number of app modules.
    /// </summary>
    public int AppModules { get; }

    /// <summary>
    /// Gets the number of site maps.
    /// </summary>
    public int SiteMaps { get; }

    /// <summary>
    /// Gets the number of web resources.
    /// </summary>
    public int WebResources { get; }

    /// <summary>
    /// Gets the number of workflows.
    /// </summary>
    public int Workflows { get; }

    /// <summary>
    /// Gets the number of parsed flow definitions.
    /// </summary>
    public int FlowDefinitions { get; }

    /// <summary>
    /// Gets the number of generic components.
    /// </summary>
    public int GenericComponents { get; }

    /// <summary>
    /// Gets the total number of top-level loaded component records.
    /// </summary>
    public int Total => Entities + Forms + Views + GlobalOptionSets + Relationships +
                         PluginAssemblies + SdkMessageProcessingSteps + SecurityRoles +
                         AppModules + SiteMaps + WebResources + Workflows + FlowDefinitions + GenericComponents;

    /// <summary>
    /// Creates a component summary from a loaded workspace.
    /// </summary>
    /// <param name="workspace">Workspace to summarize.</param>
    public ComponentSummary(Workspace workspace)
    {
        Entities = workspace.Entities.Count;
        Solutions = workspace.Solutions.Count;
        SolutionComponentMemberships = workspace.SolutionComponentMemberships.Count;
        ComponentSourceSnapshots = workspace.ComponentSourceSnapshots.Count;
        Attributes = workspace.Entities.Sum(e => e.Attributes.Count);
        Forms = workspace.Forms.Count;
        Views = workspace.Views.Count;
        GlobalOptionSets = workspace.GlobalOptionSets.Count;
        Relationships = workspace.Relationships.Count;
        PluginAssemblies = workspace.PluginAssemblies.Count;
        SdkMessageProcessingSteps = workspace.SdkMessageProcessingSteps.Count;
        SecurityRoles = workspace.SecurityRoles.Count;
        AppModules = workspace.AppModules.Count;
        SiteMaps = workspace.SiteMaps.Count;
        WebResources = workspace.WebResources.Count;
        Workflows = workspace.Workflows.Count;
        FlowDefinitions = workspace.FlowDefinitions.Count;
        GenericComponents = workspace.GenericComponents.Count;
    }

    /// <summary>
    /// Returns a concise human-readable summary suitable for logs or CLI output.
    /// </summary>
    public override string ToString()
    {
        var parts = new List<string>();
        if (Solutions > 0) parts.Add($"{Solutions} solutions");
        if (SolutionComponentMemberships > 0) parts.Add($"{SolutionComponentMemberships} solution component memberships");
        if (ComponentSourceSnapshots > 0) parts.Add($"{ComponentSourceSnapshots} component source snapshots");
        if (Entities > 0) parts.Add($"{Entities} entities ({Attributes} attributes)");
        if (Forms > 0) parts.Add($"{Forms} forms");
        if (Views > 0) parts.Add($"{Views} views");
        if (GlobalOptionSets > 0) parts.Add($"{GlobalOptionSets} option sets");
        if (Relationships > 0) parts.Add($"{Relationships} relationships");
        if (PluginAssemblies > 0) parts.Add($"{PluginAssemblies} plugin assemblies");
        if (SdkMessageProcessingSteps > 0) parts.Add($"{SdkMessageProcessingSteps} steps");
        if (SecurityRoles > 0) parts.Add($"{SecurityRoles} roles");
        if (AppModules > 0) parts.Add($"{AppModules} app modules");
        if (SiteMaps > 0) parts.Add($"{SiteMaps} sitemaps");
        if (WebResources > 0) parts.Add($"{WebResources} web resources");
        if (Workflows > 0) parts.Add($"{Workflows} workflows");
        if (FlowDefinitions > 0) parts.Add($"{FlowDefinitions} flow definitions");
        if (GenericComponents > 0) parts.Add($"{GenericComponents} generic");
        return string.Join(", ", parts);
    }
}
