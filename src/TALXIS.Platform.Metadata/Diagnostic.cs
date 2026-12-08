using System.Globalization;

namespace TALXIS.Platform.Metadata;

/// <summary>
/// One problem found in user input, such as a query or a solution file, reported instead of thrown. It is the same type
/// at design time (build validation, tools) and at run time (query evaluation in the plug-in sandbox).
/// </summary>
/// <remarks>
/// Callers decide what to do from <see cref="Code"/>, never from <see cref="Message"/>. Each package that reports
/// diagnostics registers its codes; a code keeps its meaning forever.
/// </remarks>
public sealed class Diagnostic
{
    /// <summary>Creates a diagnostic.</summary>
    /// <param name="code">The stable code, such as <c>TXQ001</c>.</param>
    /// <param name="severity">Whether it is an error or a warning.</param>
    /// <param name="message">A sentence for people, in English.</param>
    /// <param name="location">Where the problem is, when known.</param>
    public Diagnostic(string code, DiagnosticSeverity severity, string message, SourceLocation? location = null)
    {
        Code = code ?? throw new ArgumentNullException(nameof(code));
        Message = message ?? throw new ArgumentNullException(nameof(message));
        Severity = severity;
        Location = location;
    }

    /// <summary>The stable code, such as <c>TXQ001</c>.</summary>
    public string Code { get; }

    /// <summary>Whether it is an error or a warning.</summary>
    public DiagnosticSeverity Severity { get; }

    /// <summary>A sentence for people, in English.</summary>
    public string Message { get; }

    /// <summary>
    /// Where the problem is: a 1-based line and column, in a file at design time, or in the text itself (empty file
    /// path) for input that did not come from a file, such as a query stored in a record. Null when unknown.
    /// </summary>
    public SourceLocation? Location { get; }

    /// <inheritdoc />
    /// <summary>Creates an error.</summary>
    public static Diagnostic Error(string code, string message, SourceLocation? location = null) =>
        new(code, DiagnosticSeverity.Error, message, location);

    /// <summary>Creates a warning.</summary>
    public static Diagnostic Warning(string code, string message, SourceLocation? location = null) =>
        new(code, DiagnosticSeverity.Warning, message, location);

    /// <summary>
    /// Formats the diagnostic the way compilers do: <c>path(line,column): CODE Severity: message</c>, leaving out the
    /// parts of the location that are not known.
    /// </summary>
    public override string ToString()
    {
        var text = Code + " " + Severity + ": " + Message;
        if (Location == null) return text;

        var position = Location.Line switch
        {
            null => string.Empty,
            var line when Location.Column == null => "(" + line.Value.ToString(CultureInfo.InvariantCulture) + ")",
            var line => "(" + line.Value.ToString(CultureInfo.InvariantCulture) + "," + Location.Column!.Value.ToString(CultureInfo.InvariantCulture) + ")",
        };
        return Location.FilePath + position + ": " + text;
    }
}

/// <summary>How serious a <see cref="Diagnostic"/> is. Values are only ever added, never renumbered.</summary>
public enum DiagnosticSeverity
{
    /// <summary>The input is wrong or cannot be used as written.</summary>
    Error = 0,

    /// <summary>The input can be used, but probably not the way its author meant.</summary>
    Warning = 1,
}
