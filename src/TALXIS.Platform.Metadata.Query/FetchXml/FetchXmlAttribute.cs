namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>A read-only view of one attribute of a FetchXML element.</summary>
public sealed class FetchXmlAttribute
{
    internal FetchXmlAttribute(string name, string value, SourceLocation? location)
    {
        Name = name;
        Value = value;
        Location = location;
    }

    /// <summary>The attribute name as written, for example <c>operator</c>.</summary>
    public string Name { get; }

    /// <summary>The attribute value with XML escapes resolved.</summary>
    public string Value { get; }

    /// <summary>Where the attribute name starts. Null when the source had no line information.</summary>
    public SourceLocation? Location { get; }
}
