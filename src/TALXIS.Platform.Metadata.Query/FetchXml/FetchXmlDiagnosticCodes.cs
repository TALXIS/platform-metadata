namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// The <c>TXQ</c> codes of problems only FetchXML can have: elements, XML attributes and values that are not FetchXML.
/// Problems every query language can have use <see cref="QueryDiagnosticCodes"/>. A code keeps its meaning forever.
/// </summary>
/// <remarks>
/// "XML attribute" means markup such as <c>name="account"</c>. FetchXML also says "attribute" for a Dataverse column: the
/// <c>&lt;attribute&gt;</c> element selects one and the <c>attribute</c> XML attribute of <c>&lt;condition&gt;</c> and
/// <c>&lt;order&gt;</c> names one. These codes are about markup; whether a column exists is checked against metadata.
/// </remarks>
public static class FetchXmlDiagnosticCodes
{
    /// <summary>
    /// An element is not FetchXML, or not allowed where it is, such as <c>&lt;filtr&gt;</c>, a <c>&lt;condition&gt;</c>
    /// directly in <c>&lt;entity&gt;</c>, or a second <c>&lt;entity&gt;</c>. Its content is not checked.
    /// </summary>
    public const string UnexpectedElement = "TXQ020";

    /// <summary>An element has an XML attribute FetchXML does not define for it, such as <c>&lt;entity nmae="…"&gt;</c>.</summary>
    public const string UnknownXmlAttribute = "TXQ021";

    /// <summary>
    /// An element lacks an XML attribute it needs, such as <c>name</c> on an <c>&lt;attribute&gt;</c> element, or the
    /// column a <c>&lt;condition&gt;</c> tests.
    /// </summary>
    public const string MissingXmlAttribute = "TXQ022";

    /// <summary>
    /// An XML attribute's value is not one FetchXML allows, such as <c>link-type="left"</c>, <c>descending="maybe"</c> or
    /// <c>count="ten"</c>. Values with placeholders, such as quick find's <c>{0}</c>, are not checked.
    /// </summary>
    public const string InvalidXmlAttributeValue = "TXQ023";

    /// <summary>A <c>&lt;condition&gt;</c>'s <c>operator</c> is not a FetchXML operator, such as <c>operator="equals"</c>.</summary>
    public const string UnknownOperator = "TXQ024";

    /// <summary>An element other than <c>&lt;value&gt;</c> contains text; values go in XML attributes.</summary>
    public const string UnexpectedText = "TXQ025";

    /// <summary>A <c>&lt;fetch&gt;</c> has no <c>&lt;entity&gt;</c>.</summary>
    public const string MissingElement = "TXQ026";
}
