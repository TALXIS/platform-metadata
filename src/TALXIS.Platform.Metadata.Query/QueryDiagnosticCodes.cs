namespace TALXIS.Platform.Metadata.Query;

/// <summary>
/// The registry of <c>TXQ</c> diagnostic codes reported by the query packages. A code keeps its meaning forever; a
/// retired code is never reused. The ranges reserved for each kind of check are listed in <c>docs/query.md</c>.
/// </summary>
public static class QueryDiagnosticCodes
{
    // TXQ001–019: reading a FetchXML document (TALXIS.Platform.Metadata.Query.FetchXml).

    /// <summary>The FetchXML is not well-formed XML.</summary>
    public const string FetchXmlNotWellFormed = "TXQ001";

    /// <summary>The FetchXML is empty or only whitespace.</summary>
    public const string FetchXmlEmpty = "TXQ002";

    /// <summary>The FetchXML's root element is not <c>&lt;fetch&gt;</c>.</summary>
    public const string FetchXmlRootNotFetch = "TXQ003";

    /// <summary>The FetchXML contains a document type definition, which is never read, so entities cannot expand.</summary>
    public const string FetchXmlDtdNotAllowed = "TXQ004";

    /// <summary>The FetchXML is longer than the configured limit, so it was not read.</summary>
    public const string FetchXmlTooLarge = "TXQ005";

    /// <summary>The FetchXML nests elements deeper than the configured limit, so it was not read.</summary>
    public const string FetchXmlTooDeep = "TXQ006";
}
