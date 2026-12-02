namespace TALXIS.Platform.Metadata.Query;

/// <summary>How serious a <see cref="QueryDiagnostic"/> is. Values are only ever added, never renumbered.</summary>
public enum QueryDiagnosticSeverity
{
    /// <summary>The query is wrong or cannot be used as written.</summary>
    Error = 0,

    /// <summary>The query works, but probably not the way its author meant.</summary>
    Warning = 1,

    /// <summary>Something worth knowing that needs no change.</summary>
    Info = 2,
}
