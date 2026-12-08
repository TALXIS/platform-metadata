using TALXIS.Platform.Metadata.Validation;

namespace TALXIS.Platform.Metadata.Tests;

/// <summary>
/// Mistakes in a saved query's FetchXML that workspace validation must report, planted in the view the TALXIS
/// templates generate.
/// </summary>
public class SavedQueryValidationTests
{
    public static TheoryData<string, string, string> Mistakes => new()
    {
        // name, text in the template view, replacement
        { "unknown operator", "operator=\"eq\"", "operator=\"equals\"" },
        { "misspelled element", "<filter type=\"and\">\n            <condition attribute=\"statecode\" operator=\"eq\" value=\"0\" />\n          </filter>", "<filtr type=\"and\">\n            <condition attribute=\"statecode\" operator=\"eq\" value=\"0\" />\n          </filtr>" },
        { "invalid filter type", "<filter type=\"and\">", "<filter type=\"xor\">" },
        { "undeclared XML attribute", "<entity name=\"lab_warehouseitem\">", "<entity nmae=\"x\" name=\"lab_warehouseitem\">" },
        { "invalid boolean", "descending=\"false\"", "descending=\"maybe\"" },
        { "unclosed element", "      </fetch>\n", "" },
        { "<attribute> element without name", "<attribute name=\"lab_name\" />", "<attribute />" },
    };

    [Fact]
    public void TemplateView_HasNoFindings()
    {
        AssertNoFindings(SavedQueryFetchXmlTests.FixturePath);
    }

    [Theory]
    [MemberData(nameof(Mistakes))]
    public void Mistake_IsReportedAsErrorOnTheView(string name, string find, string replace)
    {
        using var workspace = SavedQueryFetchXmlTests.TempWorkspace.CopyOfFixture();
        var text = File.ReadAllText(workspace.View);
        var index = text.IndexOf(find, StringComparison.Ordinal);
        Assert.True(index >= 0, $"The fixture no longer contains '{find}'.");
        File.WriteAllText(workspace.View, text.Substring(0, index) + replace + text.Substring(index + find.Length));

        var findings = FindingsOnView(workspace.Path);

        Assert.True(findings.Any(f => f.Severity == DiagnosticSeverity.Error && f.Location?.Line > 0), $"'{name}' was not reported as an error with a line number.");
    }

    internal static void AssertNoFindings(string workspacePath) => Assert.Empty(FindingsOnView(workspacePath));

    internal static List<Diagnostic> FindingsOnView(string workspacePath)
    {
        var viewPath = Path.GetFullPath(Path.Combine(workspacePath, SavedQueryFetchXmlTests.ViewPath));
        return new WorkspaceValidator().ValidateDirectory(workspacePath).Diagnostics
            .Where(r => r.Location?.FilePath != null && Path.GetFullPath(r.Location.FilePath) == viewPath)
            .ToList();
    }
}
