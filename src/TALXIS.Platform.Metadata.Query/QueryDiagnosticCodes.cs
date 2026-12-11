namespace TALXIS.Platform.Metadata.Query;

/// <summary>
/// The <c>TXQ</c> codes of problems that any query language can have. Every language's reader and checker reports the
/// same problem with the same code, so callers handle problems the same way whatever the language; the message says
/// what exactly is wrong. A problem that exists in only one language gets a code registered by that language's package.
/// A code keeps its meaning forever. The ranges are listed in <c>docs/design/libraries/query.md</c>.
/// </summary>
public static class QueryDiagnosticCodes
{
    /// <summary>
    /// The query is not valid in its language, so it was not read. In FetchXML: text that is not well-formed XML, or a
    /// root element other than <c>&lt;fetch&gt;</c>.
    /// </summary>
    public const string InvalidSyntax = "TXQ001";

    /// <summary>The query is empty or only whitespace.</summary>
    public const string Empty = "TXQ002";

    /// <summary>The query is over a size or nesting limit, so it was not read.</summary>
    public const string LimitExceeded = "TXQ003";

    /// <summary>
    /// The query uses something that is not supported, so it was not read. In FetchXML: a document type definition.
    /// </summary>
    public const string NotSupported = "TXQ004";
}
