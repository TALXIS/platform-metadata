using TALXIS.Platform.Metadata.Components;
namespace TALXIS.Platform.Metadata.DataMigration;

/// <summary>
/// Columns whose values Dataverse computes itself, whatever their create and update flags say.
/// </summary>
/// <remarks>
/// Internal on purpose: the core metamodel's effective table view is meant to own this logic and expose it through the
/// Dataverse SDK properties (SourceType, IsValidForCreate and IsValidForUpdate), so it is not public API.
/// </remarks>
internal static class ComputedColumns
{
    /// <summary>
    /// Whether Dataverse computes <paramref name="attribute"/>: a calculated, rollup or formula column, or the base-currency copy of a money column.
    /// </summary>
    public static bool Contains(AttributeMetadata attribute) =>
        attribute.SourceType is AttributeSourceType.Calculated or AttributeSourceType.Rollup or AttributeSourceType.Formula
        || (attribute.AttributeType == AttributeType.Money && attribute.LogicalName.EndsWith("_base", StringComparison.OrdinalIgnoreCase));
}
