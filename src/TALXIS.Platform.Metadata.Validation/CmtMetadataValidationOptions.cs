namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Options for <see cref="CmtMetadataValidator"/>.
/// </summary>
public sealed class CmtMetadataValidationOptions
{
    /// <summary>
    /// Severity for what the metadata may simply not cover: a table it does not contain, and a column or many-to-many relationship of a table
    /// it holds only in part (without its primary id column, as a solution holds a table another solution owns). Lower it to
    /// <see cref="DiagnosticSeverity.Warning"/> when the metadata comes from solutions rather than the whole target environment.
    /// </summary>
    public DiagnosticSeverity IncompleteMetadataSeverity { get; set; } = DiagnosticSeverity.Error;
}
