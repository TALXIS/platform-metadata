using System.Xml.Linq;
using TALXIS.Platform.Metadata.Query.FetchXml;
using TALXIS.Platform.Metadata.Validation;

namespace TALXIS.Platform.Metadata.Tests;

public class FetchXmlSyntaxValidatorTests
{
    public static TheoryData<string, string> ValidQueries => new()
    {
        {
            "view as SolutionPackager writes it",
            """
            <fetch version="1.0" output-format="xml-platform" mapping="logical" distinct="false">
              <entity name="account">
                <attribute name="name" />
                <attribute name="accountid" />
                <order attribute="name" descending="false" />
                <filter type="and">
                  <condition attribute="statecode" operator="eq" value="0" />
                </filter>
                <link-entity name="contact" from="contactid" to="primarycontactid" visible="false" link-type="outer" alias="a">
                  <attribute name="emailaddress1" />
                </link-entity>
              </entity>
            </fetch>
            """
        },
        {
            "attributes Dataverse writes into views",
            """
            <fetch version="1.0" mapping="logical" savedqueryid="x" userqueryid="y" utc-offset="" min-active-row-version="false">
              <entity name="account" enableprefiltering="1" prefilterparametername="CRM_Filtered">
                <attribute name="name" build="1.504021" addedby="x" />
                <filter type="and" isquickfindfields="1" overridequickfindrecordlimitenabled="1">
                  <condition column="name" attribute="name" operator="like" value="{0}" uiname="Name" uitype="account" uihidden="0" />
                </filter>
                <link-entity name="contact" from="contactid" to="primarycontactid" intersect="true" enableprefiltering="0" />
              </entity>
            </fetch>
            """
        },
        {
            "options of current Dataverse",
            """
            <fetch top="50" no-lock="true" latematerialize="true" useraworderby="false" datasource="retained" options="ForceOrder,LoopJoin">
              <entity name="account">
                <all-attributes />
                <filter type="or" hint="union">
                  <condition attribute="creditlimit" operator="gt" valueof="revenue" />
                  <condition attribute="industrycode" operator="in">
                    <value>1</value>
                    <value uiname="x" uitype="y">2</value>
                  </condition>
                  <link-entity name="contact" from="parentcustomerid" to="accountid" link-type="any">
                    <filter>
                      <condition attribute="statecode" operator="eq" value="0" />
                    </filter>
                  </link-entity>
                  <link-entity name="task" from="regardingobjectid" to="accountid" link-type="not all" />
                </filter>
                <link-entity name="contact" from="parentcustomerid" to="accountid" link-type="matchfirstrowusingcrossapply" />
              </entity>
            </fetch>
            """
        },
        {
            "aggregate query",
            """
            <fetch aggregate="true" aggregatelimit="1000">
              <entity name="opportunity">
                <attribute name="estimatedvalue" alias="total" aggregate="sum" />
                <attribute name="opportunityid" alias="n" aggregate="countcolumn" distinct="true" />
                <attribute name="createdon" alias="month" groupby="true" dategrouping="month" usertimezone="false" />
                <order alias="total" descending="true" />
              </entity>
            </fetch>
            """
        },
        {
            "paging",
            """<fetch count=" 50 " page="+2" paging-cookie="&lt;cookie /&gt;" returntotalrecordcount="true"><entity name="account" /></fetch>"""
        },
        {
            "report view ordering on fetch",
            """<fetch><entity name="account" /><order attribute="name" /></fetch>"""
        },
    };

    [Theory]
    [MemberData(nameof(ValidQueries))]
    public void Validate_ValidQuery_HasNoProblems(string name, string fetchXml)
    {
        var document = FetchXmlDocument.Parse(fetchXml);
        Assert.Empty(document.Diagnostics);

        var problems = FetchXmlSyntaxValidator.Validate(document);

        Assert.True(problems.Count == 0, $"{name}: {string.Join(" | ", problems)}");
    }

    public static TheoryData<string, string, string, string> Mistakes => new()
    {
        // name, query, code, text the problem points at
        { "misspelled element", """<fetch><entity name="a"><filtr type="and" /></entity></fetch>""", FetchXmlDiagnosticCodes.UnexpectedElement, "<filtr" },
        { "element in the wrong place", """<fetch><entity name="a"><condition attribute="b" operator="null" /></entity></fetch>""", FetchXmlDiagnosticCodes.UnexpectedElement, "<condition" },
        { "second entity", """<fetch><entity name="a" /><entity name="b" /></fetch>""", FetchXmlDiagnosticCodes.UnexpectedElement, "<entity name=\"b\"" },
        { "child of an empty element", """<fetch><entity name="a"><attribute name="b"><value>1</value></attribute></entity></fetch>""", FetchXmlDiagnosticCodes.UnexpectedElement, "<value" },
        { "element in another namespace", """<fetch xmlns:x="urn:x"><entity name="a"><x:filter /></entity></fetch>""", FetchXmlDiagnosticCodes.UnexpectedElement, "<x:filter" },
        { "misspelled attribute", """<fetch><entity nmae="x" name="a" /></fetch>""", FetchXmlDiagnosticCodes.UnknownAttribute, "nmae" },
        { "attribute of another element", """<fetch><entity name="a" link-type="inner" /></fetch>""", FetchXmlDiagnosticCodes.UnknownAttribute, "link-type" },
        { "entity without name", """<fetch><entity /></fetch>""", FetchXmlDiagnosticCodes.MissingAttribute, "<entity" },
        { "link-entity without name", """<fetch><entity name="a"><link-entity from="b" to="c" /></entity></fetch>""", FetchXmlDiagnosticCodes.MissingAttribute, "<link-entity" },
        { "attribute without name", """<fetch><entity name="a"><attribute /></entity></fetch>""", FetchXmlDiagnosticCodes.MissingAttribute, "<attribute" },
        { "condition without operator", """<fetch><entity name="a"><filter><condition attribute="b" value="1" /></filter></entity></fetch>""", FetchXmlDiagnosticCodes.MissingAttribute, "<condition" },
        { "condition without attribute", """<fetch><entity name="a"><filter><condition operator="eq" value="1" /></filter></entity></fetch>""", FetchXmlDiagnosticCodes.MissingAttribute, "<condition" },
        { "order without attribute or alias", """<fetch><entity name="a"><order descending="true" /></entity></fetch>""", FetchXmlDiagnosticCodes.MissingAttribute, "<order" },
        { "invalid link type", """<fetch><entity name="a"><link-entity name="b" link-type="left" /></entity></fetch>""", FetchXmlDiagnosticCodes.InvalidAttributeValue, "link-type" },
        { "invalid filter type", """<fetch><entity name="a"><filter type="xor" /></entity></fetch>""", FetchXmlDiagnosticCodes.InvalidAttributeValue, "type" },
        { "invalid boolean", """<fetch><entity name="a"><order attribute="b" descending="maybe" /></entity></fetch>""", FetchXmlDiagnosticCodes.InvalidAttributeValue, "descending" },
        { "boolean in another case", """<fetch distinct="True"><entity name="a" /></fetch>""", FetchXmlDiagnosticCodes.InvalidAttributeValue, "distinct" },
        { "invalid number", """<fetch count="ten"><entity name="a" /></fetch>""", FetchXmlDiagnosticCodes.InvalidAttributeValue, "count" },
        { "empty number", """<fetch top=""><entity name="a" /></fetch>""", FetchXmlDiagnosticCodes.InvalidAttributeValue, "top" },
        { "decimal number", """<fetch page="1.5"><entity name="a" /></fetch>""", FetchXmlDiagnosticCodes.InvalidAttributeValue, "page" },
        { "invalid aggregate", """<fetch aggregate="true"><entity name="a"><attribute name="b" alias="c" aggregate="median" /></entity></fetch>""", FetchXmlDiagnosticCodes.InvalidAttributeValue, "aggregate=\"median\"" },
        { "invalid date grouping", """<fetch aggregate="true"><entity name="a"><attribute name="b" alias="c" groupby="true" dategrouping="hour" /></entity></fetch>""", FetchXmlDiagnosticCodes.InvalidAttributeValue, "dategrouping" },
        { "unknown operator", """<fetch><entity name="a"><filter><condition attribute="b" operator="equals" value="1" /></filter></entity></fetch>""", FetchXmlDiagnosticCodes.UnknownOperator, "operator" },
        { "operator in another case", """<fetch><entity name="a"><filter><condition attribute="b" operator="EQ" value="1" /></filter></entity></fetch>""", FetchXmlDiagnosticCodes.UnknownOperator, "operator" },
        { "text in an element", """<fetch><entity name="a">name</entity></fetch>""", FetchXmlDiagnosticCodes.UnexpectedText, "<entity" },
        { "fetch without entity", """<fetch top="1" />""", FetchXmlDiagnosticCodes.MissingElement, "<fetch" },
    };

    [Theory]
    [MemberData(nameof(Mistakes))]
    public void Validate_Mistake_IsReportedWithItsCodeAndPosition(string name, string fetchXml, string code, string at)
    {
        var problems = FetchXmlSyntaxValidator.Validate(FetchXmlDocument.Parse(fetchXml, new FetchXmlReadOptions { FilePath = "q.xml" }));

        var problem = Assert.Single(problems);
        Assert.True(problem.Code == code, $"{name}: expected {code}, got {problem}");
        Assert.Equal(DiagnosticSeverity.Error, problem.Severity);
        Assert.Equal(new SourceLocation("q.xml", 1, fetchXml.IndexOf(at, StringComparison.Ordinal) + 1), problem.Location);
    }

    [Fact]
    public void Validate_UnexpectedElement_DoesNotCheckItsContent()
    {
        var document = FetchXmlDocument.Parse("""<fetch><entity name="a"><filtr nmae="x"><condition /></filtr></entity></fetch>""");

        var problem = Assert.Single(FetchXmlSyntaxValidator.Validate(document));

        Assert.Equal(FetchXmlDiagnosticCodes.UnexpectedElement, problem.Code);
        Assert.Contains("<filtr> is not a FetchXML element", problem.Message);
        Assert.Contains("<all-attributes>, <attribute>, <filter>, <link-entity> or <order>", problem.Message);
    }

    [Fact]
    public void Validate_SeveralMistakes_AreAllReportedInDocumentOrder()
    {
        var document = FetchXmlDocument.Parse("""
            <fetch count="x">
              <entity>
                <filter type="xor">
                  <condition attribute="a" operator="equals" />
                </filter>
              </entity>
            </fetch>
            """);

        var problems = FetchXmlSyntaxValidator.Validate(document);

        Assert.Equal(
            new[] { FetchXmlDiagnosticCodes.InvalidAttributeValue, FetchXmlDiagnosticCodes.MissingAttribute, FetchXmlDiagnosticCodes.InvalidAttributeValue, FetchXmlDiagnosticCodes.UnknownOperator },
            problems.Select(problem => problem.Code));
        Assert.Equal(new[] { 1, 2, 3, 4 }, problems.Select(problem => problem.Location!.Line));
    }

    [Fact]
    public void Validate_PlaceholderValues_AreNotChecked()
    {
        var document = FetchXmlDocument.Parse("""<fetch count="{0}"><entity name="a"><filter><condition attribute="b" operator="{1}" value="{2}" /></filter></entity></fetch>""");
        Assert.Equal(FetchXmlDocumentKind.Templated, document.Kind);

        Assert.Empty(FetchXmlSyntaxValidator.Validate(document));
    }

    [Theory]
    [InlineData("<fetch>")]
    [InlineData("")]
    [InlineData("<query />")]
    public void Validate_DocumentThatWasNotRead_HasNoFurtherProblems(string text)
    {
        var document = FetchXmlDocument.Parse(text);
        Assert.Null(document.Root);

        Assert.Empty(FetchXmlSyntaxValidator.Validate(document));
    }

    [Fact]
    public void Validate_DeeplyNestedFilters_DoesNotOverflowTheStack()
    {
        var innermost = new XElement("filter", new XElement("condition", new XAttribute("attribute", "a"), new XAttribute("operator", "nope")));
        var filter = innermost;
        for (var i = 0; i < 100_000; i++) filter = new XElement("filter", filter);
        var fetch = new XElement("fetch", new XElement("entity", new XAttribute("name", "a"), filter));

        var problem = Assert.Single(FetchXmlSyntaxValidator.Validate(FetchXmlDocument.FromElement(fetch)));

        Assert.Equal(FetchXmlDiagnosticCodes.UnknownOperator, problem.Code);
    }

    [Fact]
    public void Validate_EveryOperatorOfTheSchemaDataverseShips_IsAccepted()
    {
        using var stream = SchemaResourceLoader.OpenSchema("Fetch.xsd");
        XNamespace xs = "http://www.w3.org/2001/XMLSchema";
        var operators = XDocument.Load(stream).Descendants(xs + "simpleType")
            .Single(type => (string?)type.Attribute("name") == "operator")
            .Descendants(xs + "enumeration").Select(value => (string)value.Attribute("value")!).ToList();
        Assert.True(operators.Count > 80);

        foreach (var name in operators)
        {
            var document = FetchXmlDocument.Parse($"""<fetch><entity name="a"><filter><condition attribute="b" operator="{name}" /></filter></entity></fetch>""");
            Assert.True(FetchXmlSyntaxValidator.Validate(document).Count == 0, name);
        }
    }

    [Fact]
    public void FetchXmlCodes_AreUniqueAndInTheVocabularyRange()
    {
        var codes = typeof(FetchXmlDiagnosticCodes).GetFields().Select(field => (string)field.GetRawConstantValue()!).ToList();

        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.All(codes, code => Assert.InRange(int.Parse(code.Substring(3)), 20, 99));
    }
}
