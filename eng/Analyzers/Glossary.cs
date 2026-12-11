using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TALXIS.Platform.Metadata.Analyzers;

/// <summary>The checked tables of docs/glossary.md: "Words never used alone" and "Words not used".</summary>
internal sealed class Glossary
{
    public const string AloneHeading = "Words never used alone";
    public const string NotUsedHeading = "Words not used";

    public IReadOnlyList<AloneRule> Alone { get; }
    public IReadOnlyList<NotUsedRule> NotUsed { get; }

    private Glossary(IReadOnlyList<AloneRule> alone, IReadOnlyList<NotUsedRule> notUsed)
    {
        Alone = alone;
        NotUsed = notUsed;
    }

    /// <summary>A word accepted only inside one of the phrases, in prose, or the identifiers, in code.</summary>
    public sealed class AloneRule
    {
        public AloneRule(string word, IReadOnlyList<string> phrases, IReadOnlyList<string> identifiers)
        {
            Word = word;
            Phrases = phrases;
            Identifiers = identifiers;
            CodeWord = string.Concat(word.Split(' ').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
        }

        public string Word { get; }
        public IReadOnlyList<string> Phrases { get; }
        public IReadOnlyList<string> Identifiers { get; }
        public string CodeWord { get; }
    }

    /// <summary>A phrase that is not used, with the term to write instead and the repositories it is still used in.</summary>
    public sealed class NotUsedRule
    {
        public NotUsedRule(string phrase, string instead, IReadOnlyList<string> exceptIn)
        {
            Phrase = phrase;
            Instead = instead;
            ExceptIn = exceptIn;
        }

        public string Phrase { get; }
        public string Instead { get; }
        public IReadOnlyList<string> ExceptIn { get; }
    }

    public static Glossary Parse(string markdown)
    {
        var alone = TableAfter(markdown, AloneHeading)
            .Select(c => new AloneRule(c[0], List(At(c, 1)), List(At(c, 2))))
            .ToList();
        var notUsed = TableAfter(markdown, NotUsedHeading)
            .Select(c => new NotUsedRule(c[0], At(c, 1), List(At(c, 2)).Select(s => s.ToLowerInvariant()).ToList()))
            .ToList();
        return new Glossary(alone, notUsed);
    }

    private static string At(string[] cells, int index) => index < cells.Length ? cells[index] : "";

    private static List<string> List(string cell) =>
        cell.Replace("`", "").Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

    /// <summary>The body rows of the first table after a heading, as trimmed cells.</summary>
    private static IEnumerable<string[]> TableAfter(string markdown, string heading)
    {
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        var start = Array.FindIndex(lines, l => l.StartsWith("#", StringComparison.Ordinal) && l.TrimStart('#').Trim() == heading);
        if (start < 0) yield break;
        var rowsSeen = 0;
        var inTable = false;
        for (var i = start + 1; i < lines.Length && !lines[i].StartsWith("#", StringComparison.Ordinal); i++)
        {
            var line = lines[i].Trim();
            if (!line.StartsWith("|", StringComparison.Ordinal))
            {
                if (inTable) yield break;
                continue;
            }
            inTable = true;
            if (Regex.IsMatch(line, @"^\|\s*-")) continue;
            if (rowsSeen++ == 0) continue;
            yield return line.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
        }
    }

    // ---- Prose ----

    /// <summary>A phrase in any of its forms: every word may take s, es, 's or s'.</summary>
    public static string PhrasePattern(string phrase) =>
        string.Join(@"\s+", phrase.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(w => Regex.Escape(w) + "(?:e?s|'s|s')?"));

    /// <summary>Blanks what is not prose, keeping every column where it was.</summary>
    public static string Prose(string line)
    {
        string Blank(Match m) => new string(' ', m.Length);
        line = Regex.Replace(line, "`[^`]*`", Blank);
        line = Regex.Replace(line, @"\]\([^)]*\)", Blank);
        line = Regex.Replace(line, @"^\s*\[[^\]]+\]:\s*\S+.*$", Blank);
        line = Regex.Replace(line, @"https?://\S+", Blank);
        line = Regex.Replace(line, "\"[^\"\n]*\"", Blank);
        return line;
    }

    /// <summary>The findings in one line of prose: column (0-based), length and message.</summary>
    public IEnumerable<(int Column, int Length, string Message)> CheckLine(string prose, string repository)
    {
        foreach (var rule in NotUsed)
        {
            if (rule.ExceptIn.Contains(repository)) continue;
            foreach (Match m in Regex.Matches(prose, $@"\b{PhrasePattern(rule.Phrase)}\b", RegexOptions.IgnoreCase))
                yield return (m.Index, m.Length, $"\"{m.Value}\" is not used; write \"{rule.Instead}\"");
        }
        foreach (var rule in Alone)
        {
            var masked = prose;
            foreach (var phrase in rule.Phrases.OrderByDescending(p => p.Length))
                masked = Regex.Replace(masked, $@"\b{PhrasePattern(phrase)}\b", m => new string(' ', m.Length), RegexOptions.IgnoreCase);
            foreach (Match m in Regex.Matches(masked, $@"\b{PhrasePattern(rule.Word)}\b", RegexOptions.IgnoreCase))
                yield return (m.Index, m.Length, $"\"{m.Value}\" alone; write one of: {string.Join(", ", rule.Phrases)}");
        }
    }

    // ---- Code ----

    /// <summary>The words of the rules that a type name uses outside the identifiers they allow.</summary>
    public IEnumerable<string> CheckTypeName(string name)
    {
        foreach (var rule in Alone)
        {
            if (rule.Identifiers.Count == 0) continue;
            var masked = name;
            foreach (var identifier in rule.Identifiers.OrderByDescending(i => i.Length))
                masked = Regex.Replace(masked, $"{Regex.Escape(identifier)}s?(?=[A-Z0-9_]|$)", m => new string('_', m.Length));
            // Case-sensitive: the word starts with a capital, so it matches only at the start of a word of the name.
            if (Regex.IsMatch(masked, $"{Regex.Escape(rule.CodeWord)}s?(?=[A-Z0-9_]|$)"))
                yield return rule.CodeWord;
        }
    }
}
