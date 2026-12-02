namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>What <see cref="FetchXmlDocument"/> found when it read a FetchXML document. Values are only ever added, never renumbered.</summary>
public enum FetchXmlDocumentKind
{
    /// <summary>Well-formed XML with a <c>&lt;fetch&gt;</c> root and no placeholders.</summary>
    WellFormed = 0,

    /// <summary>
    /// Like <see cref="WellFormed"/>, but some values are placeholders such as <c>{0}</c>, filled in when the query runs.
    /// Quick-find views are written this way.
    /// </summary>
    Templated = 1,

    /// <summary>Not readable as a FetchXML document; <see cref="FetchXmlDocument.Diagnostics"/> says why.</summary>
    Malformed = 2,

    /// <summary>No text, or only whitespace.</summary>
    Empty = 3,
}
