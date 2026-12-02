namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// The <c>TXQ</c> codes of problems only FetchXML can have: elements, attributes and values that are not FetchXML.
/// Problems every query language can have use <see cref="QueryDiagnosticCodes"/>. A code keeps its meaning forever.
/// </summary>
public static class FetchXmlDiagnosticCodes
{
    /// <summary>
    /// An element is not FetchXML, or not allowed where it is, such as <c>&lt;filtr&gt;</c>, a <c>&lt;condition&gt;</c>
    /// directly in <c>&lt;entity&gt;</c>, or a second <c>&lt;entity&gt;</c>. Its content is not checked.
    /// </summary>
    public const string UnexpectedElement = "TXQ020";

    /// <summary>An element has an attribute FetchXML does not define for it, such as <c>&lt;entity nmae="…"&gt;</c>.</summary>
    public const string UnknownAttribute = "TXQ021";

    /// <summary>An element lacks an attribute it needs, such as an <c>&lt;attribute&gt;</c> without <c>name</c>.</summary>
    public const string MissingAttribute = "TXQ022";

    /// <summary>
    /// An attribute's value is not one FetchXML allows, such as <c>link-type="left"</c>, <c>descending="maybe"</c> or
    /// <c>count="ten"</c>. Values with placeholders, such as quick find's <c>{0}</c>, are not checked.
    /// </summary>
    public const string InvalidAttributeValue = "TXQ023";

    /// <summary>A <c>&lt;condition&gt;</c>'s <c>operator</c> is not a FetchXML operator, such as <c>operator="equals"</c>.</summary>
    public const string UnknownOperator = "TXQ024";

    /// <summary>An element other than <c>&lt;value&gt;</c> contains text.</summary>
    public const string UnexpectedText = "TXQ025";

    /// <summary>A <c>&lt;fetch&gt;</c> has no <c>&lt;entity&gt;</c>.</summary>
    public const string MissingElement = "TXQ026";
}
