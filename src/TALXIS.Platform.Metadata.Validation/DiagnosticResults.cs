namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Turns core <see cref="Diagnostic"/>s into <see cref="ValidationResult"/>s for the validation report.
/// </summary>
internal static class DiagnosticResults
{
    /// <summary>
    /// Reports a flow definition problem in the <see cref="ValidationStage.Flow"/> stage. The message starts with
    /// <c>Flow FLOWnnn:</c> and the result keeps <see cref="ValidationDiagnostics.Unclassified"/> as its code, as flow
    /// results always have.
    /// </summary>
    internal static ValidationResult FromFlowDiagnostic(Diagnostic diagnostic) =>
        new(ToValidationSeverity(diagnostic.Severity),
            $"Flow {diagnostic.Code}: {diagnostic.Message}",
            diagnostic.Location?.FilePath,
            diagnostic.Location?.Line,
            diagnostic.Location?.Column) { Stage = ValidationStage.Flow };

    /// <summary>
    /// Maps by meaning, not by number, so the two enums need not stay in step. A severity added later reports as a
    /// warning.
    /// </summary>
    internal static ValidationSeverity ToValidationSeverity(DiagnosticSeverity severity) =>
        severity == DiagnosticSeverity.Error ? ValidationSeverity.Error : ValidationSeverity.Warning;
}
