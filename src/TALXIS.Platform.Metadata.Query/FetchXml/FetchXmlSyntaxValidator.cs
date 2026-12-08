using Definitions = TALXIS.Platform.Metadata.Query.FetchXml.FetchXmlVocabulary;

namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// Checks that a read FetchXML document uses only FetchXML: the elements where they belong, their XML attributes, the
/// XML attributes they need, the values those take and the condition operators. It needs no table metadata, so it does not
/// check table or column names.
/// </summary>
public static class FetchXmlSyntaxValidator
{
    /// <summary>
    /// Checks <paramref name="document"/> and returns every problem, in document order, with the codes in
    /// <see cref="FetchXmlDiagnosticCodes"/>. A document that was not read (Malformed or Empty) gives no problems here:
    /// its <see cref="FetchXmlDocument.Diagnostics"/> already say why. Values with placeholders are not checked.
    /// </summary>
    /// <param name="document">The document to check.</param>
    public static IReadOnlyList<Diagnostic> Validate(FetchXmlDocument document)
    {
        if (document == null) throw new ArgumentNullException(nameof(document));
        if (document.Root == null) return Array.Empty<Diagnostic>();

        // The root is <fetch>: FetchXmlDocument reports any other root when reading. Only elements the vocabulary allows
        // are pushed, so every element taken from the stack has a definition. An explicit stack, not recursion:
        // FromElement reads documents of any depth.
        var problems = new List<Diagnostic>();
        var pending = new Stack<FetchXmlElement>();
        pending.Push(document.Root);
        while (pending.Count > 0)
        {
            var element = pending.Pop();
            var definition = Definitions.FindElement(element.Name)!;
            CheckXmlAttributes(element, definition, problems);
            CheckText(element, definition, problems);

            var allowed = AllowedChildren(element, definition, problems);
            for (var i = allowed.Count - 1; i >= 0; i--)
                pending.Push(allowed[i]);
        }

        return problems;
    }

    private static List<FetchXmlElement> AllowedChildren(FetchXmlElement element, Definitions.ElementDefinition definition, List<Diagnostic> problems)
    {
        var allowed = new List<FetchXmlElement>(element.Children.Count);
        var entities = 0;
        foreach (var child in element.Children)
        {
            if (!definition.AllowsChild(child.Name))
            {
                var expected = definition.ChildNames.Count == 0
                    ? $"<{element.Name}> has no child elements."
                    : $"<{element.Name}> contains only {Join(definition.ChildNames.Select(name => $"<{name}>"))}.";
                var known = Definitions.FindElement(child.Name) == null ? "is not a FetchXML element" : $"is not allowed in <{element.Name}>";
                problems.Add(Error(FetchXmlDiagnosticCodes.UnexpectedElement, $"<{child.Name}> {known}. {expected}", child.Location));
                continue;
            }

            if (element.Name == Definitions.RootElement && child.Name == Definitions.QueryElement && ++entities > 1)
            {
                problems.Add(Error(FetchXmlDiagnosticCodes.UnexpectedElement,
                    $"<{Definitions.RootElement}> has more than one <{Definitions.QueryElement}>. A query has exactly one; join other tables with <link-entity>.",
                    child.Location));
                continue;
            }

            allowed.Add(child);
        }

        if (element.Name == Definitions.RootElement && entities == 0)
        {
            problems.Add(Error(FetchXmlDiagnosticCodes.MissingElement,
                $"<{Definitions.RootElement}> has no <{Definitions.QueryElement}>. A query names its table in exactly one <{Definitions.QueryElement} name=\"…\">.",
                element.Location));
        }

        return allowed;
    }

    private static void CheckXmlAttributes(FetchXmlElement element, Definitions.ElementDefinition definition, List<Diagnostic> problems)
    {
        foreach (var xmlAttribute in element.Attributes)
        {
            var xmlAttributeDefinition = definition.FindXmlAttribute(xmlAttribute.Name);
            if (xmlAttributeDefinition == null)
            {
                problems.Add(Error(FetchXmlDiagnosticCodes.UnknownXmlAttribute,
                    $"<{element.Name}> has no XML attribute '{xmlAttribute.Name}'.", xmlAttribute.Location ?? element.Location));
                continue;
            }

            CheckValue(element, xmlAttribute, xmlAttributeDefinition, problems);
        }

        foreach (var name in definition.RequiredXmlAttributes)
        {
            if (element.FindAttribute(name) == null)
                problems.Add(Error(FetchXmlDiagnosticCodes.MissingXmlAttribute, $"<{element.Name}> needs the XML attribute '{name}'.", element.Location));
        }

        var oneOf = definition.RequiredOneOf;
        if (oneOf != null && !oneOf.Names.Any(name => element.FindAttribute(name) != null))
        {
            problems.Add(Error(FetchXmlDiagnosticCodes.MissingXmlAttribute,
                $"<{element.Name}> needs {oneOf.Purpose}: set the XML attribute {Join(oneOf.Names.Select(name => $"'{name}'"))}.", element.Location));
        }
    }

    private static void CheckValue(FetchXmlElement element, FetchXmlAttribute xmlAttribute, Definitions.XmlAttributeDefinition definition, List<Diagnostic> problems)
    {
        if (definition.Kind == Definitions.ValueKind.Text || FetchXmlViewBuilder.HasPlaceholder(xmlAttribute.Value)) return;

        // Typed XML values ignore surrounding whitespace.
        var value = xmlAttribute.Value.Trim(XmlWhiteSpace);
        var location = xmlAttribute.Location ?? element.Location;
        switch (definition.Kind)
        {
            case Definitions.ValueKind.Operator:
                if (!FetchXmlVocabulary.IsOperator(value))
                    problems.Add(Error(FetchXmlDiagnosticCodes.UnknownOperator, $"'{xmlAttribute.Value}' is not a FetchXML condition operator.", location));
                break;
            case Definitions.ValueKind.Choice:
                if (!definition.AllowsChoice(value))
                    problems.Add(Error(FetchXmlDiagnosticCodes.InvalidXmlAttributeValue,
                        $"<{element.Name} {xmlAttribute.Name}=\"{xmlAttribute.Value}\"> is not valid. Use one of {Join(definition.Choices.Select(choice => $"'{choice}'"))}.", location));
                break;
            case Definitions.ValueKind.Integer:
            case Definitions.ValueKind.IntegerOrEmpty:
                if (!(IsInteger(value) || (value.Length == 0 && definition.Kind == Definitions.ValueKind.IntegerOrEmpty)))
                    problems.Add(Error(FetchXmlDiagnosticCodes.InvalidXmlAttributeValue,
                        $"<{element.Name} {xmlAttribute.Name}=\"{xmlAttribute.Value}\"> is not valid. Use a whole number.", location));
                break;
        }
    }

    private static void CheckText(FetchXmlElement element, Definitions.ElementDefinition definition, List<Diagnostic> problems)
    {
        if (definition.AllowsText || element.Text == null) return;
        var text = element.Text.Trim(XmlWhiteSpace);
        if (text.Length == 0) return;

        // The text is quoted because it is often a stray character, hard to spot in a long line.
        problems.Add(Error(FetchXmlDiagnosticCodes.UnexpectedText,
            $"<{element.Name}> contains the text '{Shorten(text)}'. Only <value> holds text; other values go in XML attributes.",
            element.TextLocation ?? element.Location));
    }

    private static string Shorten(string text)
    {
        const int MaxLength = 40;
        var oneLine = string.Join(" ", text.Split(XmlWhiteSpace, StringSplitOptions.RemoveEmptyEntries));
        return oneLine.Length <= MaxLength ? oneLine : oneLine.Substring(0, MaxLength) + "...";
    }

    private static readonly char[] XmlWhiteSpace = { ' ', '\t', '\r', '\n' };

    // xs:integer: an optional sign and at least one digit, of any length.
    private static bool IsInteger(string value)
    {
        var start = value.Length > 0 && (value[0] == '+' || value[0] == '-') ? 1 : 0;
        if (start == value.Length) return false;
        for (var i = start; i < value.Length; i++)
            if (value[i] < '0' || value[i] > '9') return false;
        return true;
    }

    private static string Join(IEnumerable<string> items)
    {
        var list = items.ToList();
        if (list.Count == 1) return list[0];
        return string.Join(", ", list.Take(list.Count - 1)) + " or " + list[list.Count - 1];
    }

    private static Diagnostic Error(string code, string message, SourceLocation? location) => new(code, DiagnosticSeverity.Error, message, location);
}
