namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// The FetchXML elements, their attributes and the values those take. It is the union of the FetchXML reference on
/// Microsoft Learn and the attributes Dataverse writes into saved views (<c>build</c>, <c>addedby</c>, <c>ui*</c>,
/// <c>enableprefiltering</c>, …), so every query Dataverse accepts or exports passes. Element, attribute and value names
/// are case-sensitive, as in XML.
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
            new AttributeDefinition("utc-offset", ValueKind.IntegerOrEmpty),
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
        // Aggregate queries order by alias instead of attribute.
        new ElementDefinition("order", Array.Empty<string>(),
            Text("attribute"),
            Text("alias"),
            Boolean("descending"),
            Text("entityname"))
        {
            RequiredOneOf = new[] { "attribute", "alias" },
        },
        new ElementDefinition("filter", new[] { "condition", "filter", "link-entity" },
            Choice("type", "and", "or"),
            Boolean("isquickfindfields"),
            Text("hint"),
            Text("overridequickfindrecordlimitenabled"),
            Text("overridequickfindrecordlimitdisabled")),
        // column is the attribute's name in old saved queries; alias names an aggregate in post-aggregate filters.
        new ElementDefinition("condition", new[] { "value" },
            Text("column"),
            Text("attribute"),
            Text("entityname"),
            Required(new AttributeDefinition("operator", ValueKind.Operator)),
            Text("value"),
            Text("valueof"),
            Choice("aggregate", Aggregates),
            Choice("rowaggregate", RowAggregates),
            Text("alias"),
            Text("uiname"),
            Text("uitype"),
            Choice("uihidden", "0", "1"))
        {
            RequiredOneOf = new[] { "attribute", "column", "alias" },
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

    private static AttributeDefinition Text(string name) => new(name, ValueKind.Text);

    private static AttributeDefinition Boolean(string name) => new(name, ValueKind.Choice, Booleans);

    private static AttributeDefinition Integer(string name) => new(name, ValueKind.Integer);

    private static AttributeDefinition Choice(string name, params string[] values) => new(name, ValueKind.Choice, values);

    private static AttributeDefinition Required(AttributeDefinition attribute) => new(attribute.Name, attribute.Kind, attribute.Choices.ToArray(), isRequired: true);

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
        private readonly Dictionary<string, AttributeDefinition> _attributes = new(StringComparer.Ordinal);

        public ElementDefinition(string name, string[] children, params AttributeDefinition[] attributes)
        {
            Name = name;
            _children = new HashSet<string>(children, StringComparer.Ordinal);
            ChildNames = children.OrderBy(child => child, StringComparer.Ordinal).ToArray();
            foreach (var attribute in attributes) _attributes.Add(attribute.Name, attribute);
            RequiredAttributes = attributes.Where(attribute => attribute.IsRequired).Select(attribute => attribute.Name).ToArray();
        }

        public string Name { get; }

        /// <summary>The child elements allowed, sorted, for messages.</summary>
        public IReadOnlyList<string> ChildNames { get; }

        public IReadOnlyList<string> RequiredAttributes { get; }

        /// <summary>Attributes of which the element needs at least one; empty when there is no such rule.</summary>
        public IReadOnlyList<string> RequiredOneOf { get; init; } = Array.Empty<string>();

        public bool AllowsText { get; init; }

        public bool AllowsChild(string name) => _children.Contains(name);

        public AttributeDefinition? FindAttribute(string name) => _attributes.TryGetValue(name, out var attribute) ? attribute : null;
    }

    internal sealed class AttributeDefinition
    {
        private readonly string[] _choices;

        public AttributeDefinition(string name, ValueKind kind, string[]? choices = null, bool isRequired = false)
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
