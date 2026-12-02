namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>Options for reading a FetchXML document.</summary>
public sealed class FetchXmlReadOptions
{
    /// <summary>The default for <see cref="MaxLength"/>: one million characters, far more than any real query.</summary>
    public const int DefaultMaxLength = 1_000_000;

    /// <summary>The file the FetchXML came from, used in every <see cref="SourceLocation"/>. Empty when it did not come from a file.</summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// For <see cref="FetchXmlDocument.Parse"/>: the 1-based line in <see cref="FilePath"/> where the text starts, so
    /// positions point into the file, for example when the FetchXML is a CDATA section inside a saved query. Defaults to 1.
    /// </summary>
    public int StartLine { get; set; } = 1;

    /// <summary>For <see cref="FetchXmlDocument.Parse"/>: the 1-based column on <see cref="StartLine"/> where the text starts. Defaults to 1.</summary>
    public int StartColumn { get; set; } = 1;

    /// <summary>For <see cref="FetchXmlDocument.Parse"/>: longer text is not read and is reported as <see cref="QueryDiagnosticCodes.FetchXmlTooLarge"/>.</summary>
    public int MaxLength { get; set; } = DefaultMaxLength;

    /// <summary>The default for <see cref="MaxDepth"/>: 256 levels, far more than any real query.</summary>
    public const int DefaultMaxDepth = 256;

    /// <summary>
    /// For <see cref="FetchXmlDocument.Parse"/>: text that nests elements deeper than this (<c>&lt;fetch&gt;</c> is level 1)
    /// is not read and is reported as <see cref="QueryDiagnosticCodes.FetchXmlTooDeep"/>. Loading XML takes time that
    /// grows with the square of its depth, so the limit keeps hostile input from running for minutes.
    /// </summary>
    public int MaxDepth { get; set; } = DefaultMaxDepth;
}
