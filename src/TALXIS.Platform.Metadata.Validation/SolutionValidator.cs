using TALXIS.Platform.Metadata.Serialization.Xml;
using TALXIS.Platform.Metadata.Components;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Validates a single solution root with every rule that needs no cross-solution knowledge:
/// XSD and JSON schema checks, saved query FetchXML checks, duplicate GUID detection, model load, flow and solution manifest
/// rules. Relationship rules are workspace-scoped (a relationship and the entity it references
/// may ship in different solutions), so they live in <see cref="WorkspaceValidator"/>.
/// <see cref="WorkspaceValidator"/> composes this validator over each solution it discovers;
/// build pipelines call it directly on one solution source folder.
/// </summary>
public sealed class SolutionValidator
{
    private readonly SchemaValidator _schemaValidator;
    private readonly JsonValidator _jsonValidator;
    private readonly SavedQueryValidator _savedQueryValidator = new();

    /// <summary>
    /// Creates a validator with freshly compiled embedded schema sets.
    /// </summary>
    public SolutionValidator() : this(new SchemaValidator(), new JsonValidator()) { }

    internal SolutionValidator(SchemaValidator schemaValidator, JsonValidator jsonValidator)
    {
        _schemaValidator = schemaValidator;
        _jsonValidator = jsonValidator;
    }

    /// <summary>
    /// Runs all single-solution checks on a solution root directory.
    /// </summary>
    /// <param name="solutionRootPath">Directory containing the unpacked solution (the folder with Other/Solution.xml).</param>
    public WorkspaceValidationReport Validate(string solutionRootPath)
    {
        var results = new List<ValidationResult>();

        if (!Directory.Exists(solutionRootPath))
        {
            results.Add(new ValidationResult(ValidationSeverity.Error,
                $"Directory not found: {solutionRootPath}", null, null, null));
            return WorkspaceValidator.BuildReport(results, null);
        }

        if (!File.Exists(Path.Combine(solutionRootPath, "Other", "Solution.xml")))
        {
            results.Add(new ValidationResult(ValidationSeverity.Warning,
                $"No Other/Solution.xml found under '{solutionRootPath}'. If this directory holds multiple solutions, validate it with {nameof(WorkspaceValidator)} instead.",
                null, null, null) { Code = ValidationDiagnostics.SolutionManifestFileAbsent });
        }

        CollectFileFindings(solutionRootPath, results);

        var workspace = TryLoad(solutionRootPath, results);
        if (workspace != null)
            CollectModelFindingsSafe(workspace, results, solutionRootPath);

        return WorkspaceValidator.BuildReport(results, workspace);
    }

    /// <summary>
    /// Runs all single-solution checks against an already-loaded solution workspace.
    /// </summary>
    public WorkspaceValidationReport Validate(Workspace solution, string solutionRootPath)
    {
        if (solution == null) throw new ArgumentNullException(nameof(solution));

        var results = new List<ValidationResult>();
        if (Directory.Exists(solutionRootPath))
            CollectFileFindings(solutionRootPath, results);

        CollectModelFindingsSafe(solution, results, solutionRootPath);
        return WorkspaceValidator.BuildReport(results, solution);
    }

    /// <summary>
    /// Model checks with the same safety net the load has: a crashing rule becomes a finding,
    /// not an exception escaping to the consumer.
    /// </summary>
    internal void CollectModelFindingsSafe(Workspace workspace, List<ValidationResult> results, string solutionRootPath)
    {
        try
        {
            CollectModelFindings(workspace, results);
        }
        catch (Exception ex)
        {
            results.Add(new ValidationResult(
                ValidationSeverity.Error,
                $"Failed to load workspace into model: {ex.Message}",
                solutionRootPath, null, null) { Stage = ValidationStage.ModelLoad });
        }
    }

    /// <summary>
    /// File-level checks for one solution root: XSD schemas, saved query FetchXML, JSON schemas, duplicate GUIDs.
    /// </summary>
    internal void CollectFileFindings(string solutionRootPath, List<ValidationResult> results)
    {
        CollectFileContentFindings(solutionRootPath, results);
        results.AddRange(WithStage(new GuidValidator().ValidateDirectory(solutionRootPath), ValidationStage.DuplicateGuid));
    }

    /// <summary>
    /// XSD, saved query FetchXML and JSON checks of one solution root. Solution component data files are skipped by the XSD check.
    /// </summary>
    internal void CollectFileContentFindings(string solutionRootPath, List<ValidationResult> results) =>
        CollectFileContentFindings(solutionRootPath, results, includeFile: null, isSolutionRoot: true);

    /// <summary>
    /// XSD, saved query FetchXML and JSON checks of the files under <paramref name="directory"/> that belong to no solution and match
    /// <paramref name="includeFile"/>. Outside a solution no layout marks a file as solution component data.
    /// </summary>
    internal void CollectFileContentFindingsOutsideSolutions(string directory, List<ValidationResult> results, Func<string, bool> includeFile) =>
        CollectFileContentFindings(directory, results, includeFile, isSolutionRoot: false);

    private void CollectFileContentFindings(string directory, List<ValidationResult> results, Func<string, bool>? includeFile, bool isSolutionRoot)
    {
        // A web resource's payload is the resource's own content, not solution XML: neither check applies.
        ValidateFiles(directory, "*.xml",
            file => WorkspaceFiles.IsWebResourcePayload(file)
                ? Array.Empty<ValidationResult>()
                : WithStage(_schemaValidator.ValidateFile(file, isSolutionRoot ? root => WorkspaceFiles.IsComponentDataFile(directory, file, root) : null), ValidationStage.Schema)
                    .Concat(WithStage(_savedQueryValidator.ValidateFile(file), ValidationStage.Query))
                    .ToList(),
            ValidationStage.Schema, results, includeFile);

        ValidateFiles(directory, "*.json", file => WithStage(_jsonValidator.ValidateFile(file), ValidationStage.Json).ToList(), ValidationStage.Json, results, includeFile);
    }

    /// <summary>
    /// Model-level checks for one loaded solution: load errors, flow diagnostics,
    /// solution manifest rules.
    /// </summary>
    private void CollectModelFindings(Workspace workspace, List<ValidationResult> results)
    {
        foreach (var loadError in workspace.LoadErrors)
        {
            results.Add(new ValidationResult(
                ValidationSeverity.Error,
                $"Load error: {loadError.Message}",
                loadError.FilePath,
                loadError.Line,
                loadError.Column) { Stage = ValidationStage.ModelLoad });
        }

        foreach (var diagnostic in workspace.FlowDefinitions.SelectMany(f => f.Diagnostics))
            results.Add(ToValidationResult(diagnostic));

        results.AddRange(new SolutionManifestValidator().Validate(workspace));
    }

    internal static Workspace? TryLoad(string solutionRootPath, List<ValidationResult> results)
    {
        try
        {
            return new XmlWorkspaceReader().Load(solutionRootPath);
        }
        catch (Exception ex)
        {
            results.Add(new ValidationResult(
                ValidationSeverity.Error,
                $"Failed to load workspace into model: {ex.Message}",
                solutionRootPath, null, null) { Stage = ValidationStage.ModelLoad });
            return null;
        }
    }

    /// <summary>
    /// Runs <paramref name="validate"/>, which sets the stage of its findings, on each matching file. A file that cannot be
    /// read is reported in <paramref name="readStage"/>, the stage of the first check that reads it.
    /// </summary>
    private static void ValidateFiles(
        string directory,
        string pattern,
        Func<string, IReadOnlyList<ValidationResult>> validate,
        ValidationStage readStage,
        List<ValidationResult> results,
        Func<string, bool>? includeFile)
    {
        foreach (var file in WorkspaceFiles.Enumerate(directory, pattern))
        {
            if (includeFile != null && !includeFile(file)) continue;

            try
            {
                results.AddRange(validate(file));
            }
            catch (IOException ex)
            {
                results.Add(new ValidationResult(ValidationSeverity.Warning,
                    $"Cannot read file: {ex.Message}", file, null, null) { Stage = readStage });
            }
            catch (UnauthorizedAccessException ex)
            {
                results.Add(new ValidationResult(ValidationSeverity.Warning,
                    $"Access denied: {ex.Message}", file, null, null) { Stage = readStage });
            }
        }
    }

    internal static IEnumerable<ValidationResult> WithStage(IEnumerable<ValidationResult> results, ValidationStage stage) => results.Select(r => r with { Stage = stage });

    /// <summary>
    /// Reports a flow problem in the <see cref="ValidationStage.Flow"/> stage with a <c>Flow FLOWnnn: </c> message prefix.
    /// The result keeps <see cref="ValidationDiagnostics.Unclassified"/> as its code, as flow results always have.
    /// </summary>
    internal static ValidationResult ToValidationResult(FlowDiagnostic flowDiagnostic)
    {
        var diagnostic = flowDiagnostic.Diagnostic;
        return new ValidationResult(
            DiagnosticFindings.ToValidationSeverity(diagnostic.Severity),
            $"Flow {diagnostic.Code}: {diagnostic.Message}",
            diagnostic.Location?.FilePath,
            diagnostic.Location?.Line,
            diagnostic.Location?.Column) { Stage = ValidationStage.Flow };
    }
}
