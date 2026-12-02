namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// A read-only view of one XML attribute of a FetchXML element, such as <c>name="account"</c> on <c>&lt;entity&gt;</c>.
/// Not a Dataverse column: a column FetchXML selects is an <c>&lt;attribute&gt;</c> element, a <see cref="FetchXmlElement"/>
/// named <c>attribute</c>.
/// </summary>
public sealed class FetchXmlAttribute
{
    internal FetchXmlAttribute(string name, string value, SourceLocation? location)
    {
        Name = name;
        Value = value;
        Location = location;
    }

    /// <summary>The XML attribute's name as written, for example <c>operator</c>.</summary>
    public string Name { get; }

    /// <summary>The XML attribute's value with XML escapes resolved.</summary>
    public string Value { get; }

    /// <summary>Where the XML attribute's name starts. Null when the source had no line information.</summary>
    public SourceLocation? Location { get; }
}
