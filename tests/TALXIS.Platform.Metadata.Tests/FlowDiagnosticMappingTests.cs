using TALXIS.Platform.Metadata;
using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Serialization.Xml;
using TALXIS.Platform.Metadata.Validation;

namespace TALXIS.Platform.Metadata.Tests;

/// <summary>
/// Flow definition problems are reported as core <see cref="Diagnostic"/>s, mapped to <see cref="ValidationResult"/>s,
/// and still readable for one release through the obsolete <c>FlowDiagnostic</c>.
/// </summary>
public class FlowDiagnosticMappingTests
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
    public void Reader_ReportsFlowProblemsAsCoreDiagnostics()
    {
        using var solution = new TempFlowSolution(FlowJson);

        var flow = Assert.Single(new XmlWorkspaceReader().Load(solution.Root).FlowDefinitions);

        var warning = Assert.Single(flow.Findings, f => f.Diagnostic.Code == FlowDiagnosticCodes.NodeContainerInvalid);
        Assert.Equal(DiagnosticSeverity.Warning, warning.Diagnostic.Severity);
        Assert.Equal("Flow definition does not contain a triggers object.", warning.Diagnostic.Message);
        Assert.Equal(new SourceLocation(solution.FlowFile, 4, 19), warning.Diagnostic.Location);
        Assert.Equal("properties.definition", warning.JsonPath);
        Assert.Null(warning.RelatedName);

        var error = Assert.Single(flow.Findings, f => f.Diagnostic.Code == FlowDiagnosticCodes.RunAfterTargetUnknown);
        Assert.Equal(DiagnosticSeverity.Error, error.Diagnostic.Severity);
        Assert.Equal("Action 'Compose' has a runAfter dependency on unknown sibling action 'Missing_action'.", error.Diagnostic.Message);
        Assert.Equal(solution.FlowFile, error.Diagnostic.Location!.FilePath);
        Assert.Equal(9, error.Diagnostic.Location.Line);
        Assert.Equal("properties.definition.actions.Compose.runAfter.Missing_action", error.JsonPath);
        Assert.Equal("Missing_action", error.RelatedName);
        Assert.Equal(error.Diagnostic.ToString(), error.ToString());

        Assert.Equal(2, flow.Findings.Count);
    }

#pragma warning disable CS0618 // The obsolete FlowDiagnostic API is what these tests cover.
    [Fact]
    public void ObsoleteDiagnostics_CarryTheSameValuesAsFindings()
    {
        using var solution = new TempFlowSolution(FlowJson);

        var flow = Assert.Single(new XmlWorkspaceReader().Load(solution.Root).FlowDefinitions);

        Assert.Equal(flow.Findings.Count, flow.Diagnostics.Count);
        foreach (var (finding, legacy) in flow.Findings.Zip(flow.Diagnostics))
        {
            Assert.Equal(finding.Diagnostic.Code, legacy.Code);
            Assert.Equal(finding.Diagnostic.Message, legacy.Message);
            Assert.Equal(finding.Diagnostic.Location!.FilePath, legacy.FilePath);
            Assert.Equal(finding.Diagnostic.Location.Line, legacy.Line);
            Assert.Equal(finding.Diagnostic.Location.Column, legacy.Column);
            Assert.Equal(finding.JsonPath, legacy.JsonPath);
            Assert.Equal(finding.RelatedName, legacy.RelatedName);
        }
    }

    [Fact]
    public void ObsoleteDiagnostics_MapSeverityByMeaningNotByNumber()
    {
        // FlowDiagnosticSeverity is ordered Warning, Error and DiagnosticSeverity Error, Warning: a cast would swap them.
        using var solution = new TempFlowSolution(FlowJson);

        var flow = Assert.Single(new XmlWorkspaceReader().Load(solution.Root).FlowDefinitions);

        Assert.Equal(FlowDiagnosticSeverity.Warning, Assert.Single(flow.Diagnostics, d => d.Code == "FLOW005").Severity);
        Assert.Equal(FlowDiagnosticSeverity.Error, Assert.Single(flow.Diagnostics, d => d.Code == "FLOW009").Severity);
    }
#pragma warning restore CS0618

    [Theory]
    [InlineData(DiagnosticSeverity.Error, ValidationSeverity.Error)]
    [InlineData(DiagnosticSeverity.Warning, ValidationSeverity.Warning)]
    public void DiagnosticSeverity_MapsToValidationSeverity(DiagnosticSeverity severity, ValidationSeverity expected)
    {
        Assert.Equal(expected, DiagnosticResults.ToValidationSeverity(severity));
    }

    [Fact]
    public void FlowDiagnostic_MapsToFlowStageResult()
    {
        var diagnostic = new Diagnostic("FLOW009", DiagnosticSeverity.Error, "Action 'A' has a runAfter dependency on unknown sibling action 'B'.",
            new SourceLocation("/src/Workflows/flow.json", 12, 7));

        var result = DiagnosticResults.FromFlowDiagnostic(diagnostic);

        Assert.Equal(ValidationSeverity.Error, result.Severity);
        Assert.Equal("Flow FLOW009: Action 'A' has a runAfter dependency on unknown sibling action 'B'.", result.Message);
        Assert.Equal("/src/Workflows/flow.json", result.FilePath);
        Assert.Equal(12, result.Line);
        Assert.Equal(7, result.Column);
        Assert.Equal(ValidationStage.Flow, result.Stage);
        Assert.Equal(ValidationDiagnostics.Unclassified, result.Code);
    }

    [Fact]
    public void Diagnostic_WithoutLocation_MapsToResultWithoutLocation()
    {
        var result = DiagnosticResults.FromDiagnostic(new Diagnostic("FLOW001", DiagnosticSeverity.Warning, "m"), "message");

        Assert.Equal(ValidationSeverity.Warning, result.Severity);
        Assert.Equal("message", result.Message);
        Assert.Null(result.FilePath);
        Assert.Null(result.Line);
        Assert.Null(result.Column);
    }

    [Fact]
    public void Diagnostic_InTextWithoutFile_MapsToResultWithoutFilePath()
    {
        var result = DiagnosticResults.FromDiagnostic(
            new Diagnostic("TXQ001", DiagnosticSeverity.Error, "m", new SourceLocation("", 1, 5)), "message");

        Assert.Null(result.FilePath);
        Assert.Equal(1, result.Line);
        Assert.Equal(5, result.Column);
    }

    [Fact]
    public void Validator_ReportsFlowWarningAndErrorWithTheirSeverities()
    {
        using var solution = new TempFlowSolution(FlowJson);

        var flowResults = new WorkspaceValidator().ValidateDirectory(solution.Root).Results
            .Where(r => r.Stage == ValidationStage.Flow)
            .ToList();

        Assert.Equal(2, flowResults.Count);
        var warning = Assert.Single(flowResults, r => r.Message == "[Flow] Flow FLOW005: Flow definition does not contain a triggers object.");
        Assert.Equal(ValidationSeverity.Warning, warning.Severity);
        Assert.Equal(solution.FlowFile, warning.FilePath);
        Assert.Equal(4, warning.Line);
        Assert.Equal(19, warning.Column);

        var error = Assert.Single(flowResults, r => r.Message.StartsWith("[Flow] Flow FLOW009: ", StringComparison.Ordinal));
        Assert.Equal(ValidationSeverity.Error, error.Severity);
        Assert.Equal(9, error.Line);
    }

    [Theory]
    [InlineData(FlowDiagnosticCodes.PropertiesMissing, "FLOW001")]
    [InlineData(FlowDiagnosticCodes.ConnectionReferencesNotObject, "FLOW002")]
    [InlineData(FlowDiagnosticCodes.ConnectionReferenceNotObject, "FLOW003")]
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
