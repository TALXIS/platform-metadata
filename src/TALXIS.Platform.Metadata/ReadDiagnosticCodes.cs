namespace TALXIS.Platform.Metadata;

/// <summary>
/// The <c>TXS</c> codes of problems found while reading source files, whatever their format: a file that cannot be
/// parsed or read, or a value that the reader skips. Readers report them instead of throwing. A code keeps its
/// meaning forever.
/// </summary>
public static class ReadDiagnosticCodes
{
    /// <summary>The file is not well-formed in its format, such as XML or JSON. Nothing in it is read.</summary>
    public const string MalformedDocument = "TXS001";

    /// <summary>The file cannot be read, for example because access is denied. Nothing in it is read.</summary>
    public const string UnreadableFile = "TXS002";

    /// <summary>A value cannot be read, so the element that holds it is skipped.</summary>
    public const string InvalidValue = "TXS003";

    /// <summary>A file or directory given to the reader or validator does not exist.</summary>
    public const string PathNotFound = "TXS004";
}
