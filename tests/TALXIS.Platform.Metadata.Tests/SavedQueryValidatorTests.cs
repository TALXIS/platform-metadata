using System.Xml.Linq;
using TALXIS.Platform.Metadata.Query;
using TALXIS.Platform.Metadata.Query.FetchXml;
using TALXIS.Platform.Metadata.Validation;

namespace TALXIS.Platform.Metadata.Tests;

/// <summary>
/// Workspace validation checks a saved query's FetchXML with <see cref="FetchXmlSyntaxValidator"/> instead of
/// <c>Fetch.xsd</c>: findings carry TXQ codes and positions in the view file, and are reported once.
/// </summary>
public class SavedQueryValidatorTests
{
    private const string BadOperator = """<fetch><entity name="a"><filter><condition attribute="b" operator="equals" value="1" /></filter></entity></fetch>""";

    private static string View(string fetchXmlContent) => "<savedqueries>\n  <savedquery>\n    <fetchxml>" + fetchXmlContent + "</fetchxml>\n  </savedquery>\n</savedqueries>";

    private static IReadOnlyList<ValidationResult> Validate(string view) =>
        new SavedQueryValidator().ValidateXml(XDocument.Parse(view, LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace), "view.xml");

    private static int ColumnOf(string view, string needle)
    {
        var index = view.IndexOf(needle, StringComparison.Ordinal);
        return index - view.LastIndexOf('\n', index);
    }

    [Theory]
    [InlineData("element", BadOperator)]
    [InlineData("cdata", "<![CDATA[" + BadOperator + "]]>")]
    [InlineData("element on its own line", "\n      " + BadOperator + "\n    ")]
    [InlineData("cdata on its own line", "\n      <![CDATA[" + BadOperator + "]]>\n    ")]
    public void Mistake_InEveryEncoding_PointsAtItsLineAndColumnInTheView(string encoding, string content)
    {
        var view = View(content);

        var finding = Assert.Single(Validate(view));

        Assert.Equal(FetchXmlDiagnosticCodes.UnknownOperator, finding.Code);
        Assert.Equal(ValidationSeverity.Error, finding.Severity);
        Assert.Equal(ValidationStage.Query, finding.Stage);
        Assert.Equal("view.xml", finding.FilePath);
        var line = view.Substring(0, view.IndexOf("operator=", StringComparison.Ordinal)).Count(c => c == '\n') + 1;
        Assert.True(line == finding.Line && ColumnOf(view, "operator=") == finding.Column, $"{encoding}: {finding.Line},{finding.Column}");
    }

    [Theory]
    [InlineData("split after <fetch>", "<![CDATA[<fetch>]]><![CDATA[" + "<entity name=\"a\"><filter><condition attribute=\"b\" operator=\"equals\" /></filter></entity></fetch>]]>")]
    [InlineData("comment with a line break between sections", "<![CDATA[<fetch>]]><!-- a\n b --><![CDATA[" + "<entity name=\"a\"><filter><condition attribute=\"b\" operator=\"equals\" /></filter></entity></fetch>]]>")]
    [InlineData("line break inside a later section", "<![CDATA[<fetch>]]>\n      <![CDATA[<entity name=\"a\">\n<filter><condition attribute=\"b\" operator=\"equals\" /></filter></entity></fetch>]]>")]
    public void Mistake_InOneOfSeveralCDataSections_PointsAtItsLineAndColumnInTheView(string layout, string content)
    {
        var view = View(content);

        var finding = Assert.Single(Validate(view));

        Assert.Equal(FetchXmlDiagnosticCodes.UnknownOperator, finding.Code);
        var line = view.Substring(0, view.IndexOf("operator=", StringComparison.Ordinal)).Count(c => c == '\n') + 1;
        Assert.True(line == finding.Line && ColumnOf(view, "operator=") == finding.Column, $"{layout}: {finding.Line},{finding.Column}");
    }

    [Theory]
    [InlineData("garbage<fetch><entity name=\"a\" /></fetch>", "garbage")]
    [InlineData("<fetch><entity name=\"a\" /></fetch>garbage", "garbage")]
    [InlineData("<fetch><entity name=\"a\" /></fetch><![CDATA[x]]>", "x]]>")]
    [InlineData("<fetch><entity name=\"a\" /></fetch><fetch><entity name=\"b\" /></fetch>", "<fetch><entity name=\"b\"")]
    public void ContentNextToTheNestedQuery_IsReportedAsInvalidSyntax(string content, string at)
    {
        var view = View(content);

        var finding = Assert.Single(Validate(view));

        Assert.Equal(QueryDiagnosticCodes.InvalidSyntax, finding.Code);
        Assert.Equal(ValidationSeverity.Error, finding.Severity);
        Assert.Equal(3, finding.Line);
        Assert.Equal(ColumnOf(view, at), finding.Column);
    }

    // A stray character left by a hand edit, as found in real view files.
    [Theory]
    [InlineData("element", "\n      <fetch>\n        <entity name=\"a\">\n=          <attribute name=\"b\" /></entity>\n      </fetch>\n    ")]
    [InlineData("cdata", "<![CDATA[\n      <fetch>\n        <entity name=\"a\">\n=          <attribute name=\"b\" /></entity>\n      </fetch>]]>")]
    public void StrayCharacterInTheQuery_PointsAtItsLineInTheView(string encoding, string content)
    {
        var view = View(content);

        var finding = Assert.Single(Validate(view));

        Assert.Equal(FetchXmlDiagnosticCodes.UnexpectedText, finding.Code);
        Assert.Contains("contains the text '='", finding.Message);
        var line = view.Substring(0, view.IndexOf("\n=", StringComparison.Ordinal)).Count(c => c == '\n') + 2;
        Assert.True(line == finding.Line && finding.Column == 1, $"{encoding}: {finding.Line},{finding.Column}");
    }

    [Fact]
    public void WhitespaceBetweenCDataSections_IsPartOfTheQuery()
    {
        using var workspace = SavedQueryFetchXmlTests.TempWorkspace.WithFetchXml("""<![CDATA[<fetch><entity]]> <![CDATA[name="a" /></fetch>]]>""");

        Assert.Empty(new SavedQueryValidator().ValidateFile(workspace.View));
    }

    [Fact]
    public void ManyMistakesInOneCDataSection_AreAllMovedToTheirColumnQuickly()
    {
        const int Count = 100_000;
        var query = "<fetch><entity name=\"a\">" + string.Concat(Enumerable.Repeat("<filtr/>", Count)) + "</entity></fetch>";
        var view = View("<![CDATA[" + query + "]]>");

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var findings = Validate(view);
        stopwatch.Stop();

        // Under a second when each move is a lookup; minutes when each rescans the section from its start.
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(30), $"Took {stopwatch.Elapsed}.");
        Assert.Equal(Count, findings.Count);
        Assert.All(findings, finding => Assert.Equal(3, finding.Line));
        Assert.Equal(view.LastIndexOf("<filtr/>", StringComparison.Ordinal) - view.LastIndexOf('\n', view.LastIndexOf("<filtr/>", StringComparison.Ordinal)), findings[findings.Count - 1].Column);
    }

    [Fact]
    public void SecondElementInFetchXml_IsReportedOnceByTheQueryCheck()
    {
        using var workspace = SavedQueryFetchXmlTests.TempWorkspace.WithFetchXml("""<fetch><entity name="a" /></fetch><fetch><entity name="b" /></fetch>""");

        var findings = new WorkspaceValidator().ValidateDirectory(workspace.Path).Results
            .Where(r => r.FilePath != null && Path.GetFullPath(r.FilePath) == Path.GetFullPath(workspace.View))
            .ToList();

        var finding = Assert.Single(findings);
        Assert.Equal(QueryDiagnosticCodes.InvalidSyntax, finding.Code);
        Assert.Equal(ValidationStage.Query, finding.Stage);
    }

    [Fact]
    public void CommentsAndIndentationNextToTheNestedQuery_AreAllowed()
    {
        Assert.Empty(Validate(View("\n      <!-- view -->\n      <fetch><entity name=\"a\" /></fetch>\n    ")));
    }

    [Fact]
    public void Mistake_InEscapedText_PointsAtItsLine()
    {
        var view = View("\n      " + BadOperator.Replace("<", "&lt;").Replace(">", "&gt;") + "\n    ");

        var finding = Assert.Single(Validate(view));

        Assert.Equal(FetchXmlDiagnosticCodes.UnknownOperator, finding.Code);
        Assert.Equal(4, finding.Line);
    }

    [Fact]
    public void MalformedText_IsReportedAsInvalidSyntax()
    {
        var finding = Assert.Single(Validate(View("<![CDATA[<fetch><entity name=\"a\">]]>")));

        Assert.Equal(QueryDiagnosticCodes.InvalidSyntax, finding.Code);
        Assert.Equal(ValidationSeverity.Error, finding.Severity);
        Assert.Equal(3, finding.Line);
    }

    [Fact]
    public void OtherRootElement_IsReportedAsInvalidSyntax()
    {
        var finding = Assert.Single(Validate(View("<query />")));

        Assert.Equal(QueryDiagnosticCodes.InvalidSyntax, finding.Code);
        Assert.Equal(3, finding.Line);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n    ")]
    public void EmptyFetchXml_IsSkipped(string content)
    {
        Assert.Empty(Validate(View(content)));
    }

    [Fact]
    public void EveryQueryOfTheFile_IsChecked()
    {
        var view = "<savedqueries>" +
            "<savedquery><fetchxml>" + BadOperator + "</fetchxml></savedquery>" +
            "<savedquery><fetchxml><fetch /></fetchxml></savedquery>" +
            "</savedqueries>";

        Assert.Equal(new[] { FetchXmlDiagnosticCodes.UnknownOperator, FetchXmlDiagnosticCodes.MissingElement }, Validate(view).Select(f => f.Code));
    }

    [Fact]
    public void OtherFiles_AreSkipped()
    {
        Assert.Empty(new SavedQueryValidator().ValidateXml(XDocument.Parse("<fetchxml><fetch /></fetchxml>")));
    }

    [Fact]
    public void WorkspaceValidation_ReportsAMistakeOnceWithItsQueryCode()
    {
        using var workspace = SavedQueryFetchXmlTests.TempWorkspace.WithFetchXml(
            """<fetch><entity name="lab_warehouseitem"><filter><condition attribute="statecode" operator="equals" value="0" /></filter></entity></fetch>""");

        var findings = new WorkspaceValidator().ValidateDirectory(workspace.Path).Results
            .Where(r => r.FilePath != null && Path.GetFullPath(r.FilePath) == Path.GetFullPath(workspace.View))
            .ToList();

        var finding = Assert.Single(findings);
        Assert.Equal(FetchXmlDiagnosticCodes.UnknownOperator, finding.Code);
        Assert.Equal(ValidationStage.Query, finding.Stage);
        Assert.StartsWith("[Query] ", finding.Message);
    }

    [Fact]
    public void SolutionValidation_ChecksSavedQueriesToo()
    {
        using var workspace = SavedQueryFetchXmlTests.TempWorkspace.WithFetchXml("<fetch />");

        var results = new SolutionValidator().Validate(workspace.Path).Results;

        Assert.Contains(results, r => r.Code == FetchXmlDiagnosticCodes.MissingElement && r.Stage == ValidationStage.Query);
    }

    // Fetch.xsd checked <fetchxml> before; every mistake it caught must still be reported.
    public static TheoryData<string> MistakesFetchXsdReported => new()
    {
        """<fetch><entity name="a"><filtr /></entity></fetch>""",
        """<fetch><entity name="a"><condition attribute="b" operator="null" /></entity></fetch>""",
        """<fetch><entity nmae="x" name="a" /></fetch>""",
        """<fetch><entity /></fetch>""",
        """<fetch><entity name="a"><attribute /></entity></fetch>""",
        """<fetch><entity name="a"><link-entity to="b" /></entity></fetch>""",
        """<fetch><entity name="a"><filter><condition attribute="b" /></filter></entity></fetch>""",
        """<fetch><entity name="a"><filter><condition attribute="b" operator="equals" /></filter></entity></fetch>""",
        """<fetch><entity name="a"><filter type="xor" /></entity></fetch>""",
        """<fetch><entity name="a"><order attribute="b" descending="maybe" /></entity></fetch>""",
        """<fetch count="ten"><entity name="a" /></fetch>""",
        """<fetch mapping="physical"><entity name="a" /></fetch>""",
        """<fetch output-format="json"><entity name="a" /></fetch>""",
        """<fetch aggregate="true"><entity name="a"><attribute name="b" alias="c" aggregate="median" /></entity></fetch>""",
        """<fetch aggregate="true"><entity name="a"><attribute name="b" alias="c" groupby="yes" /></entity></fetch>""",
        """<fetch aggregate="true"><entity name="a"><attribute name="b" alias="c" groupby="true" dategrouping="hour" /></entity></fetch>""",
        """<fetch><entity name="a"><attribute name="b" build="2.0" /></entity></fetch>""",
        """<fetch><entity name="a"><filter><condition attribute="b" operator="eq" uihidden="true" /></filter></entity></fetch>""",
        """<fetch><entity name="a">name</entity></fetch>""",
        """<fetch><entity name="a"><all-attributes><attribute name="b" /></all-attributes></entity></fetch>""",
    };

    [Theory]
    [MemberData(nameof(MistakesFetchXsdReported))]
    public void MistakeFetchXsdReported_IsStillReported(string fetchXml)
    {
        Assert.NotEmpty(new SchemaValidator().ValidateXml(XDocument.Parse(fetchXml, LoadOptions.SetLineInfo)).Where(r => r.Severity == ValidationSeverity.Error));

        Assert.NotEmpty(Validate(View(fetchXml)));
    }

    // Valid FetchXML that Fetch.xsd rejected, so views using it no longer fail validation.
    public static TheoryData<string> ValidQueriesFetchXsdRejected => new()
    {
        """<fetch top="1"><entity name="a"><filter><condition attribute="b" operator="gt" valueof="c" /></filter></entity></fetch>""",
        """<fetch><entity name="a"><filter><link-entity name="b" from="c" to="d" link-type="any" /></filter></entity></fetch>""",
        """<fetch latematerialize="true" options="ForceOrder" datasource="retained"><entity name="a" /></fetch>""",
    };

    [Theory]
    [MemberData(nameof(ValidQueriesFetchXsdRejected))]
    public void ValidQueryFetchXsdRejected_HasNoFindings(string fetchXml)
    {
        Assert.NotEmpty(new SchemaValidator().ValidateXml(XDocument.Parse(fetchXml, LoadOptions.SetLineInfo)));

        Assert.Empty(Validate(View(fetchXml)));
    }
}
