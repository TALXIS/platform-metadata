namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// The FetchXML elements, their XML attributes and the values those take. It is the union of the FetchXML reference on
/// Microsoft Learn and the XML attributes Dataverse writes into saved views (<c>build</c>, <c>addedby</c>, <c>ui*</c>,
/// <c>enableprefiltering</c>, …), so every query Dataverse accepts or exports passes. Element, XML attribute and value
/// names are case-sensitive, as in XML. "Attribute" in an element name (<c>&lt;attribute&gt;</c>) or an XML attribute
/// name (<c>attribute="…"</c>) is FetchXML's word for a Dataverse column.
/// </summary>
internal static class FetchXmlVocabulary
{
    private static readonly string[] Booleans = { "true", "false", "1", "0" };

    private static readonly string[] Aggregates = { "avg", "count", "countcolumn", "max", "min", "sum" };

    // The reference spells it CountChildren; the schema Dataverse ships spells it countchildren.
    private static readonly string[] RowAggregates = { "countchildren", "CountChildren" };

    private static readonly string[] Selections = { "all-attributes", "attribute", "order", "link-entity", "filter" };

    private static readonly IReadOnlyDictionary<string, ElementDefinition> Elements = Index(
        new ElementDefinition("fetch", new[] { "entity", "order" },
            Text("version"),
            Integer("count"),
            Integer("page"),
            Text("paging-cookie"),
            new XmlAttributeDefinition("utc-offset", ValueKind.IntegerOrEmpty),
            Boolean("aggregate"),
            Integer("aggregatelimit"),
            Boolean("distinct"),
            Integer("top"),
            Choice("mapping", "internal", "logical"),
            Boolean("min-active-row-version"),
            Choice("output-format", "xml-ado", "xml-auto", "xml-elements", "xml-raw", "xml-platform"),
            Boolean("returntotalrecordcount"),
            Boolean("no-lock"),
            Text("savedqueryid"),
            Text("userqueryid"),
            Choice("datasource", "retained", "bin"),
            Boolean("latematerialize"),
            Text("options"),
            Boolean("useraworderby")),
        new ElementDefinition("entity", Selections,
            Required(Text("name")),
            Boolean("enableprefiltering"),
            Text("prefilterparametername")),
        new ElementDefinition("link-entity", Selections,
            Required(Text("name")),
            Text("to"),
            Text("from"),
            Text("alias"),
            Choice("link-type", "inner", "outer", "any", "not any", "all", "not all", "exists", "in", "matchfirstrowusingcrossapply"),
            Boolean("visible"),
            Boolean("intersect"),
            Boolean("enableprefiltering"),
            Text("prefilterparametername")),
        new ElementDefinition("all-attributes", Array.Empty<string>()),
        new ElementDefinition("attribute", Array.Empty<string>(),
            Required(Text("name")),
            Choice("build", "1.504021", "1.003017"),
            Text("addedby"),
            Text("alias"),
            Choice("aggregate", Aggregates),
            Boolean("groupby"),
            Choice("dategrouping", "day", "week", "month", "quarter", "year", "fiscal-period", "fiscal-year"),
            Boolean("usertimezone"),
            Boolean("distinct"),
            Choice("rowaggregate", RowAggregates)),
        // Aggregate queries sort by an aggregate's alias instead of a column.
        new ElementDefinition("order", Array.Empty<string>(),
            Text("attribute"),
            Text("alias"),
            Boolean("descending"),
            Text("entityname"))
        {
            RequiredOneOf = new RequiredOneOf("the column or aggregate it sorts by", "attribute", "alias"),
        },
        new ElementDefinition("filter", new[] { "condition", "filter", "link-entity" },
            Choice("type", "and", "or"),
            Boolean("isquickfindfields"),
            Text("hint"),
            Text("overridequickfindrecordlimitenabled"),
            Text("overridequickfindrecordlimitdisabled")),
        // Old saved queries name the column in column=; alias names an aggregate in post-aggregate filters.
        new ElementDefinition("condition", new[] { "value" },
            Text("column"),
            Text("attribute"),
            Text("entityname"),
            Required(new XmlAttributeDefinition("operator", ValueKind.Operator)),
            Text("value"),
            Text("valueof"),
            Choice("aggregate", Aggregates),
            Choice("rowaggregate", RowAggregates),
            Text("alias"),
            Text("uiname"),
            Text("uitype"),
            Choice("uihidden", "0", "1"))
        {
            RequiredOneOf = new RequiredOneOf("the column or aggregate it tests", "attribute", "column", "alias"),
        },
        new ElementDefinition("value", Array.Empty<string>(),
            Text("uiname"),
            Text("uitype"))
        {
            AllowsText = true,
        });

    /// <summary>The condition operators, as the FetchXML reference lists them.</summary>
    private static readonly HashSet<string> Operators = new(StringComparer.Ordinal)
    {
        "above", "begins-with", "between", "contain-values", "ends-with", "eq", "eq-businessid", "eq-or-above",
        "eq-or-under", "eq-userid", "eq-userlanguage", "eq-useroruserhierarchy", "eq-useroruserhierarchyandteams",
        "eq-useroruserteams", "eq-userteams", "ge", "gt", "in", "in-fiscal-period", "in-fiscal-period-and-year",
        "in-fiscal-year", "in-or-after-fiscal-period-and-year", "in-or-before-fiscal-period-and-year", "last-fiscal-period",
        "last-fiscal-year", "last-month", "last-seven-days", "last-week", "last-x-days", "last-x-fiscal-periods",
        "last-x-fiscal-years", "last-x-hours", "last-x-months", "last-x-weeks", "last-x-years", "last-year", "le", "like",
        "lt", "ne", "ne-businessid", "ne-userid", "neq", "next-fiscal-period", "next-fiscal-year", "next-month",
        "next-seven-days", "next-week", "next-x-days", "next-x-fiscal-periods", "next-x-fiscal-years", "next-x-hours",
        "next-x-months", "next-x-weeks", "next-x-years", "next-year", "not-begin-with", "not-between",
        "not-contain-values", "not-end-with", "not-in", "not-like", "not-null", "not-under", "null", "olderthan-x-days",
        "olderthan-x-hours", "olderthan-x-minutes", "olderthan-x-months", "olderthan-x-weeks", "olderthan-x-years", "on",
        "on-or-after", "on-or-before", "this-fiscal-period", "this-fiscal-year", "this-month", "this-week", "this-year",
        "today", "tomorrow", "under", "yesterday",
    };

    public const string RootElement = "fetch";

    public const string QueryElement = "entity";

    public static ElementDefinition? FindElement(string name) => Elements.TryGetValue(name, out var element) ? element : null;

    public static bool IsOperator(string name) => Operators.Contains(name);

    private static IReadOnlyDictionary<string, ElementDefinition> Index(params ElementDefinition[] elements)
    {
        var index = new Dictionary<string, ElementDefinition>(StringComparer.Ordinal);
        foreach (var element in elements) index.Add(element.Name, element);
        return index;
    }

    private static XmlAttributeDefinition Text(string name) => new(name, ValueKind.Text);

    private static XmlAttributeDefinition Boolean(string name) => new(name, ValueKind.Choice, Booleans);

    private static XmlAttributeDefinition Integer(string name) => new(name, ValueKind.Integer);

    private static XmlAttributeDefinition Choice(string name, params string[] values) => new(name, ValueKind.Choice, values);

    private static XmlAttributeDefinition Required(XmlAttributeDefinition xmlAttribute) => new(xmlAttribute.Name, xmlAttribute.Kind, xmlAttribute.Choices.ToArray(), isRequired: true);

    internal enum ValueKind
    {
        Text,
        Integer,
        IntegerOrEmpty,
        Choice,
        Operator,
    }

    internal sealed class ElementDefinition
    {
        private readonly HashSet<string> _children;
        private readonly Dictionary<string, XmlAttributeDefinition> _xmlAttributes = new(StringComparer.Ordinal);

        public ElementDefinition(string name, string[] children, params XmlAttributeDefinition[] xmlAttributes)
        {
            Name = name;
            _children = new HashSet<string>(children, StringComparer.Ordinal);
            ChildNames = children.OrderBy(child => child, StringComparer.Ordinal).ToArray();
            foreach (var xmlAttribute in xmlAttributes) _xmlAttributes.Add(xmlAttribute.Name, xmlAttribute);
            RequiredXmlAttributes = xmlAttributes.Where(xmlAttribute => xmlAttribute.IsRequired).Select(xmlAttribute => xmlAttribute.Name).ToArray();
        }

        public string Name { get; }

        /// <summary>The child elements allowed, sorted, for messages.</summary>
        public IReadOnlyList<string> ChildNames { get; }

        /// <summary>The XML attributes the element always needs.</summary>
        public IReadOnlyList<string> RequiredXmlAttributes { get; }

        /// <summary>XML attributes of which the element needs at least one; null when there is no such rule.</summary>
        public RequiredOneOf? RequiredOneOf { get; init; }

        public bool AllowsText { get; init; }

        public bool AllowsChild(string name) => _children.Contains(name);

        public XmlAttributeDefinition? FindXmlAttribute(string name) => _xmlAttributes.TryGetValue(name, out var xmlAttribute) ? xmlAttribute : null;
    }

    /// <summary>XML attributes of which an element needs at least one, and what they say, for messages.</summary>
    internal sealed class RequiredOneOf
    {
        public RequiredOneOf(string purpose, params string[] names)
        {
            Purpose = purpose;
            Names = names;
        }

        public string Purpose { get; }

        public IReadOnlyList<string> Names { get; }
    }

    internal sealed class XmlAttributeDefinition
    {
        private readonly string[] _choices;

        public XmlAttributeDefinition(string name, ValueKind kind, string[]? choices = null, bool isRequired = false)
        {
            Name = name;
            Kind = kind;
            _choices = choices ?? Array.Empty<string>();
            IsRequired = isRequired;
        }

        public string Name { get; }

        public ValueKind Kind { get; }

        public bool IsRequired { get; }

        public IReadOnlyList<string> Choices => _choices;

        public bool AllowsChoice(string value) => Array.IndexOf(_choices, value) >= 0;
    }
}
