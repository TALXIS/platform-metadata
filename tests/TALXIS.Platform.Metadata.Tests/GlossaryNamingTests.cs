using System.Reflection;
using System.Text.RegularExpressions;
using TALXIS.Platform.Metadata;

namespace TALXIS.Platform.Metadata.Tests;

/// <summary>
/// The public type names of the kernel follow docs/glossary.md. A word in the table "Words never used alone" appears in a
/// type name only inside one of the identifiers in the column "In code, allowed only as"; a row with that column empty
/// holds for prose only. Names that broke the rule when it was introduced are listed in GlossaryBaseline.txt. The list
/// only shrinks: a name that is fixed is removed from it.
/// </summary>
public class GlossaryNamingTests
{
    private static readonly Assembly[] KernelAssemblies =
    [
        typeof(ComponentType).Assembly,
        typeof(TALXIS.Platform.Metadata.DataMigration.CmtPackage).Assembly,
        typeof(TALXIS.Platform.Metadata.Serialization.Xml.XmlWorkspaceReader).Assembly,
        typeof(TALXIS.Platform.Metadata.Validation.SolutionValidator).Assembly,
        typeof(TALXIS.Platform.Metadata.Packaging.SolutionPackagerService).Assembly,
        typeof(TALXIS.Platform.Metadata.Query.FetchXml.FetchXmlDocument).Assembly,
    ];

    [Fact]
    public void PublicTypeNames_UseTheTermsOfTheGlossary()
    {
        var root = RepositoryRoot();
        var rules = ReadRules(File.ReadAllText(Path.Combine(root, "docs", "glossary.md")));
        Assert.NotEmpty(rules);

        var violations = KernelAssemblies.Distinct()
            .SelectMany(a => a.GetExportedTypes())
            .SelectMany(t => Violations(TypeName(t), rules).Select(word => $"{t.FullName}: {word}"))
            .ToHashSet(StringComparer.Ordinal);

        var baselinePath = Path.Combine(root, "tests", "TALXIS.Platform.Metadata.Tests", "GlossaryBaseline.txt");
        var baseline = File.ReadAllLines(baselinePath)
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith('#'))
            .ToHashSet(StringComparer.Ordinal);

        var added = violations.Except(baseline).Order().ToList();
        var fixedSince = baseline.Except(violations).Order().ToList();
        var message = "";
        if (added.Count > 0)
            message += "Type names that use a word of the glossary alone (docs/glossary.md, Words never used alone):\n"
                + string.Join("\n", added) + "\n";
        if (fixedSince.Count > 0)
            message += "Fixed, so remove these lines from GlossaryBaseline.txt:\n" + string.Join("\n", fixedSince);
        Assert.True(message.Length == 0, message);
    }

    private sealed record Rule(string Word, string[] Allowed);

    /// <summary>Reads the table under "Words never used alone": its first column and its third.</summary>
    private static List<Rule> ReadRules(string glossary)
    {
        var lines = glossary.Split('\n');
        var start = Array.FindIndex(lines, l => l.StartsWith('#') && l.TrimStart('#').Trim() == "Words never used alone");
        Assert.True(start >= 0, "docs/glossary.md has no heading \"Words never used alone\"");
        var rules = new List<Rule>();
        var header = true;
        for (var i = start + 1; i < lines.Length && !lines[i].StartsWith('#'); i++)
        {
            var line = lines[i].Trim();
            if (!line.StartsWith('|')) { if (rules.Count > 0 || !header) break; continue; }
            if (line.StartsWith("|-") || line.StartsWith("| -")) continue;
            if (header) { header = false; continue; }
            var cells = line.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
            var word = Pascal(cells[0]);
            var allowed = cells.Length > 2
                ? cells[2].Replace("`", "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                : [];
            // A rule with no identifiers in that column holds for prose only.
            if (allowed.Length > 0) rules.Add(new Rule(word, allowed));
        }
        return rules;
    }

    private static string Pascal(string words) =>
        string.Concat(words.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpperInvariant(w[0]) + w[1..]));

    /// <summary>The words of the rules that a type name uses outside the identifiers they allow.</summary>
    private static IEnumerable<string> Violations(string name, List<Rule> rules)
    {
        foreach (var rule in rules)
        {
            var masked = name;
            foreach (var allowed in rule.Allowed.OrderByDescending(a => a.Length))
                masked = Regex.Replace(masked, $"{Regex.Escape(allowed)}s?(?=[A-Z0-9_]|$)", m => new string('_', m.Length));
            // Case-sensitive: the word starts with a capital, so it matches only at the start of a word of the name.
            if (Regex.IsMatch(masked, $"{Regex.Escape(rule.Word)}s?(?=[A-Z0-9_]|$)"))
                yield return rule.Word;
        }
    }

    private static string TypeName(Type type)
    {
        var name = Regex.Replace(type.Name, "`\\d+$", "");
        return type.DeclaringType is null ? name : TypeName(type.DeclaringType) + "_" + name;
    }

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "docs", "glossary.md")))
                return dir.FullName;
        throw new InvalidOperationException("docs/glossary.md not found above the test output");
    }
}
