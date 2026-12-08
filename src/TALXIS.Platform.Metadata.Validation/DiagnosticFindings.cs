namespace TALXIS.Platform.Metadata.Validation;

/// <summary>Turns core <see cref="Diagnostic"/>s into <see cref="ValidationResult"/>s.</summary>
internal static class DiagnosticFindings
{
    /// <summary>
    /// A finding in <paramref name="stage"/> that keeps the diagnostic's code, message and location. An empty file path,
    /// which a diagnostic of text read outside a file has, becomes null.
    /// </summary>
    public static ValidationResult ToResult(Diagnostic diagnostic, ValidationStage stage)
    {
        var location = diagnostic.Location;
        return new ValidationResult(
            ToValidationSeverity(diagnostic.Severity),
            diagnostic.Message,
            string.IsNullOrEmpty(location?.FilePath) ? null : location!.FilePath,
            location?.Line,
            location?.Column) { Code = diagnostic.Code, Stage = stage };
    }

    /// <summary>Maps by meaning, not by number. A severity added later reports as a warning.</summary>
    public static ValidationSeverity ToValidationSeverity(DiagnosticSeverity severity) =>
        severity == DiagnosticSeverity.Error ? ValidationSeverity.Error : ValidationSeverity.Warning;
}
