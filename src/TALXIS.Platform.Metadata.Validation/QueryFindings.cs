namespace TALXIS.Platform.Metadata.Validation;

/// <summary>Turns query diagnostics (<c>TXQ</c> codes) into <see cref="ValidationResult"/>s.</summary>
internal static class QueryFindings
{
    public static ValidationResult ToResult(Diagnostic diagnostic)
    {
        var location = diagnostic.Location;
        return new ValidationResult(
            diagnostic.Severity == DiagnosticSeverity.Error ? ValidationSeverity.Error : ValidationSeverity.Warning,
            diagnostic.Message,
            string.IsNullOrEmpty(location?.FilePath) ? null : location!.FilePath,
            location?.Line,
            location?.Column) { Code = diagnostic.Code, Stage = ValidationStage.Query };
    }
}
