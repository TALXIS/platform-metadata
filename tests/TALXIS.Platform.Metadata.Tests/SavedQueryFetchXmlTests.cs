using System.Xml.Linq;
using TALXIS.Platform.Metadata.Serialization.Xml;

namespace TALXIS.Platform.Metadata.Tests;

/// <summary>
/// A saved query's <c>&lt;fetchxml&gt;</c> and <c>&lt;layoutxml&gt;</c> hold an XML document as nested markup (what
/// SolutionPackager and the TALXIS templates write), as CDATA, or as escaped text. The reader exposes the document in
/// every encoding; the writer keeps the file's encoding and leaves unchanged values alone.
/// </summary>
public class SavedQueryFetchXmlTests
{
    private const string Fetch =
        "<fetch version=\"1.0\" mapping=\"logical\"><entity name=\"lab_warehouseitem\"><attribute name=\"lab_name\" />" +
        "<filter type=\"and\"><condition attribute=\"statecode\" operator=\"eq\" value=\"0\" /></filter></entity></fetch>";

    private const string ChangedFetch =
        "<fetch version=\"1.0\" mapping=\"logical\"><entity name=\"lab_warehouseitem\"><attribute name=\"lab_name\" />" +
        "<filter type=\"and\"><condition attribute=\"statecode\" operator=\"eq\" value=\"1\" /></filter></entity></fetch>";

    internal static readonly string FixturePath = Path.Combine(AppContext.BaseDirectory, "TestData", "SavedQueryWorkspace");
    internal static readonly string ViewPath = Path.Combine("Entities", "lab_warehouseitem", "SavedQueries", "{bb01fb09-4170-4450-a3d5-5e320048ecb2}.xml");

    public static TheoryData<string, string> AllEncodings => new()
    {
        { "element", Fetch },
        { "cdata", $"<![CDATA[{Fetch}]]>" },
        { "text", EscapeText(Fetch) },
    };

    [Fact]
    public void Reader_TemplateView_ExposesNestedMarkup()
    {
        var view = Assert.Single(new XmlWorkspaceReader().Load(FixturePath).GetComponents(SolutionComponentTypes.SavedQuery));

        var fetch = XElement.Parse(view.FetchXml!);
        Assert.Equal("eq", fetch.Descendants("condition").Single().Attribute("operator")?.Value);
        Assert.Contains("\n        <entity name=\"lab_warehouseitem\">", view.FetchXml); // the file's own indentation

        var grid = XElement.Parse(view.LayoutXml!);
        Assert.Equal("grid", grid.Name.LocalName);
        Assert.Equal(2, grid.Descendants("cell").Count());
    }

    [Theory]
    [MemberData(nameof(AllEncodings))]
    public void Reader_EveryEncoding_ReturnsTheSameQuery(string encoding, string content)
    {
        using var workspace = TempWorkspace.WithFetchXml(content);

        Assert.True(Fetch == LoadView(workspace.Path).FetchXml, encoding);
    }

    public static TheoryData<string, string> MultilineEncodings => new()
    {
        { "element", MultilineFetch },
        { "element-crlf", MultilineFetch.Replace("\n", "\r\n") },
        { "cdata", $"<![CDATA[{MultilineFetch}]]>" },
        { "text", EscapeText(MultilineFetch) },
    };

    private const string MultilineFetch =
        "<fetch version=\"1.0\" mapping=\"logical\">\n  <entity name=\"lab_warehouseitem\">\n    <attribute name=\"lab_name\" />\n  </entity>\n</fetch>";

    [Theory]
    [MemberData(nameof(MultilineEncodings))]
    public void Reader_MultilineQuery_HasLineFeedsOnEveryPlatformAndEncoding(string encoding, string content)
    {
        using var workspace = TempWorkspace.WithFetchXml(content);

        Assert.True(MultilineFetch == LoadView(workspace.Path).FetchXml, encoding);
    }

    [Theory]
    [InlineData("\n      <![CDATA[" + Fetch + "]]>\n    ", Fetch)]
    [InlineData("", "")]
    [InlineData("\n    ", "")]
    public void Reader_IgnoresIndentationAroundTheDocument(string content, string expected)
    {
        using var workspace = TempWorkspace.WithFetchXml(content);

        Assert.Equal(expected, LoadView(workspace.Path).FetchXml);
    }

    [Fact]
    public void Roundtrip_TemplateView_IsByteForByte()
    {
        using var output = new TempWorkspace();

        new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(FixturePath), output.Path);

        Assert.Equal(File.ReadAllBytes(Path.Combine(FixturePath, ViewPath)), File.ReadAllBytes(Path.Combine(output.Path, ViewPath)));
    }

    [Theory]
    [MemberData(nameof(AllEncodings))]
    public void Roundtrip_UnchangedQuery_IsByteForByteInEveryEncoding(string encoding, string content)
    {
        using var input = TempWorkspace.WithFetchXml(content);
        using var output = new TempWorkspace();

        new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(input.Path), output.Path);

        Assert.True(File.ReadAllBytes(input.View).SequenceEqual(File.ReadAllBytes(output.View)), encoding);
    }

    [Fact]
    public void Writer_ChangedNestedDocuments_StayNestedWithTheFileIndentation()
    {
        using var output = new TempWorkspace();
        var workspace = new XmlWorkspaceReader().Load(FixturePath);
        var view = Assert.Single(workspace.GetComponents(SolutionComponentTypes.SavedQuery));
        view.FetchXml = view.FetchXml!.Replace("value=\"0\"", "value=\"1\"");
        view.LayoutXml = view.LayoutXml!.Replace("width=\"300\"", "width=\"250\"");

        new XmlWorkspaceWriter().Write(workspace, output.Path);

        var expected = File.ReadAllText(Path.Combine(FixturePath, ViewPath)).Replace("value=\"0\"", "value=\"1\"").Replace("width=\"300\"", "width=\"250\"");
        Assert.Equal(expected, File.ReadAllText(output.View));
    }

    [Fact]
    public void Writer_ChangedCData_StaysCData()
    {
        var fetchXml = WriteChanged($"<![CDATA[{Fetch}]]>", ChangedFetch);

        Assert.Equal(ChangedFetch, Assert.IsType<XCData>(Assert.Single(fetchXml.Nodes())).Value);
    }

    [Fact]
    public void Writer_ChangedText_StaysEscapedText()
    {
        var fetchXml = WriteChanged(EscapeText(Fetch), ChangedFetch);

        var text = Assert.IsType<XText>(Assert.Single(fetchXml.Nodes()));
        Assert.IsNotType<XCData>(text);
        Assert.Equal(ChangedFetch, text.Value);
    }

    [Fact]
    public void Writer_CDataTerminatorInValue_IsWrittenAsEscapedText()
    {
        var value = ChangedFetch.Replace("value=\"1\"", "value=\"]]>\"");

        var fetchXml = WriteChanged($"<![CDATA[{Fetch}]]>", value);

        Assert.DoesNotContain(fetchXml.Nodes(), node => node is XCData);
        Assert.Equal(value, fetchXml.Value);
    }

    [Fact]
    public void Reader_MixedCDataAndText_ReturnsAllCharacterContent()
    {
        using var workspace = TempWorkspace.WithFetchXml("<![CDATA[<fetch>]]>&lt;entity name=\"account\" /&gt;<![CDATA[</fetch>]]>");

        Assert.Equal("<fetch><entity name=\"account\" /></fetch>", LoadView(workspace.Path).FetchXml);
    }

    [Fact]
    public void Writer_ChangedMixedCDataAndText_BecomesOneCDataSection()
    {
        var fetchXml = WriteChanged("\n      <![CDATA[<fetch>]]>&lt;entity name=\"account\" /&gt;<![CDATA[</fetch>]]>\n    ", ChangedFetch);

        Assert.Equal(ChangedFetch, Assert.Single(fetchXml.Nodes().OfType<XCData>()).Value);
        Assert.DoesNotContain(fetchXml.Nodes().OfType<XText>(), text => text is not XCData && !string.IsNullOrWhiteSpace(text.Value));
    }

    [Fact]
    public void Writer_EmptyElement_GetsNestedMarkupThatPassesValidation()
    {
        using var input = TempWorkspace.WithFetchXml("");
        using var output = new TempWorkspace();
        var workspace = new XmlWorkspaceReader().Load(input.Path);
        Assert.Single(workspace.GetComponents(SolutionComponentTypes.SavedQuery)).FetchXml = Fetch;

        new XmlWorkspaceWriter().Write(workspace, output.Path);

        Assert.Equal("fetch", Assert.Single(ReadFetchXmlElement(output.View).Elements()).Name.LocalName);
        SavedQueryValidationTests.AssertNoFindings(output.Path);
    }

    [Fact]
    public void Writer_RepeatedSaves_DoNotGrowWhitespace()
    {
        using var first = new TempWorkspace();
        using var second = new TempWorkspace();
        var workspace = new XmlWorkspaceReader().Load(FixturePath);
        Assert.Single(workspace.GetComponents(SolutionComponentTypes.SavedQuery)).FetchXml = "\n  " + ChangedFetch + "\n";

        new XmlWorkspaceWriter().Write(workspace, first.Path);
        var reloaded = new XmlWorkspaceReader().Load(first.Path);
        Assert.Equal(ChangedFetch, Assert.Single(reloaded.GetComponents(SolutionComponentTypes.SavedQuery)).FetchXml);
        Assert.Single(reloaded.GetComponents(SolutionComponentTypes.SavedQuery)).FetchXml = "\n  " + ChangedFetch + "\n";
        new XmlWorkspaceWriter().Write(reloaded, second.Path);

        Assert.Equal(File.ReadAllText(first.View), File.ReadAllText(second.View));
    }

    [Theory]
    [InlineData("<fetch><entity name=\"lab_warehouseitem\"></fetch>", "not well-formed")]
    [InlineData("not a query", "0 root elements")]
    [InlineData("<fetch /><fetch />", "2 root elements")]
    [InlineData("garbage<fetch />", "text outside its root element")]
    [InlineData("<fetch /><![CDATA[x]]>", "text outside its root element")]
    [InlineData("<!DOCTYPE fetch [<!ENTITY x \"boom\">]><fetch>&x;</fetch>", "not well-formed")]
    public void Writer_ValueThatCannotBeNested_Throws(string value, string reason)
    {
        using var output = new TempWorkspace();
        var workspace = new XmlWorkspaceReader().Load(FixturePath);
        Assert.Single(workspace.GetComponents(SolutionComponentTypes.SavedQuery)).FetchXml = value;

        var ex = Assert.Throws<InvalidOperationException>(() => new XmlWorkspaceWriter().Write(workspace, output.Path));

        Assert.Contains("{bb01fb09-4170-4450-a3d5-5e320048ecb2}", ex.Message);
        Assert.Contains(reason, ex.Message);
        Assert.False(File.Exists(output.View));
    }

    private static XElement WriteChanged(string originalContent, string newValue)
    {
        using var input = TempWorkspace.WithFetchXml(originalContent);
        using var output = new TempWorkspace();
        var workspace = new XmlWorkspaceReader().Load(input.Path);
        Assert.Single(workspace.GetComponents(SolutionComponentTypes.SavedQuery)).FetchXml = newValue;

        new XmlWorkspaceWriter().Write(workspace, output.Path);

        var fetchXml = ReadFetchXmlElement(output.View);
        Assert.Equal(newValue, LoadView(output.Path).FetchXml);
        return fetchXml;
    }

    private static Components.SavedQueryMetadata LoadView(string workspacePath) =>
        Assert.Single(new XmlWorkspaceReader().Load(workspacePath).GetComponents(SolutionComponentTypes.SavedQuery));

    private static XElement ReadFetchXmlElement(string viewPath) =>
        XDocument.Load(viewPath, LoadOptions.PreserveWhitespace).Root!.Element("savedquery")!.Element("fetchxml")!;

    /// <summary>Escapes text the way XmlWriter writes element text (quotes stay literal), so unchanged files compare byte-for-byte.</summary>
    private static string EscapeText(string value) => value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    /// <summary>A temporary directory, optionally a copy of the fixture workspace, deleted on dispose.</summary>
    internal sealed class TempWorkspace : IDisposable
    {
        public TempWorkspace()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"savedquery-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public string View => System.IO.Path.Combine(Path, ViewPath);

        /// <summary>Copies the fixture and replaces the content of its <c>&lt;fetchxml&gt;</c>.</summary>
        public static TempWorkspace WithFetchXml(string content)
        {
            var workspace = CopyOfFixture();
            var text = File.ReadAllText(workspace.View);
            var start = text.IndexOf("<fetchxml>", StringComparison.Ordinal) + "<fetchxml>".Length;
            var end = text.IndexOf("</fetchxml>", StringComparison.Ordinal);
            File.WriteAllText(workspace.View, text.Substring(0, start) + content + text.Substring(end));
            return workspace;
        }

        public static TempWorkspace CopyOfFixture()
        {
            var workspace = new TempWorkspace();
            foreach (var directory in Directory.GetDirectories(FixturePath, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(System.IO.Path.Combine(workspace.Path, System.IO.Path.GetRelativePath(FixturePath, directory)));
            foreach (var file in Directory.GetFiles(FixturePath, "*", SearchOption.AllDirectories))
                File.Copy(file, System.IO.Path.Combine(workspace.Path, System.IO.Path.GetRelativePath(FixturePath, file)));
            return workspace;
        }

        public void Dispose()
        {
            if (Directory.Exists(Path)) Directory.Delete(Path, true);
        }
    }
}
