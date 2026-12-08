using TALXIS.Platform.Metadata.Components;

namespace TALXIS.Platform.Metadata.Dataverse;

/// <summary>
/// Column names Dataverse adds to every table, shared by validation and CMT schema generation so both treat them the same way.
/// </summary>
public static class DataverseSystemColumns
{
    /// <summary>
    /// System lookups that reference platform tables (ownership, audit users, organization, currency).
    /// </summary>
    public static readonly IReadOnlyCollection<string> Referencing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "ownerid", "owningbusinessunit", "owninguser", "owningteam", "organizationid",
        "createdby", "createdonbehalfby", "modifiedby", "modifiedonbehalfby",
        "transactioncurrencyid"
    };

    /// <summary>
    /// The audit-user lookups. They are read-only through the API, but data importers set them, so migrated records keep their authors.
    /// </summary>
    public static readonly IReadOnlyCollection<string> AuditUsers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "createdby", "modifiedby"
    };

    /// <summary>
    /// Maintained columns the platform never accepts on create or update: the write timestamps, the row version and the owner name helpers.
    /// </summary>
    public static readonly IReadOnlyCollection<string> NotWritable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "createdon", "modifiedon", "versionnumber", "owneridname", "owneridtype", "owneridyominame"
    };

    /// <summary>
    /// Audit, state and housekeeping columns the platform maintains itself, including <see cref="NotWritable"/>.
    /// </summary>
    public static readonly IReadOnlyCollection<string> Maintained = new HashSet<string>(
        NotWritable.Concat(new[]
        {
            "overriddencreatedon", "statecode", "statuscode", "importsequencenumber", "timezoneruleversionnumber",
            "utcconversiontimezonecode", "exchangerate"
        }),
        StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The primary id column of <paramref name="table"/>: its <see cref="EntityMetadata.PrimaryIdAttribute"/> when the
    /// metadata says, otherwise the name Dataverse gives it, <c>activityid</c> for an activity table.
    /// </summary>
    public static string PrimaryIdOf(EntityMetadata table) =>
        !string.IsNullOrEmpty(table.PrimaryIdAttribute) ? table.PrimaryIdAttribute! : table.IsActivity ? "activityid" : PrimaryIdOf(table.LogicalName);

    /// <summary>The primary id column Dataverse gives a table that is not an activity: <c>{logical name}id</c>.</summary>
    public static string PrimaryIdOf(string entityLogicalName) => entityLogicalName.ToLowerInvariant() + "id";

    /// <summary>
    /// Whether <paramref name="logicalName"/> is a system column from either list.
    /// </summary>
    public static bool Contains(string logicalName)
    {
        return Referencing.Contains(logicalName) || Maintained.Contains(logicalName);
    }
}
