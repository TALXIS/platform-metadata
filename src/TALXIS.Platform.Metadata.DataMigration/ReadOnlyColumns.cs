using TALXIS.Platform.Metadata.Components;
namespace TALXIS.Platform.Metadata.DataMigration;

/// <summary>
/// Columns no create or update can set, according to their API flags.
/// </summary>
/// <remarks>
/// Internal on purpose: the core metamodel's effective table view is meant to own this logic and expose it through the
/// Dataverse SDK properties (fills IsValidForCreate and IsValidForUpdate), so it is not public API.
/// </remarks>
internal static class ReadOnlyColumns
{
    /// <summary>
    /// Whether <paramref name="attribute"/> is valid neither for create nor for update. File and image columns are not, since their content
    /// is uploaded separately; a flag the metadata does not carry (<c>null</c>) counts as allowed.
    /// </summary>
    public static bool Contains(AttributeMetadata attribute) =>
        attribute.IsValidForCreate == false && attribute.IsValidForUpdate == false
        && attribute.AttributeType is not (AttributeType.File or AttributeType.Image);
}
