using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TALXIS.Platform.Metadata;
using TALXIS.Platform.Metadata.Components;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

internal static class FlowDefinitionReader
{
    // Power Automate rejects a flow at save/turn-on time when any trigger or action
    // description exceeds this length, while solution import accepts it silently.
    private const int MaxNodeDescriptionLength = 256;

    public static void Load(Workspace workspace, string rootPath)
    {
        var workflowsDir = Path.Combine(rootPath, "Workflows");
        if (!Directory.Exists(workflowsDir)) return;

        foreach (var file in Directory.EnumerateFiles(workflowsDir, "*.json", SearchOption.AllDirectories))
        {
            if (SourceFiles.TryLoadJson(file, workspace.DiagnosticSink) is not JObject root) continue;

            // Parsed even without a workflow to attach it to, so that its problems are reported.
            AttachFlowDefinition(workspace, Parse(rootPath, file, root, workspace.DiagnosticSink), file);
        }
    }

    private static FlowDefinitionMetadata Parse(string rootPath, string filePath, JObject root, ICollection<Diagnostic> diagnostics)
    {
        var flow = new FlowDefinitionMetadata
        {
            Name = Path.GetFileNameWithoutExtension(filePath),
            FilePath = SourceFiles.RelativePath(rootPath, filePath),
            SchemaVersion = root["schemaVersion"]?.Value<string>(),
            RawJson = root.ToString(Formatting.None),
            Source = SourceFiles.Locate(filePath, root)
        };

        var properties = root["properties"] as JObject;
        if (properties == null)
        {
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.PropertiesMissing, DiagnosticSeverity.Error,
                "Flow JSON must contain a properties object.", root);
        }

        AddConnectionReferences(diagnostics, flow, filePath, properties?["connectionReferences"]);
        AddDefinitionProjection(diagnostics, flow, filePath, properties?["definition"], properties ?? root);

        return flow;
    }

    private static void AddConnectionReferences(ICollection<Diagnostic> diagnostics, FlowDefinitionMetadata flow, string filePath, JToken? token)
    {
        if (token != null && token is not JObject)
        {
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.ConnectionReferencesNotObject, DiagnosticSeverity.Error,
                "Flow properties.connectionReferences must be an object.", token);
            return;
        }

        if (token is not JObject connectionReferences) return;

        foreach (var property in connectionReferences.Properties())
        {
            if (property.Value is not JObject reference)
            {
                AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.ConnectionReferenceEntryNotObject, DiagnosticSeverity.Error,
                    $"Connection reference '{property.Name}' must be an object.", property);
                continue;
            }

            flow.AddConnectionReference(new FlowConnectionReferenceMetadata
            {
                Name = property.Name,
                ApiId = reference.SelectToken("api.id")?.Value<string>(),
                ConnectionName = reference.SelectToken("connectionName")?.Value<string>()
                    ?? reference.SelectToken("connection.name")?.Value<string>(),
                ConnectionReferenceLogicalName = reference.SelectToken("connection.connectionReferenceLogicalName")?.Value<string>()
                    ?? reference.SelectToken("connectionReferenceLogicalName")?.Value<string>(),
                Source = SourceFiles.Locate(filePath, property)
            });
        }
    }

    private static void AddDefinitionProjection(ICollection<Diagnostic> diagnostics, FlowDefinitionMetadata flow, string filePath, JToken? token, JToken fallbackSource)
    {
        if (token == null)
        {
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.DefinitionInvalid, DiagnosticSeverity.Error,
                "Flow JSON must contain properties.definition.", fallbackSource);
            return;
        }

        if (token is not JObject definition)
        {
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.DefinitionInvalid, DiagnosticSeverity.Error,
                "Flow properties.definition must be an object.", token);
            return;
        }

        flow.FlowSchema = definition["$schema"]?.Value<string>();
        flow.ContentVersion = definition["contentVersion"]?.Value<string>();
        AddRootNodes(diagnostics, flow, filePath, definition, "triggers", "trigger");
        AddRootNodes(diagnostics, flow, filePath, definition, "actions", "action");
    }

    private static void AddRootNodes(ICollection<Diagnostic> diagnostics, FlowDefinitionMetadata flow, string filePath, JObject definition, string propertyName, string kind)
    {
        var token = definition[propertyName];
        if (token == null)
        {
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.NodeContainerInvalid, DiagnosticSeverity.Warning,
                $"Flow definition does not contain a {propertyName} object.", definition);
            return;
        }

        if (token is not JObject container)
        {
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.NodeContainerInvalid, DiagnosticSeverity.Error,
                $"Flow definition {propertyName} value must be an object.", token);
            return;
        }

        AddNodes(diagnostics, flow, filePath, container, kind, null, propertyName, null);
    }

    private static void AddNodes(
        ICollection<Diagnostic> diagnostics,
        FlowDefinitionMetadata flow,
        string filePath,
        JObject container,
        string kind,
        FlowNodeMetadata? parent,
        string containerPath,
        string? branchName)
    {
        var siblingNames = new HashSet<string>(
            container.Properties().Where(p => p.Value is JObject).Select(p => p.Name),
            StringComparer.OrdinalIgnoreCase);

        foreach (var property in container.Properties())
        {
            if (property.Value is not JObject nodeObject)
            {
                AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.NodeNotObject, DiagnosticSeverity.Error,
                    $"{kind} '{property.Name}' must be an object.", property);
                continue;
            }

            var node = new FlowNodeMetadata
            {
                Name = property.Name,
                Kind = kind,
                Type = nodeObject["type"]?.Value<string>(),
                Description = nodeObject["description"]?.Value<string>(),
                OperationId = nodeObject.SelectToken("inputs.host.operationId")?.Value<string>() ?? nodeObject["operationId"]?.Value<string>(),
                JsonPath = property.Path,
                ParentPath = parent?.JsonPath,
                ContainerPath = containerPath,
                BranchName = branchName,
                Source = SourceFiles.Locate(filePath, property)
            };

            if (node.Description is { Length: > MaxNodeDescriptionLength })
            {
                AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.DescriptionTooLong, DiagnosticSeverity.Error,
                    $"{kind} '{node.Name}' has a description of {node.Description.Length} characters; the maximum allowed length is {MaxNodeDescriptionLength}.",
                    nodeObject["description"]);
            }

            AddRunAfterDependencies(diagnostics, flow, filePath, node, nodeObject["runAfter"], siblingNames);
            AddConnectionReferenceUsage(diagnostics, flow, filePath, node, nodeObject);
            AddExpressionReferences(filePath, node, nodeObject);

            if (string.Equals(kind, "trigger", StringComparison.Ordinal))
                flow.AddTrigger(node);
            else if (parent == null)
                flow.AddAction(node);
            else
                parent.AddChild(node);

            if (string.Equals(kind, "action", StringComparison.Ordinal))
                AddNestedActionContainers(diagnostics, flow, filePath, node, nodeObject);
        }
    }

    private static void AddNestedActionContainers(ICollection<Diagnostic> diagnostics, FlowDefinitionMetadata flow, string filePath, FlowNodeMetadata parent, JObject node)
    {
        AddOptionalActionContainer(diagnostics, flow, filePath, parent, node, "actions", "actions", null);

        if (node["else"] is JObject elseNode)
            AddOptionalActionContainer(diagnostics, flow, filePath, parent, elseNode, "actions", "else.actions", "else");
        else if (node["else"] != null)
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.NestedActionContainerInvalid, DiagnosticSeverity.Error,
                $"Action '{parent.Name}' has an else value that must be an object.", node["else"]);

        if (node["cases"] is JObject cases)
        {
            foreach (var caseProperty in cases.Properties())
            {
                if (caseProperty.Value is not JObject caseNode)
                {
                    AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.NestedActionContainerInvalid, DiagnosticSeverity.Error,
                        $"Switch case '{caseProperty.Name}' must be an object.", caseProperty);
                    continue;
                }

                AddOptionalActionContainer(diagnostics, flow, filePath, parent, caseNode, "actions", $"cases.{caseProperty.Name}.actions", caseProperty.Name);
            }
        }
        else if (node["cases"] != null)
        {
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.NestedActionContainerInvalid, DiagnosticSeverity.Error,
                $"Action '{parent.Name}' has a cases value that must be an object.", node["cases"]);
        }

        if (node["default"] is JObject defaultNode)
            AddOptionalActionContainer(diagnostics, flow, filePath, parent, defaultNode, "actions", "default.actions", "default");
        else if (node["default"] != null)
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.NestedActionContainerInvalid, DiagnosticSeverity.Error,
                $"Action '{parent.Name}' has a default value that must be an object.", node["default"]);
    }

    private static void AddOptionalActionContainer(
        ICollection<Diagnostic> diagnostics,
        FlowDefinitionMetadata flow,
        string filePath,
        FlowNodeMetadata parent,
        JObject owner,
        string propertyName,
        string containerPath,
        string? branchName)
    {
        var token = owner[propertyName];
        if (token == null) return;

        if (token is not JObject container)
        {
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.NestedActionContainerInvalid, DiagnosticSeverity.Error,
                $"Action '{parent.Name}' has a {containerPath} value that must be an object.", token);
            return;
        }

        AddNodes(diagnostics, flow, filePath, container, "action", parent, containerPath, branchName);
    }

    private static void AddRunAfterDependencies(
        ICollection<Diagnostic> diagnostics,
        FlowDefinitionMetadata flow,
        string filePath,
        FlowNodeMetadata node,
        JToken? runAfterToken,
        HashSet<string> siblingNames)
    {
        if (runAfterToken == null) return;

        if (runAfterToken is not JObject runAfter)
        {
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.RunAfterNotObject, DiagnosticSeverity.Error,
                $"Action '{node.Name}' has a runAfter value that must be an object.", runAfterToken);
            return;
        }

        foreach (var dependencyProperty in runAfter.Properties())
        {
            IReadOnlyList<string> statuses = dependencyProperty.Value is JArray statusArray
                ? statusArray.Values<string>().Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!).ToArray()
                : Array.Empty<string>();

            node.AddRunAfter(new FlowRunAfterDependency
            {
                TargetName = dependencyProperty.Name,
                Statuses = statuses,
                JsonPath = dependencyProperty.Path
            });

            if (!siblingNames.Contains(dependencyProperty.Name))
            {
                AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.RunAfterTargetUnknown, DiagnosticSeverity.Error,
                    $"Action '{node.Name}' has a runAfter dependency on unknown sibling action '{dependencyProperty.Name}'.",
                    dependencyProperty);
            }
        }
    }

    private static void AddConnectionReferenceUsage(ICollection<Diagnostic> diagnostics, FlowDefinitionMetadata flow, string filePath, FlowNodeMetadata node, JObject nodeObject)
    {
        var connectionReferenceName = nodeObject.SelectToken("inputs.host.connectionReferenceName")?.Value<string>();
        if (string.IsNullOrWhiteSpace(connectionReferenceName)) return;

        node.AddConnectionReferenceName(connectionReferenceName!);

        if (!flow.ConnectionReferences.Any(r => string.Equals(r.Name, connectionReferenceName, StringComparison.OrdinalIgnoreCase)))
        {
            AddDiagnostic(diagnostics, filePath, FlowDiagnosticCodes.ConnectionReferenceUnknown, DiagnosticSeverity.Error,
                $"Action '{node.Name}' uses unknown connection reference '{connectionReferenceName}'.",
                nodeObject.SelectToken("inputs.host.connectionReferenceName") ?? nodeObject);
        }
    }

    private static void AddExpressionReferences(string filePath, FlowNodeMetadata node, JObject nodeObject)
    {
        foreach (var value in nodeObject.DescendantsAndSelf().OfType<JValue>())
        {
            if (IsInsideNestedActionContainer(value, nodeObject))
                continue;

            if (value.Type != JTokenType.String || value.Value is not string expression)
                continue;

            if (!expression.Contains("@") && expression.IndexOf("parameters(", StringComparison.Ordinal) < 0 && expression.IndexOf("outputs(", StringComparison.Ordinal) < 0)
                continue;

            foreach (var reference in ExtractExpressionReferences(expression, value.Path, SourceFiles.Locate(filePath, value)))
                node.AddExpressionReference(reference);
        }
    }

    private static bool IsInsideNestedActionContainer(JToken value, JObject nodeObject)
    {
        var current = value;
        while (current.Parent != null && !ReferenceEquals(current, nodeObject))
        {
            if (current.Parent is JProperty { Name: "actions", Value: JObject })
                return true;

            current = current.Parent;
        }

        return false;
    }

    private static IEnumerable<FlowExpressionReference> ExtractExpressionReferences(string expression, string jsonPath, SourceLocation source)
    {
        foreach (Match match in Regex.Matches(expression, @"(?<kind>parameters|outputs|body|variables|items|environment)\('(?<name>[^']+)'\)"))
        {
            yield return new FlowExpressionReference
            {
                Kind = match.Groups["kind"].Value,
                Name = match.Groups["name"].Value,
                Expression = expression,
                JsonPath = jsonPath,
                Source = source
            };
        }

        foreach (Match match in Regex.Matches(expression, @"(?<kind>triggerOutputs|triggerBody)\(\)"))
        {
            yield return new FlowExpressionReference
            {
                Kind = match.Groups["kind"].Value,
                Expression = expression,
                JsonPath = jsonPath,
                Source = source
            };
        }
    }

    private static void AddDiagnostic(
        ICollection<Diagnostic> diagnostics,
        string filePath,
        string code,
        DiagnosticSeverity severity,
        string message,
        JToken? source) =>
        diagnostics.Add(new Diagnostic(code, severity, message, SourceFiles.Locate(filePath, source)));

    private static void AttachFlowDefinition(Workspace workspace, FlowDefinitionMetadata flow, string filePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);
        var workflow = workspace.GetComponents(SolutionComponentTypes.Workflow).FirstOrDefault(w =>
            string.Equals(w.UniqueName, fileName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileNameWithoutExtension(w.JsonFileName), fileName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileName(w.JsonFileName), Path.GetFileName(filePath), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileNameWithoutExtension(w.XamlFileName), fileName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileName(w.XamlFileName), Path.GetFileName(filePath), StringComparison.OrdinalIgnoreCase));

        if (workflow != null)
            workflow.FlowDefinition = flow;
    }
}
