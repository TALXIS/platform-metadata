namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Stable diagnostic codes for validation rules. Consumers use these to track or suppress an
/// individual rule instead of a whole validation stage, so a code is never reused or renumbered
/// once published.
/// </summary>
public static class ValidationDiagnostics
{
    // TXM000 was the code of findings without a rule. Every finding has its own code now; TXM000 is not reused.

    /// <summary>A root component declared in Solution.xml has no matching component file in the solution.</summary>
    public const string RootComponentFileAbsent = "TXM001";

    /// <summary>A component exists in the solution source but is not declared as a root component.</summary>
    public const string ComponentNotDeclaredAsRootComponent = "TXM002";

    /// <summary>An SDK message processing step references a plugin assembly that is not part of this source — it may legitimately ship from another solution.</summary>
    public const string StepAssemblyNotInSolution = "TXM003";

    /// <summary>A solution manifest declares more than one root component of the same type with the same identity (schema name or id).</summary>
    public const string DuplicateRootComponent = "TXM004";

    /// <summary>The directory passed to solution validation has no Other/Solution.xml manifest.</summary>
    public const string SolutionManifestFileAbsent = "TXM005";

    /// <summary>A CMT data schema entity declares no field with updateCompare="true", so CMT matches existing records on the primary name or not at all.</summary>
    public const string CmtEntityMissingUpdateCompare = "TXM006";

    /// <summary>The CMT entityImportOrder names an entity the schema does not declare, or a declared entity is missing from it.</summary>
    public const string CmtImportOrderEntityUndeclared = "TXM007";

    /// <summary>A CMT schema entity's primaryidfield is missing, undeclared, not of type guid or not marked primaryKey.</summary>
    public const string CmtPrimaryIdFieldInvalid = "TXM008";

    /// <summary>A CMT schema entity's primarynamefield is not declared as a field.</summary>
    public const string CmtPrimaryNameFieldUndeclared = "TXM009";

    // TXM010 (lookupType missing) was withdrawn before release and is not reused.

    /// <summary>A CMT schema declares the same entity twice, or an entity declares the same field twice.</summary>
    public const string CmtDuplicateName = "TXM011";

    /// <summary>CMT data.xml contains an entity or field that data_schema.xml does not declare.</summary>
    public const string CmtDataUndeclared = "TXM012";

    /// <summary>A CMT data.xml lookup points to an entity the package does not declare, other than the system tables every export references.</summary>
    public const string CmtDataLookupEntityUndeclared = "TXM013";

    /// <summary>A CMT data.xml many-to-many association uses a relationship or target entity the schema does not declare.</summary>
    public const string CmtDataManyToManyUndeclared = "TXM014";

    /// <summary>A CMT name is not lowercase or matches its declaration only when letter case is ignored.</summary>
    public const string CmtNameCaseMismatch = "TXM015";

    /// <summary>A CMT schema field type is missing or is not one CMT can import.</summary>
    public const string CmtFieldTypeNotImportable = "TXM016";

    /// <summary>A CMT data.xml record's primary-id field is absent, empty, not a GUID or differs from record@id, or record@id repeats.</summary>
    public const string CmtRecordIdentityInvalid = "TXM017";

    /// <summary>A CMT dateMode value is not absolute, relative or relativeDaily.</summary>
    public const string CmtDateModeInvalid = "TXM018";

    /// <summary>The CMT data.xml timestamp is present but not a parseable date-time.</summary>
    public const string CmtDataTimestampInvalid = "TXM019";

    // TXM020 is not used: a CMT filter that is not FetchXML is reported with the query's TXQ code.

    /// <summary>A CMT data.xml lookup value has no lookupentity or lookupentityname, or a lookupentity outside the field's lookupType.</summary>
    public const string CmtDataLookupIncomplete = "TXM021";

    /// <summary>A CMT data.xml value is not in the text form CMT reads for the field's schema type.</summary>
    public const string CmtDataValueInvalid = "TXM022";

    /// <summary>A CMT data.xml filedata value has no payload at files/&lt;value&gt;.bin in the package folder.</summary>
    public const string CmtDataFilePayloadMissing = "TXM023";

    /// <summary>A CMT data.xml many-to-many association's targetentitynameidfield is not the target entity's primaryidfield.</summary>
    public const string CmtDataManyToManyTargetIdFieldInvalid = "TXM024";

    /// <summary>Two CMT data.xml records of one entity share the values CMT matches existing records on.</summary>
    public const string CmtDataDuplicateMatchKey = "TXM025";

    /// <summary>
    /// The CMT entityImportOrder imports an entity before an entity it looks up. CMT fills those lookups in its second pass, so this only
    /// flags an order that disagrees with the lookups, usually on purpose.
    /// </summary>
    public const string CmtImportOrderChildBeforeParent = "TXM026";

    /// <summary>
    /// A CMT data_schema.xml entity is not a table in the metadata, or is a table that does not accept data imports.
    /// </summary>
    public const string CmtEntityNotInMetadata = "TXM027";

    /// <summary>
    /// A CMT data_schema.xml field is not a column of its table in the metadata.
    /// </summary>
    public const string CmtFieldNotInMetadata = "TXM028";

    /// <summary>
    /// A CMT data_schema.xml field's type is not the type CMT uses for its column in the metadata.
    /// </summary>
    public const string CmtFieldTypeMismatch = "TXM029";

    /// <summary>
    /// A CMT data_schema.xml many-to-many entry does not name the intersect table of a many-to-many relationship whose first table (FirstEntityName) is its entity.
    /// </summary>
    public const string CmtManyToManyNotInMetadata = "TXM030";

    /// <summary>
    /// A CMT data_schema.xml entity's primaryidfield or primarynamefield is not the table's primary id or primary name column in the metadata.
    /// </summary>
    public const string CmtPrimaryFieldMismatch = "TXM031";

    /// <summary>
    /// A CMT data_schema.xml field's lookupType names a table its lookup column cannot point to in the metadata.
    /// </summary>
    public const string CmtLookupTargetNotAllowed = "TXM032";

    /// <summary>
    /// A CMT data_schema.xml N:1 relationship entry is not a relationship in the metadata, or names other columns or tables than it does.
    /// </summary>
    public const string CmtRelationshipNotInMetadata = "TXM033";

    /// <summary>
    /// A CMT data_schema.xml field is a column that is valid neither for create nor for update, so its values are not imported.
    /// </summary>
    public const string CmtFieldNotWritable = "TXM034";

    /// <summary>
    /// A CMT data.xml choice value is not an option of the column's choice in the metadata.
    /// </summary>
    public const string CmtDataOptionValueUnknown = "TXM035";

    /// <summary>
    /// A CMT data.xml lookup points to a table that is not in the metadata.
    /// </summary>
    public const string CmtDataLookupEntityUnknown = "TXM036";

    /// <summary>
    /// No embedded XSD declares the XML file's root element, so the file is not schema-validated. Usually a component type the
    /// validator does not know yet; a misspelt root element of a known component also lands here.
    /// </summary>
    public const string SchemaNotFound = "TXM037";

    /// <summary>
    /// Checking the loaded model failed unexpectedly. The message names the exception; the model's other findings may be
    /// missing.
    /// </summary>
    public const string ModelCheckFailed = "TXM038";

    /// <summary>Two different components use the same GUID.</summary>
    public const string DuplicateGuid = "TXM039";

    /// <summary>A JSON file does not match the JSON schema that applies to it.</summary>
    public const string JsonSchemaViolation = "TXM040";

    /// <summary>An XML file does not match the XSD that applies to it. The XSD decides whether it is an error or a warning.</summary>
    public const string XmlSchemaViolation = "TXM041";

    /// <summary>A one-to-many relationship is declared but has no definition: no entity or column on either side.</summary>
    public const string RelationshipUndefined = "TXM042";

    /// <summary>
    /// A relationship names a column that its entity does not define. A warning when the entity is a shell in this
    /// solution or another solution in the workspace defines the column; an error otherwise.
    /// </summary>
    public const string RelationshipColumnUndefined = "TXM043";

    /// <summary>The referencing column of a one-to-many relationship is of a type that cannot back a relationship.</summary>
    public const string RelationshipColumnNotLookup = "TXM044";

    /// <summary>A many-to-many relationship is missing one of its entity names or its intersect entity name.</summary>
    public const string ManyToManyNameMissing = "TXM045";

    /// <summary>A custom lookup column has no one-to-many relationship in this solution.</summary>
    public const string LookupWithoutRelationship = "TXM046";
}
