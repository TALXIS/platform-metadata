using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text.RegularExpressions;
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
            JObject root;
            try
            {
                root = LoadJsonDocument(file);
            }
            catch (JsonReaderException ex)
            {
                workspace.AddDiagnostic(ReadDiagnostics.InvalidJson(file, ex.Message, ex.LineNumber, ex.LinePosition));
                continue;
            }

            var flow = Parse(rootPath, new FlowFile(file, workspace), root);
            workspace.AddFlowDefinition(flow);
            AttachFlowDefinition(workspace, flow, file);
        }
    }

    private static FlowDefinitionMetadata Parse(string rootPath, FlowFile file, JObject root)
    {
        var flow = new FlowDefinitionMetadata
        {
            Name = Path.GetFileNameWithoutExtension(file.Path),
            FilePath = GetRelativePath(rootPath, file.Path),
            SchemaVersion = root["schemaVersion"]?.Value<string>(),
            RawJson = root.ToString(Formatting.None),
            Source = CreateSourceLocation(file.Path, root)
        };

        var properties = root["properties"] as JObject;
        if (properties == null)
        {
            AddDiagnostic(file, FlowDiagnosticCodes.PropertiesMissing, DiagnosticSeverity.Error,
                "Flow JSON must contain a properties object.", root);
        }

        AddConnectionReferences(flow, file, properties?["connectionReferences"]);
        AddDefinitionProjection(flow, file, properties?["definition"], properties ?? root);

        return flow;
    }

    private static void AddConnectionReferences(FlowDefinitionMetadata flow, FlowFile file, JToken? token)
    {
        if (token != null && token is not JObject)
        {
            AddDiagnostic(file, FlowDiagnosticCodes.ConnectionReferencesNotObject, DiagnosticSeverity.Error,
                "Flow properties.connectionReferences must be an object.", token);
            return;
        }

        if (token is not JObject connectionReferences) return;

        foreach (var property in connectionReferences.Properties())
        {
            if (property.Value is not JObject reference)
            {
                AddDiagnostic(file, FlowDiagnosticCodes.ConnectionReferenceEntryNotObject, DiagnosticSeverity.Error,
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
                Source = CreateSourceLocation(file.Path, property)
            });
        }
    }

    private static void AddDefinitionProjection(FlowDefinitionMetadata flow, FlowFile file, JToken? token, JToken fallbackSource)
    {
        if (token == null)
        {
            AddDiagnostic(file, FlowDiagnosticCodes.DefinitionInvalid, DiagnosticSeverity.Error,
                "Flow JSON must contain properties.definition.", fallbackSource);
            return;
        }

        if (token is not JObject definition)
        {
            AddDiagnostic(file, FlowDiagnosticCodes.DefinitionInvalid, DiagnosticSeverity.Error,
                "Flow properties.definition must be an object.", token);
            return;
        }

        flow.FlowSchema = definition["$schema"]?.Value<string>();
        flow.ContentVersion = definition["contentVersion"]?.Value<string>();
        AddRootNodes(flow, file, definition, "triggers", "trigger");
        AddRootNodes(flow, file, definition, "actions", "action");
    }

    private static void AddRootNodes(FlowDefinitionMetadata flow, FlowFile file, JObject definition, string propertyName, string kind)
    {
        var token = definition[propertyName];
        if (token == null)
        {
            AddDiagnostic(file, FlowDiagnosticCodes.NodeContainerInvalid, DiagnosticSeverity.Warning,
                $"Flow definition does not contain a {propertyName} object.", definition);
            return;
        }

        if (token is not JObject container)
        {
            AddDiagnostic(file, FlowDiagnosticCodes.NodeContainerInvalid, DiagnosticSeverity.Error,
                $"Flow definition {propertyName} value must be an object.", token);
            return;
        }

        AddNodes(flow, file, container, kind, null, propertyName, null);
    }

    private static void AddNodes(
        FlowDefinitionMetadata flow,
        FlowFile file,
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
                AddDiagnostic(file, FlowDiagnosticCodes.NodeNotObject, DiagnosticSeverity.Error,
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
                Source = CreateSourceLocation(file.Path, property)
            };

            if (node.Description is { Length: > MaxNodeDescriptionLength })
            {
                AddDiagnostic(file, FlowDiagnosticCodes.DescriptionTooLong, DiagnosticSeverity.Error,
                    $"{kind} '{node.Name}' has a description of {node.Description.Length} characters; the maximum allowed length is {MaxNodeDescriptionLength}.",
                    nodeObject["description"]);
            }

            AddRunAfterDependencies(flow, file, node, nodeObject["runAfter"], siblingNames);
            AddConnectionReferenceUsage(flow, file, node, nodeObject);
            AddExpressionReferences(file, node, nodeObject);

            if (string.Equals(kind, "trigger", StringComparison.Ordinal))
                flow.AddTrigger(node);
            else if (parent == null)
                flow.AddAction(node);
            else
                parent.AddChild(node);

            if (string.Equals(kind, "action", StringComparison.Ordinal))
                AddNestedActionContainers(flow, file, node, nodeObject);
        }
    }

    private static void AddNestedActionContainers(FlowDefinitionMetadata flow, FlowFile file, FlowNodeMetadata parent, JObject node)
    {
        AddOptionalActionContainer(flow, file, parent, node, "actions", "actions", null);

        if (node["else"] is JObject elseNode)
            AddOptionalActionContainer(flow, file, parent, elseNode, "actions", "else.actions", "else");
        else if (node["else"] != null)
            AddDiagnostic(file, FlowDiagnosticCodes.NestedActionContainerInvalid, DiagnosticSeverity.Error,
                $"Action '{parent.Name}' has an else value that must be an object.", node["else"]);

        if (node["cases"] is JObject cases)
        {
            foreach (var caseProperty in cases.Properties())
            {
                if (caseProperty.Value is not JObject caseNode)
                {
                    AddDiagnostic(file, FlowDiagnosticCodes.NestedActionContainerInvalid, DiagnosticSeverity.Error,
                        $"Switch case '{caseProperty.Name}' must be an object.", caseProperty);
                    continue;
                }

                AddOptionalActionContainer(flow, file, parent, caseNode, "actions", $"cases.{caseProperty.Name}.actions", caseProperty.Name);
            }
        }
        else if (node["cases"] != null)
        {
            AddDiagnostic(file, FlowDiagnosticCodes.NestedActionContainerInvalid, DiagnosticSeverity.Error,
                $"Action '{parent.Name}' has a cases value that must be an object.", node["cases"]);
        }

        if (node["default"] is JObject defaultNode)
            AddOptionalActionContainer(flow, file, parent, defaultNode, "actions", "default.actions", "default");
        else if (node["default"] != null)
            AddDiagnostic(file, FlowDiagnosticCodes.NestedActionContainerInvalid, DiagnosticSeverity.Error,
                $"Action '{parent.Name}' has a default value that must be an object.", node["default"]);
    }

    private static void AddOptionalActionContainer(
        FlowDefinitionMetadata flow,
        FlowFile file,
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
            AddDiagnostic(file, FlowDiagnosticCodes.NestedActionContainerInvalid, DiagnosticSeverity.Error,
                $"Action '{parent.Name}' has a {containerPath} value that must be an object.", token);
            return;
        }

        AddNodes(flow, file, container, "action", parent, containerPath, branchName);
    }

    private static void AddRunAfterDependencies(
        FlowDefinitionMetadata flow,
        FlowFile file,
        FlowNodeMetadata node,
        JToken? runAfterToken,
        HashSet<string> siblingNames)
    {
        if (runAfterToken == null) return;

        if (runAfterToken is not JObject runAfter)
        {
            AddDiagnostic(file, FlowDiagnosticCodes.RunAfterNotObject, DiagnosticSeverity.Error,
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
                AddDiagnostic(file, FlowDiagnosticCodes.RunAfterTargetUnknown, DiagnosticSeverity.Error,
                    $"Action '{node.Name}' has a runAfter dependency on unknown sibling action '{dependencyProperty.Name}'.",
                    dependencyProperty);
            }
        }
    }

    private static void AddConnectionReferenceUsage(FlowDefinitionMetadata flow, FlowFile file, FlowNodeMetadata node, JObject nodeObject)
    {
        var connectionReferenceName = nodeObject.SelectToken("inputs.host.connectionReferenceName")?.Value<string>();
        if (string.IsNullOrWhiteSpace(connectionReferenceName)) return;

        node.AddConnectionReferenceName(connectionReferenceName!);

        if (!flow.ConnectionReferences.Any(r => string.Equals(r.Name, connectionReferenceName, StringComparison.OrdinalIgnoreCase)))
        {
            AddDiagnostic(file, FlowDiagnosticCodes.ConnectionReferenceUnknown, DiagnosticSeverity.Error,
                $"Action '{node.Name}' uses unknown connection reference '{connectionReferenceName}'.",
                nodeObject.SelectToken("inputs.host.connectionReferenceName") ?? nodeObject);
        }
    }

    private static void AddExpressionReferences(FlowFile file, FlowNodeMetadata node, JObject nodeObject)
    {
        foreach (var value in nodeObject.DescendantsAndSelf().OfType<JValue>())
        {
            if (IsInsideNestedActionContainer(value, nodeObject))
                continue;

            if (value.Type != JTokenType.String || value.Value is not string expression)
                continue;

            if (!expression.Contains("@") && expression.IndexOf("parameters(", StringComparison.Ordinal) < 0 && expression.IndexOf("outputs(", StringComparison.Ordinal) < 0)
                continue;

            foreach (var reference in ExtractExpressionReferences(expression, value.Path, CreateSourceLocation(file.Path, value)))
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
        FlowDefinitionMetadata flow,
        FlowFile file,
        string code,
        DiagnosticSeverity severity,
        string message,
        JToken? source,
        string? relatedName = null)
    {
        var diagnostic = new Diagnostic(code, severity, message, CreateSourceLocation(filePath, source));
        flow.AddDiagnostic(new FlowDiagnostic(diagnostic, source?.Path, relatedName));
    }

    private static void AttachFlowDefinition(Workspace workspace, FlowDefinitionMetadata flow, string filePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);
        var workflow = workspace.Workflows.FirstOrDefault(w =>
            string.Equals(w.UniqueName, fileName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileNameWithoutExtension(w.JsonFileName), fileName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileName(w.JsonFileName), Path.GetFileName(filePath), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileNameWithoutExtension(w.XamlFileName), fileName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileName(w.XamlFileName), Path.GetFileName(filePath), StringComparison.OrdinalIgnoreCase));

        if (workflow != null)
            workflow.FlowDefinition = flow;
    }

    private static JObject LoadJsonDocument(string filePath)
    {
        using var textReader = File.OpenText(filePath);
        using var jsonReader = new JsonTextReader(textReader)
        {
            DateParseHandling = DateParseHandling.None
        };

        return JObject.Load(jsonReader, new JsonLoadSettings
        {
            CommentHandling = CommentHandling.Ignore,
            LineInfoHandling = LineInfoHandling.Load
        });
    }

    private static SourceLocation CreateSourceLocation(string filePath, JToken? source)
    {
        if (source is IJsonLineInfo lineInfo && lineInfo.HasLineInfo())
            return new SourceLocation(filePath, lineInfo.LineNumber, lineInfo.LinePosition);

        return new SourceLocation(filePath, 1, 1);
    }

    private static string GetRelativePath(string rootPath, string filePath)
    {
        return filePath.Substring(rootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Length + 1);
    }
}
