using System.Xml.Linq;
using TALXIS.Platform.Metadata.Query;
using TALXIS.Platform.Metadata.Query.FetchXml;

namespace TALXIS.Platform.Metadata.Tests;

public class FetchXmlDocumentTests
{
    private static readonly string ViewFile = Path.Combine(AppContext.BaseDirectory, "TestData", "SavedQueryWorkspace", "Entities",
        "lab_warehouseitem", "SavedQueries", "{bb01fb09-4170-4450-a3d5-5e320048ecb2}.xml");

    [Fact]
    public void Parse_Query_GivesViewsInDocumentOrder()
    {
        var document = FetchXmlDocument.Parse("""
            <fetch top="5">
              <entity name="account">
                <attribute name="name" />
                <filter type="or">
                  <condition attribute="statecode" operator="eq" value="0" />
                  <condition attribute="industrycode" operator="in">
                    <value>1</value>
                    <value><![CDATA[2]]></value>
                  </condition>
                </filter>
                <link-entity name="contact" from="parentcustomerid" to="accountid" alias="c" />
              </entity>
            </fetch>
            """);

        Assert.Equal(FetchXmlDocumentKind.WellFormed, document.Kind);
        Assert.Empty(document.Diagnostics);
        var fetch = document.Root!;
        Assert.Equal("fetch", fetch.Name);
        Assert.Null(fetch.Parent);
        Assert.Equal("5", fetch.FindAttribute("top")!.Value);

        var entity = Assert.Single(fetch.Children);
        Assert.Same(fetch, entity.Parent);
        Assert.Equal(new[] { "attribute", "filter", "link-entity" }, entity.Children.Select(child => child.Name));
        Assert.Null(entity.Text);

        var conditions = entity.Children[1].Children;
        Assert.Equal(new[] { "attribute", "operator", "value" }, conditions[0].Attributes.Select(attribute => attribute.Name));
        Assert.Equal(new[] { "1", "2" }, conditions[1].Children.Select(value => value.Text));
        Assert.Equal("c", entity.Children[2].FindAttribute("alias")!.Value);
    }

    [Fact]
    public void Parse_AttributeNames_AreCaseSensitive()
    {
        var root = FetchXmlDocument.Parse("<fetch Top=\"5\" />").Root!;

        Assert.Null(root.FindAttribute("top"));
        Assert.Equal("5", root.FindAttribute("Top")!.Value);
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("  \t ")]
    public void Parse_WhitespaceValue_IsKeptAndMatchesFromElement(string value)
    {
        var text = $"<fetch><entity name=\"a\"><filter><condition attribute=\"name\" operator=\"in\"><value>{value}</value></condition></filter></entity></fetch>";

        var parsed = FetchXmlDocument.Parse(text).Root!.Children[0].Children[0].Children[0].Children[0];
        var fromElement = FetchXmlDocument.FromElement(XElement.Parse(text, LoadOptions.PreserveWhitespace)).Root!.Children[0].Children[0].Children[0].Children[0];

        Assert.Equal(value, parsed.Text);
        Assert.Equal(value, fromElement.Text);
    }

    [Fact]
    public void Parse_IndentationAroundChildren_IsNotText()
    {
        var root = FetchXmlDocument.Parse("<fetch>\n  <entity name=\"a\">\n    <attribute name=\"b\" />\n  </entity>\n</fetch>").Root!;

        Assert.Null(root.Text);
        Assert.Null(root.Children[0].Text);
    }

    [Fact]
    public void Parse_ManyTextPieces_AreJoinedInOrderQuickly()
    {
        const int pieces = 50_000;
        var text = "<fetch><entity name=\"a\"><filter><condition attribute=\"b\" operator=\"eq\"><value>"
            + string.Concat(Enumerable.Range(0, pieces).Select(i => $"<![CDATA[{i % 10}]]>")) + "</value></condition></filter></entity></fetch>";
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        var value = FetchXmlDocument.Parse(text).Root!.Children[0].Children[0].Children[0].Children[0].Text!;

        Assert.Equal(pieces, value.Length);
        Assert.StartsWith("0123456789", value);
        Assert.InRange(stopwatch.ElapsedMilliseconds, 0, 5_000);
    }

    [Fact]
    public void Parse_EscapedValues_AreResolved()
    {
        var condition = FetchXmlDocument.Parse("<fetch><entity name=\"a\"><filter><condition attribute=\"name\" operator=\"like\" value=\"A &amp; B%\" /></filter></entity></fetch>")
            .Root!.Children[0].Children[0].Children[0];

        Assert.Equal("A & B%", condition.FindAttribute("value")!.Value);
    }

    [Theory]
    [InlineData("<fetch><entity name=\"account\"><filter><condition attribute=\"name\" operator=\"like\" value=\"{0}\" /></filter></entity></fetch>")]
    [InlineData("<fetch><entity name=\"account\"><filter><condition attribute=\"name\" operator=\"in\"><value>{12}</value></condition></filter></entity></fetch>")]
    public void Parse_Placeholders_AreTemplated(string text)
    {
        var document = FetchXmlDocument.Parse(text);

        Assert.Equal(FetchXmlDocumentKind.Templated, document.Kind);
        Assert.NotNull(document.Root);
        Assert.Empty(document.Diagnostics);
    }

    [Theory]
    [InlineData("{name}")]
    [InlineData("{}")]
    [InlineData("{0")]
    [InlineData("a } { 1 }")]
    public void Parse_BracesWithoutANumber_AreNotPlaceholders(string value)
    {
        var document = FetchXmlDocument.Parse($"<fetch><entity name=\"account\"><filter><condition attribute=\"name\" operator=\"eq\" value=\"{value}\" /></filter></entity></fetch>");

        Assert.Equal(FetchXmlDocumentKind.WellFormed, document.Kind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \r\n\t ")]
    public void Parse_NoText_IsEmpty(string? text)
    {
        var document = FetchXmlDocument.Parse(text);

        Assert.Equal(FetchXmlDocumentKind.Empty, document.Kind);
        Assert.Null(document.Root);
        Assert.Equal(QueryDiagnosticCodes.Empty, Assert.Single(document.Diagnostics).Code);
    }

    [Theory]
    [InlineData("<fetch><entity name=\"account\"></fetch>", 1, 33)]
    [InlineData("<fetch>\n  <entity name=\"account\">\n</fetch>", 3, 3)]
    [InlineData("<fetch />trailing", 1, 10)]
    [InlineData("<fetch /><fetch />", 1, 11)]
    [InlineData("not xml", 1, 1)]
    public void Parse_NotWellFormed_IsMalformedWithAnErrorWhereTheProblemIs(string text, int line, int column)
    {
        var document = FetchXmlDocument.Parse(text);

        Assert.Equal(FetchXmlDocumentKind.Malformed, document.Kind);
        Assert.Null(document.Root);
        var diagnostic = Assert.Single(document.Diagnostics);
        Assert.Equal(QueryDiagnosticCodes.InvalidSyntax, diagnostic.Code);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(new SourceLocation("", line, column), diagnostic.Location);
        Assert.DoesNotContain(", position ", diagnostic.Message);
    }

    [Theory]
    [InlineData("<Fetch />", "Fetch")]
    [InlineData("<savedquery />", "savedquery")]
    [InlineData("<fetch xmlns=\"urn:x\" />", "{urn:x}fetch")]
    public void Parse_OtherRoot_IsMalformed(string text, string name)
    {
        var document = FetchXmlDocument.Parse(text);

        Assert.Equal(FetchXmlDocumentKind.Malformed, document.Kind);
        var diagnostic = Assert.Single(document.Diagnostics);
        Assert.Equal(QueryDiagnosticCodes.InvalidSyntax, diagnostic.Code);
        Assert.Contains($"<{name}>", diagnostic.Message);
        Assert.Equal(new SourceLocation("", 1, 1), diagnostic.Location);
    }

    [Fact]
    public void Parse_DocumentTypeDefinition_IsRefusedWithoutExpandingEntities()
    {
        const string billionLaughs = """
            <?xml version="1.0"?>
            <!DOCTYPE fetch [
              <!ENTITY a "aaaaaaaaaa">
              <!ENTITY b "&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;">
              <!ENTITY c "&b;&b;&b;&b;&b;&b;&b;&b;&b;&b;">
            ]>
            <fetch><entity name="&c;" /></fetch>
            """;

        var document = FetchXmlDocument.Parse(billionLaughs);

        Assert.Equal(FetchXmlDocumentKind.Malformed, document.Kind);
        var diagnostic = Assert.Single(document.Diagnostics);
        Assert.Equal(QueryDiagnosticCodes.NotSupported, diagnostic.Code);
        Assert.Equal(new SourceLocation("", 2, 1), diagnostic.Location);
    }

    [Theory]
    [InlineData("<!-- <!DOCTYPE fetch> --><fetch><entity></fetch>")]
    [InlineData("<fetch><![CDATA[<!DOCTYPE x>]]><entity></fetch>")]
    [InlineData("<fetch><!DOCTYPE x></fetch>")]
    public void Parse_DoctypeTextThatIsNotADeclaration_IsASyntaxError(string text)
    {
        var document = FetchXmlDocument.Parse(text);

        Assert.Equal(QueryDiagnosticCodes.InvalidSyntax, Assert.Single(document.Diagnostics).Code);
    }

    [Fact]
    public void Parse_DtdAfterDeclarationAndComment_IsRefused()
    {
        var document = FetchXmlDocument.Parse("<?xml version=\"1.0\"?>\n<!-- note -->\n<!DOCTYPE fetch>\n<fetch />");

        var diagnostic = Assert.Single(document.Diagnostics);
        Assert.Equal(QueryDiagnosticCodes.NotSupported, diagnostic.Code);
        Assert.Equal(new SourceLocation("", 3, 1), diagnostic.Location);
    }

    [Theory]
    [InlineData("<!-- note -->")]
    [InlineData("<?xml version=\"1.0\"?>")]
    [InlineData("<?xml version=\"1.0\"?>\n<!-- <!DOCTYPE fetch> -->\n")]
    [InlineData("<?pi data?>")]
    public void Parse_NoRootElement_IsASyntaxErrorNotADtd(string text)
    {
        var document = FetchXmlDocument.Parse(text);

        Assert.Equal(FetchXmlDocumentKind.Malformed, document.Kind);
        Assert.Equal(QueryDiagnosticCodes.InvalidSyntax, Assert.Single(document.Diagnostics).Code);
    }

    [Fact]
    public void Parse_DtdPosition_CountsEveryKindOfLineBreak()
    {
        var document = FetchXmlDocument.Parse("<!-- a -->\r\n<!-- b -->\r<!-- c -->\n  <!DOCTYPE fetch><fetch />", new FetchXmlReadOptions { StartLine = 10, StartColumn = 5 });

        Assert.Equal(new SourceLocation("", 13, 3), Assert.Single(document.Diagnostics).Location);
    }

    [Fact]
    public void Parse_ExternalEntity_IsNeverLoaded()
    {
        var document = FetchXmlDocument.Parse("<!DOCTYPE fetch SYSTEM \"file:///etc/passwd\"><fetch />");

        Assert.Equal(QueryDiagnosticCodes.NotSupported, Assert.Single(document.Diagnostics).Code);
    }

    [Fact]
    public void Parse_OverTheLimit_IsNotRead()
    {
        var text = "<fetch>" + new string(' ', 100) + "</fetch>";

        var document = FetchXmlDocument.Parse(text, new FetchXmlReadOptions { MaxLength = 50 });

        Assert.Equal(FetchXmlDocumentKind.Malformed, document.Kind);
        var diagnostic = Assert.Single(document.Diagnostics);
        Assert.Equal(QueryDiagnosticCodes.LimitExceeded, diagnostic.Code);
        Assert.Equal(FetchXmlDocumentKind.WellFormed, FetchXmlDocument.Parse(text).Kind);
    }

    [Theory]
    [InlineData(" <fetch />")]
    [InlineData("  ")]
    public void Parse_OverTheLimit_IsRefusedBeforeLookingForWhitespace(string tail)
    {
        var document = FetchXmlDocument.Parse(new string(' ', 100) + tail, new FetchXmlReadOptions { MaxLength = 50 });

        Assert.Equal(FetchXmlDocumentKind.Malformed, document.Kind);
        Assert.Equal(QueryDiagnosticCodes.LimitExceeded, Assert.Single(document.Diagnostics).Code);
    }

    [Theory]
    [InlineData(256, FetchXmlDocumentKind.WellFormed)]
    [InlineData(257, FetchXmlDocumentKind.Malformed)]
    public void Parse_NestingDepth_IsLimited(int levels, FetchXmlDocumentKind kind)
    {
        var document = FetchXmlDocument.Parse(Nested(levels));

        Assert.Equal(kind, document.Kind);
        if (kind == FetchXmlDocumentKind.Malformed)
        {
            var diagnostic = Assert.Single(document.Diagnostics);
            Assert.Equal(QueryDiagnosticCodes.LimitExceeded, diagnostic.Code);
            Assert.Equal(new SourceLocation("", 1, 7 + 8 * 255 + 1), diagnostic.Location); // the <filter> at level 257
        }
    }

    [Fact]
    public void Parse_HostileNesting_IsRefusedQuickly()
    {
        // Loading XML takes time that grows with the square of its depth: 100,000 levels took over a minute.
        var text = Nested(100_000);
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        var document = FetchXmlDocument.Parse(text, new FetchXmlReadOptions { MaxLength = text.Length });

        Assert.Equal(QueryDiagnosticCodes.LimitExceeded, Assert.Single(document.Diagnostics).Code);
        Assert.InRange(stopwatch.ElapsedMilliseconds, 0, 5_000);
    }

    [Fact]
    public void FromElement_DeepNesting_DoesNotExhaustTheStack()
    {
        const int depth = 20_000;
        var fetch = new XElement("fetch");
        var innermost = fetch;
        for (var i = 0; i < depth; i++) { var filter = new XElement("filter"); innermost.Add(filter); innermost = filter; }

        var document = FetchXmlDocument.FromElement(fetch);

        var element = document.Root!;
        var levels = 0;
        while (element.Children.Count > 0) { element = element.Children[0]; levels++; }
        Assert.Equal(depth, levels);
    }

    /// <summary>A <c>&lt;fetch&gt;</c> with filters inside it, <paramref name="levels"/> elements deep in all.</summary>
    private static string Nested(int levels) =>
        "<fetch>" + string.Concat(Enumerable.Repeat("<filter>", levels - 1)) + string.Concat(Enumerable.Repeat("</filter>", levels - 1)) + "</fetch>";

    [Fact]
    public void Parse_Positions_PointAtElementsAndAttributeNames()
    {
        var root = FetchXmlDocument.Parse("<fetch>\n  <entity name=\"account\">\r\n\t<attribute   name=\"name\" />\n  </entity>\n</fetch>", new FetchXmlReadOptions { FilePath = "q.xml" }).Root!;
        var entity = root.Children[0];
        var attribute = entity.Children[0];

        Assert.Equal(new SourceLocation("q.xml", 1, 1), root.Location);
        Assert.Equal(new SourceLocation("q.xml", 2, 3), entity.Location);
        Assert.Equal(new SourceLocation("q.xml", 2, 11), entity.FindAttribute("name")!.Location);
        Assert.Equal(new SourceLocation("q.xml", 3, 2), attribute.Location);
        Assert.Equal(new SourceLocation("q.xml", 3, 15), attribute.FindAttribute("name")!.Location);
    }

    [Fact]
    public void Parse_StartPosition_MovesPositionsIntoTheFile()
    {
        // As if the text were a CDATA section that starts at line 20, column 15 of a saved query file.
        var options = new FetchXmlReadOptions { FilePath = "view.xml", StartLine = 20, StartColumn = 15 };

        var root = FetchXmlDocument.Parse("<fetch>\n  <entity name=\"account\" />\n</fetch>", options).Root!;
        var broken = FetchXmlDocument.Parse("<fetch><entity></fetch>", options);

        Assert.Equal(new SourceLocation("view.xml", 20, 15), root.Location); // first line: shifted by the start column
        Assert.Equal(new SourceLocation("view.xml", 21, 3), root.Children[0].Location); // later lines: column as is
        Assert.Equal(new SourceLocation("view.xml", 20, 32), Assert.Single(broken.Diagnostics).Location);
    }

    [Fact]
    public void FromElement_KeepsTheFilesPositions()
    {
        var file = XDocument.Load(ViewFile, LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace);
        var fetch = file.Descendants("fetchxml").Single().Element("fetch")!;

        var document = FetchXmlDocument.FromElement(fetch, new FetchXmlReadOptions { FilePath = ViewFile });

        Assert.Equal(FetchXmlDocumentKind.WellFormed, document.Kind);
        var root = document.Root!;
        Assert.Equal(new SourceLocation(ViewFile, 20, 7), root.Location);
        var condition = root.Children[0].Children.Single(child => child.Name == "filter").Children[0];
        Assert.Equal("condition", condition.Name);
        Assert.Equal(new SourceLocation(ViewFile, 27, 13), condition.Location);
        Assert.Equal(new SourceLocation(ViewFile, 27, 46), condition.FindAttribute("operator")!.Location);
    }

    [Fact]
    public void FromElement_IsASnapshot()
    {
        var fetch = XElement.Parse("<fetch><entity name=\"account\" /></fetch>");
        var document = FetchXmlDocument.FromElement(fetch);

        fetch.Element("entity")!.SetAttributeValue("name", "contact");
        fetch.Add(new XElement("entity"));

        Assert.Equal("account", Assert.Single(document.Root!.Children).FindAttribute("name")!.Value);
        Assert.False(document.Root.Children is IList<FetchXmlElement> { IsReadOnly: false });
        Assert.False(document.Root.Children[0].Attributes is IList<FetchXmlAttribute> { IsReadOnly: false });
    }

    [Fact]
    public void FromElement_WithoutLineInformation_HasNoPositions()
    {
        var document = FetchXmlDocument.FromElement(new XElement("fetch", new XElement("entity", new XAttribute("name", "account"))));

        Assert.Null(document.Root!.Location);
        Assert.Null(document.Root.Children[0].FindAttribute("name")!.Location);
    }

    [Fact]
    public void FromElement_OtherElement_IsMalformed()
    {
        var document = FetchXmlDocument.FromElement(new XElement("fetchxml"));

        Assert.Equal(QueryDiagnosticCodes.InvalidSyntax, Assert.Single(document.Diagnostics).Code);
    }

    [Fact]
    public void Parse_MutatedQueries_NeverThrowAndAlwaysExplainAFailure()
    {
        var original = XDocument.Load(ViewFile).Descendants("fetch").Single().ToString(SaveOptions.DisableFormatting);
        const string alphabet = "<>/=\"'&;![]{}0 \n-abcfhinoty";
        var random = new Random(20261202); // fixed seed: the same inputs on every run

        for (var round = 0; round < 2000; round++)
        {
            var chars = original.ToCharArray().ToList();
            for (var edits = random.Next(1, 6); edits > 0; edits--)
            {
                var at = random.Next(chars.Count);
                switch (random.Next(3))
                {
                    case 0: chars.RemoveAt(at); break;
                    case 1: chars.Insert(at, alphabet[random.Next(alphabet.Length)]); break;
                    default: chars[at] = alphabet[random.Next(alphabet.Length)]; break;
                }
            }
            var text = new string(chars.ToArray());

            var document = FetchXmlDocument.Parse(text);

            if (document.Kind is FetchXmlDocumentKind.WellFormed or FetchXmlDocumentKind.Templated)
            {
                Assert.NotNull(document.Root);
                Assert.Empty(document.Diagnostics);
            }
            else
            {
                Assert.Null(document.Root);
                var diagnostic = Assert.Single(document.Diagnostics);
                Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
                Assert.NotNull(diagnostic.Location);
                Assert.InRange(diagnostic.Location!.Line, 1, text.Count(c => c == '\n') + 1);
            }
        }
    }

    [Fact]
    public void Diagnostic_ToString_LooksLikeACompilerMessage()
    {
        var located = new Diagnostic("TXQ001", DiagnosticSeverity.Error, "Broken.", new SourceLocation("q.xml", 3, 7));
        var unlocated = new Diagnostic("TXQ001", DiagnosticSeverity.Warning, "Broken.");

        Assert.Equal("q.xml(3,7): TXQ001 Error: Broken.", located.ToString());
        Assert.Equal("TXQ001 Warning: Broken.", unlocated.ToString());
    }

    [Fact]
    public void SharedQueryCodes_AreUniqueAndInTheReadingRange()
    {
        var codes = typeof(QueryDiagnosticCodes).GetFields().Select(field => (string)field.GetRawConstantValue()!).ToList();

        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.All(codes, code => Assert.InRange(int.Parse(code.Substring(3)), 1, 19));
    }

    [Fact]
    public void QueryPackage_ReferencesOnlyTheBaseLibraryAndTheMetadataCore()
    {
        var references = typeof(FetchXmlDocument).Assembly.GetReferencedAssemblies().Select(name => name.Name).ToList();

        Assert.Same(typeof(QueryDiagnosticCodes).Assembly, typeof(FetchXmlDocument).Assembly);
        Assert.All(references, name => Assert.True(name is "netstandard" or "TALXIS.Platform.Metadata",
            $"TALXIS.Platform.Metadata.Query references {name}; it may depend only on the base library and the metadata core."));
    }
}
