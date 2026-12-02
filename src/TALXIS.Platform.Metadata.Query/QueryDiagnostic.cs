namespace TALXIS.Platform.Metadata.Query;

/// <summary>
/// One finding about a query, reported instead of throwing. Codes are stable and listed in <see cref="QueryDiagnosticCodes"/>.
/// </summary>
public sealed class QueryDiagnostic
{
    /// <summary>Creates a diagnostic.</summary>
    /// <param name="code">The stable code, such as <c>TXQ001</c>.</param>
    /// <param name="severity">How serious the finding is.</param>
    /// <param name="category">What kind of problem it is.</param>
    /// <param name="message">A sentence for people, in English.</param>
    /// <param name="location">Where in the source the problem is, when known.</param>
    public QueryDiagnostic(string code, QueryDiagnosticSeverity severity, QueryDiagnosticCategory category, string message, SourceLocation? location = null)
    {
        Code = code ?? throw new ArgumentNullException(nameof(code));
        Message = message ?? throw new ArgumentNullException(nameof(message));
        Severity = severity;
        Category = category;
        Location = location;
    }

    /// <summary>The stable code, such as <c>TXQ001</c>.</summary>
    public string Code { get; }

    /// <summary>How serious the finding is.</summary>
    public QueryDiagnosticSeverity Severity { get; }

    /// <summary>What kind of problem it is.</summary>
    public QueryDiagnosticCategory Category { get; }

    /// <summary>A sentence for people, in English.</summary>
    public string Message { get; }

    /// <summary>Where in the source the problem is: a file path (empty when the query did not come from a file), and a 1-based line and column. Null when unknown.</summary>
    public SourceLocation? Location { get; }

    /// <inheritdoc />
    public override string ToString() =>
        Location == null
            ? $"{Code} {Severity}: {Message}"
            : $"{Location.FilePath}({Location.Line.ToString(System.Globalization.CultureInfo.InvariantCulture)},{Location.Column.ToString(System.Globalization.CultureInfo.InvariantCulture)}): {Code} {Severity}: {Message}";
}
