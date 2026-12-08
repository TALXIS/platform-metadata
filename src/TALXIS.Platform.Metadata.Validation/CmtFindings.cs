namespace TALXIS.Platform.Metadata.Validation;

/// <summary>Helpers shared by the CMT rules.</summary>
internal static class CmtFindings
{
    /// <summary>The name in <paramref name="names"/> that equals <paramref name="name"/> only when letter case is ignored, or <c>null</c>.</summary>
    public static string? CaseMatch(IEnumerable<string> names, string name) =>
        names.FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
}
