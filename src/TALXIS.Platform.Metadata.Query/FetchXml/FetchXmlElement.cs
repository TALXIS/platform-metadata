namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// A read-only view of one element of a FetchXML document, such as <c>&lt;entity&gt;</c> or <c>&lt;condition&gt;</c>.
/// It is a snapshot: later changes to the XML it was read from do not show here.
/// </summary>
public sealed class FetchXmlElement
{
    private readonly IReadOnlyList<FetchXmlAttribute> _attributes;
    private readonly List<FetchXmlElement> _children = new();
    private readonly IReadOnlyList<FetchXmlElement> _readOnlyChildren;

    internal FetchXmlElement(string name, SourceLocation? location, FetchXmlAttribute[] attributes, string? text, FetchXmlElement? parent)
    {
        Name = name;
        Location = location;
        _attributes = Array.AsReadOnly(attributes);
        _readOnlyChildren = _children.AsReadOnly();
        Text = text;
        Parent = parent;
        parent?._children.Add(this);
    }

    /// <summary>The element name as written, for example <c>link-entity</c>.</summary>
    public string Name { get; }

    /// <summary>Where the element starts (its <c>&lt;</c>). Null when the source had no line information.</summary>
    public SourceLocation? Location { get; }

    /// <summary>The element that contains this one; null for the root.</summary>
    public FetchXmlElement? Parent { get; }

    /// <summary>The XML attributes in document order, such as <c>name</c> and <c>alias</c>. Namespace declarations are left out.</summary>
    public IReadOnlyList<FetchXmlAttribute> Attributes => _attributes;

    /// <summary>The child elements in document order.</summary>
    public IReadOnlyList<FetchXmlElement> Children => _readOnlyChildren;

    /// <summary>
    /// The element's own text (text and CDATA directly inside it, joined), for example a <c>&lt;value&gt;</c>'s value.
    /// Null when it has none; whitespace between child elements does not count.
    /// </summary>
    public string? Text { get; }

    /// <summary>Where <see cref="Text"/> starts in the source, at its first character other than XML whitespace.</summary>
    internal SourceLocation? TextLocation { get; init; }

    /// <summary>Returns the XML attribute with this name (case-sensitive, as FetchXML is), or null.</summary>
    public FetchXmlAttribute? FindAttribute(string name)
    {
        if (name == null) throw new ArgumentNullException(nameof(name));
        foreach (var attribute in _attributes)
            if (string.Equals(attribute.Name, name, StringComparison.Ordinal))
                return attribute;
        return null;
    }
}
