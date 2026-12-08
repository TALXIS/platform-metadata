namespace TALXIS.Platform.Metadata.Validation;

/// <summary>Turns core <see cref="Diagnostic"/>s and <see cref="SourceLocation"/>s into <see cref="ValidationResult"/>s.</summary>
internal static class DiagnosticFindings
{
    /// <summary>
    /// A finding that keeps the diagnostic's code, message and location. The caller that runs the check sets the stage.
    /// </summary>
    public static ValidationResult ToResult(Diagnostic diagnostic) =>
        At(ToValidationSeverity(diagnostic.Severity), diagnostic.Message, diagnostic.Location) with { Code = diagnostic.Code };

    /// <summary>
    /// A finding located at <paramref name="location"/>. An empty file path, which a position in text read outside a file
    /// has, becomes null.
    /// </summary>
    public static ValidationResult At(ValidationSeverity severity, string message, SourceLocation? location) =>
        new(severity, message, string.IsNullOrEmpty(location?.FilePath) ? null : location!.FilePath, location?.Line, location?.Column);

    /// <summary>Maps by meaning, not by number. A severity added later reports as a warning.</summary>
    public static ValidationSeverity ToValidationSeverity(DiagnosticSeverity severity) =>
        severity == DiagnosticSeverity.Error ? ValidationSeverity.Error : ValidationSeverity.Warning;
}
