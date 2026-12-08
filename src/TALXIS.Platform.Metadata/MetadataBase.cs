namespace TALXIS.Platform.Metadata;

/// <summary>
/// Where in a source file something was defined or a problem was found. Line and column are 1-based and absent when
/// the location is the whole file.
/// </summary>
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
