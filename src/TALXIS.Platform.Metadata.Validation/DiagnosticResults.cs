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
        FromDiagnostic(diagnostic, $"Flow {diagnostic.Code}: {diagnostic.Message}") with { Stage = ValidationStage.Flow };

    /// <summary>
    /// Copies the severity and location of <paramref name="diagnostic"/> into a result with <paramref name="message"/>.
    /// An empty file path, which a diagnostic uses for text that did not come from a file, becomes no file path.
    /// </summary>
    internal static ValidationResult FromDiagnostic(Diagnostic diagnostic, string message)
    {
        var location = diagnostic.Location;
        return new ValidationResult(
            ToValidationSeverity(diagnostic.Severity),
            message,
            string.IsNullOrEmpty(location?.FilePath) ? null : location!.FilePath,
            location?.Line,
            location?.Column);
    }

    /// <summary>
    /// Maps by meaning, not by number: <see cref="DiagnosticSeverity"/> and <see cref="ValidationSeverity"/> are both
    /// ordered Error, Warning today, but neither promises to stay in step. A severity added later reports as a warning.
    /// </summary>
    internal static ValidationSeverity ToValidationSeverity(DiagnosticSeverity severity) =>
        severity == DiagnosticSeverity.Error ? ValidationSeverity.Error : ValidationSeverity.Warning;
}
