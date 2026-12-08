namespace TALXIS.Platform.Metadata;

/// <summary>
/// A place in a source file: a 1-based line and column, or the whole file when they are null. Serializers set it on the
/// metadata elements they load; a <see cref="Diagnostic"/> uses it to say where a problem is.
/// </summary>
/// <param name="FilePath">The file, or an empty string for text that did not come from a file.</param>
/// <param name="Line">The 1-based line, or null when the place is the whole file.</param>
/// <param name="Column">The 1-based column, or null when the place is the whole file or only the line is known.</param>
public sealed record SourceLocation(string FilePath, int? Line = null, int? Column = null);

/// <summary>
/// Base class for all metadata elements. Carries optional source tracking.
/// </summary>
public abstract class MetadataBase
{
    /// <summary>
    /// Where this element was loaded from. Null for in-memory-created elements.
    /// </summary>
    public SourceLocation? Source { get; set; }
}
