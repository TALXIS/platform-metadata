# Data packages library

How the data packages of the Configuration Migration tool are read and checked against the effective metadata.

<!-- K738 -->
`TALXIS.Platform.Metadata.DataMigration` represents the file format of Microsoft's
[Configuration Migration tool (CMT)](https://learn.microsoft.com/power-platform/admin/manage-configuration-data), the
`data_schema.xml` and `data.xml` pair that `pac data` and Package Deployer import and export. The runtime does not load
it.

<!-- K739 -->
The `data_schema.xml` declares tables, columns and how records are matched; the `data.xml` holds the records. The library loads a data package into C# types, saves changes back without reformatting the files, and validates it. It does not connect to Dataverse or search for data packages: the caller passes the paths.

## Example

## How it works

<!-- K755 -->
- A table that several solutions hold is checked as the environment sees it, with the columns of every copy, so the order of `LoadMany` sources does not matter.

<!-- K756 -->
- Solutions often hold only part of what the data package uses: tables from other solutions or the platform, and tables added as a shell without all their columns (recognised by a missing primary id column). Findings that may only mean "the metadata does not cover this" take `IncompleteMetadataSeverity`. Keep it at `Error` only when the metadata covers every table the data package declares and points to, as a full live environment does; lower it to `Warning` against solutions.
- On a shell table, the fields that aren't columns are reported once for the table, leaving out its primary id and the system attributes every table has. Lookup targets and N:1 entries there are reported with a note that the metadata may not know them all.

<!-- K758 -->
- The system entities every export points to (`systemuser`, `team`, `businessunit`, `transactioncurrency`, `organization`) are treated as present.

## Rules

<!-- K741 -->
- `Save` writes only what changed and keeps everything else in the files as it was. It returns `false` when nothing changed. `SaveSchema` and `SaveData` write one file to a path of your choice.

<!-- K742 -->
- Attributes the library has no property for, such as the TALXIS importer's `guidswap`, are kept in `OtherAttributes` on each XML element and written back, also when a data package is merged or written from scratch.

<!-- K749 -->
- `AddOrReplaceEntity` keeps fields that are already declared, so hand edits survive a refresh.

<!-- K750 -->
- `MergeEntity` (schema) and `CmtDataBuilder.MergeEntity` (data) combine several data packages. The first data package wins, and `warnings` lists every difference the import would notice: entity attributes, field and relationship declarations, field values (including lookup names, file names and attendees), `newId`, and associations that name another target table.

<!-- K753 -->
The rules follow what Microsoft CMT does on import.

<!-- K760 -->
| Rule | Severity | What it reports |
|---|---|---|
| `CmtEntityNotInMetadata` | incomplete metadata; `Error` when the table does not accept imports | a schema table that is not in the metadata, or one CMT hides because it is not importable |
| `CmtFieldNotInMetadata` | `Error`; incomplete metadata on a shell table | a schema field that is not a column of its table |
| `CmtFieldTypeMismatch` | `Error` | a field's attribute type that is not the attribute type CMT uses for the column, including any importable attribute type on a column CMT exports as `unknown` (virtual, managed property, calendar rules); attribute types outside CMT's vocabulary are left to `CmtDataSchemaValidator` |
| `CmtManyToManyNotInMetadata` | `Error`; incomplete metadata when no relationship matches on a shell table | a many-to-many entry that is not on the first table (`FirstEntityName`) of its relationship, is named after the relationship instead of its intersect entity, or spells the intersect entity in other letter case (CMT compares it exactly) |
| `CmtPrimaryFieldMismatch` | `Warning` | `primaryidfield` or `primarynamefield` naming another column than the table's primary ones |
| `CmtLookupTargetNotAllowed` | `Warning` | a `lookupType` table the lookup attribute cannot point to |
| `CmtRelationshipNotInMetadata` | `Warning` | an N:1 entry the metadata does not have, on another table, or with other columns or tables |
| `CmtFieldNotWritable` | `Warning` | a column whose values are dropped: valid neither for create nor for update (except `createdby` and `modifiedby`, which the importers set), or computed by Dataverse (calculated, rollup, formula, `_base`) |
| `CmtDataOptionValueUnknown` | `Warning` | a choice, state or status value in `data.xml` that is not an option of the column |
| `CmtDataLookupEntityUnknown` | incomplete metadata | a `data.xml` lookup to a table that is neither in the metadata nor in the data package |

## How Dataverse does it

<!-- K726 -->
A CMT data schema's filter gets the same checks with the same codes, as warnings, because CMT uses the filter only when
exporting data.

<!-- K744 -->
Use fixed record ids, not `Guid.NewGuid()`, and set the id both on the record and in its primary key field: CMT takes the record id from that field and creates a new id without it. Re-importing the data package then updates the same records instead of creating new ones.

<!-- K748 -->
- Columns CMT cannot migrate, such as bigint, are left out, and `warnings` says why. File columns are declared as `filedata`; exporting them needs file export to be on (`txc data package export --export-files`).

<!-- K757 -->
- Columns Dataverse derives and solutions leave out are not reported as missing: a rollup's `_state` and `_date`, and a lookup's `name`, `yominame` and `type`. Columns with `AttributeOf` set are not checked at all.

<!-- K759 -->
- Data the schema doesn't declare and tables with `renderliquid="true"` are not checked, since CMT skips the first and the second may hold Liquid templates until the TALXIS importer renders them.

## Acceptance

## Related
