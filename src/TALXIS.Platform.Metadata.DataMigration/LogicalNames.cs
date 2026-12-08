namespace TALXIS.Platform.Metadata.DataMigration;

/// <summary>
/// Dataverse logical names ignore case and CMT writes them in lowercase, so metadata names are compared and written through here.
/// </summary>
internal static class LogicalNames
{
    public static bool Same(string? left, string? right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    public static string Lower(string? name) => (name ?? string.Empty).ToLowerInvariant();
}
