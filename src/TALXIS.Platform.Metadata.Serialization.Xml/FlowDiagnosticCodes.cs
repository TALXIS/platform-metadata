namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// The <c>FLOW</c> codes of problems found while reading a Power Automate flow definition JSON file, reported in
/// <see cref="Workspace.Diagnostics"/>. A flow JSON file that is not valid JSON is
/// <see cref="SerializationDiagnosticCodes.InvalidJson"/>. A code keeps its meaning forever.
/// </summary>
public static class FlowDiagnosticCodes
{
    /// <summary>The flow JSON has no <c>properties</c> object.</summary>
    public const string PropertiesMissing = "FLOW001";

    /// <summary><c>properties.connectionReferences</c> is not an object.</summary>
    public const string ConnectionReferencesNotObject = "FLOW002";

    /// <summary>A connection reference under <c>properties.connectionReferences</c> is not an object.</summary>
    public const string ConnectionReferenceEntryNotObject = "FLOW003";

    /// <summary><c>properties.definition</c> is missing or is not an object.</summary>
    public const string DefinitionInvalid = "FLOW004";

    /// <summary>
    /// The definition's <c>triggers</c> or <c>actions</c> is missing (a warning) or is not an object (an error).
    /// </summary>
    public const string NodeContainerInvalid = "FLOW005";

    /// <summary>A trigger or action is not an object.</summary>
    public const string NodeNotObject = "FLOW006";

    /// <summary>An action's nested <c>actions</c>, <c>else</c>, <c>cases</c>, a switch case or <c>default</c> is not an object.</summary>
    public const string NestedActionContainerInvalid = "FLOW007";

    /// <summary>An action's <c>runAfter</c> is not an object.</summary>
    public const string RunAfterNotObject = "FLOW008";

    /// <summary>An action's <c>runAfter</c> names an action that is not one of its siblings.</summary>
    public const string RunAfterTargetUnknown = "FLOW009";

    /// <summary>An action uses a connection reference that the flow does not declare.</summary>
    public const string ConnectionReferenceUnknown = "FLOW010";

    /// <summary>
    /// A trigger or action description is longer than 256 characters. Solution import accepts it, but Power Automate
    /// rejects the flow when it is saved or turned on.
    /// </summary>
    public const string DescriptionTooLong = "FLOW011";
}
