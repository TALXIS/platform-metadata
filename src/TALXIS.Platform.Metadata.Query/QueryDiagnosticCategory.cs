namespace TALXIS.Platform.Metadata.Query;

/// <summary>What kind of problem a <see cref="QueryDiagnostic"/> describes. Values are only ever added, never renumbered.</summary>
public enum QueryDiagnosticCategory
{
    /// <summary>The query is not valid in its language, for example FetchXML that is not well-formed XML.</summary>
    Invalid = 0,

    /// <summary>The query may be valid, but this library does not handle it, for example input over the size or nesting limit.</summary>
    Unsupported = 1,
}
