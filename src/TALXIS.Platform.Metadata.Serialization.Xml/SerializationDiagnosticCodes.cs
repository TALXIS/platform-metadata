namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// The <c>TXS</c> codes of problems found while reading solution and package files, whichever package reads them. A
/// code keeps its meaning forever.
/// </summary>
public static class SerializationDiagnosticCodes
{
    /// <summary>The file is not well-formed XML.</summary>
    public const string MalformedXml = "TXS001";

    /// <summary>The file is not valid JSON.</summary>
    public const string InvalidJson = "TXS002";

    /// <summary>The file could not be read: it is missing, locked or not accessible.</summary>
    public const string FileUnreadable = "TXS003";
}
