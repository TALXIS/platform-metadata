using TALXIS.Platform.Metadata;
using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Serialization.Xml;
using TALXIS.Platform.Metadata.Validation;

namespace TALXIS.Platform.Metadata.Tests;

/// <summary>
/// Flow definition problems are core <see cref="Diagnostic"/>s with FLOW codes, from the reader to the validator.
/// </summary>
public class FlowDiagnosticTests
{
    // No triggers object (FLOW005, a warning) and a runAfter on an action that does not exist (FLOW009, an error).
    private const string FlowJson = """
        {
          "properties": {
            "connectionReferences": {},
            "definition": {
              "actions": {
                "Compose": {
                  "type": "Compose",
                  "runAfter": {
                    "Missing_action": [
                      "Succeeded"
                    ]
                  }
                }
              }
            }
          }
        }
        """;

    [Fact]
    public void Reader_ReportsFlowProblemsInTheWorkspaceDiagnostics()
    {
        using var solution = new TempFlowSolution(FlowJson);

        var workspace = new XmlWorkspaceReader().Load(solution.Root);

        Assert.Single(workspace.FlowDefinitions);
        var warning = Assert.Single(workspace.Diagnostics, d => d.Code == FlowDiagnosticCodes.NodeContainerInvalid);
        Assert.Equal(DiagnosticSeverity.Warning, warning.Severity);
        Assert.Equal("Flow definition does not contain a triggers object.", warning.Message);
        Assert.Equal(new SourceLocation(solution.FlowFile, 4, 19), warning.Location);

        var error = Assert.Single(workspace.Diagnostics, d => d.Code == FlowDiagnosticCodes.RunAfterTargetUnknown);
        Assert.Equal(DiagnosticSeverity.Error, error.Severity);
        Assert.Equal("Action 'Compose' has a runAfter dependency on unknown sibling action 'Missing_action'.", error.Message);
        Assert.Equal(solution.FlowFile, error.Location!.FilePath);
        Assert.Equal(9, error.Location.Line);

        Assert.Equal(2, workspace.Diagnostics.Count);
    }

    [Fact]
    public void Validator_ReportsFlowWarningAndErrorOnceWithTheirCodes()
    {
        using var solution = new TempFlowSolution(FlowJson);

        var flowResults = new WorkspaceValidator().ValidateDirectory(solution.Root).Diagnostics
            .Where(r => r.Code.StartsWith("FLOW", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(2, flowResults.Count);
        var warning = Assert.Single(flowResults, r => r.Code == FlowDiagnosticCodes.NodeContainerInvalid);
        Assert.Equal(DiagnosticSeverity.Warning, warning.Severity);
        Assert.Equal("Flow definition does not contain a triggers object.", warning.Message);
        Assert.Equal(new SourceLocation(solution.FlowFile, 4, 19), warning.Location);

        var error = Assert.Single(flowResults, r => r.Code == FlowDiagnosticCodes.RunAfterTargetUnknown);
        Assert.Equal(DiagnosticSeverity.Error, error.Severity);
        Assert.Equal(9, error.Location!.Line);
    }

    [Fact]
    public void Validator_ReportsInvalidFlowJsonOnce()
    {
        using var solution = new TempFlowSolution("{ \"properties\": ");

        var diagnostics = new WorkspaceValidator().ValidateDirectory(solution.Root).Diagnostics
            .Where(r => r.Location?.FilePath == solution.FlowFile)
            .ToList();

        var malformed = Assert.Single(diagnostics);
        Assert.Equal(ReadDiagnosticCodes.MalformedDocument, malformed.Code);
        Assert.Equal(DiagnosticSeverity.Error, malformed.Severity);
        Assert.NotNull(malformed.Location!.Line);
    }

    [Theory]
    [InlineData(FlowDiagnosticCodes.PropertiesMissing, "FLOW001")]
    [InlineData(FlowDiagnosticCodes.ConnectionReferencesNotObject, "FLOW002")]
    [InlineData(FlowDiagnosticCodes.ConnectionReferenceEntryNotObject, "FLOW003")]
    [InlineData(FlowDiagnosticCodes.DefinitionInvalid, "FLOW004")]
    [InlineData(FlowDiagnosticCodes.NodeContainerInvalid, "FLOW005")]
    [InlineData(FlowDiagnosticCodes.NodeNotObject, "FLOW006")]
    [InlineData(FlowDiagnosticCodes.NestedActionContainerInvalid, "FLOW007")]
    [InlineData(FlowDiagnosticCodes.RunAfterNotObject, "FLOW008")]
    [InlineData(FlowDiagnosticCodes.RunAfterTargetUnknown, "FLOW009")]
    [InlineData(FlowDiagnosticCodes.ConnectionReferenceUnknown, "FLOW010")]
    [InlineData(FlowDiagnosticCodes.DescriptionTooLong, "FLOW011")]
    public void FlowCodes_KeepTheirValues(string code, string expected)
    {
        Assert.Equal(expected, code);
    }

    private sealed class TempFlowSolution : IDisposable
    {
        public TempFlowSolution(string flowJson)
        {
            Root = Path.Combine(Path.GetTempPath(), $"flow-diagnostics-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path.Combine(Root, "Workflows"));
            FlowFile = Path.Combine(Root, "Workflows", "flow.json");
            File.WriteAllText(FlowFile, flowJson);
        }

        public string Root { get; }

        public string FlowFile { get; }

        public void Dispose()
        {
            if (Directory.Exists(Root)) Directory.Delete(Root, true);
        }
    }
}
