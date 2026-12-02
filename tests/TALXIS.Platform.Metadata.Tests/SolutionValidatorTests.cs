using TALXIS.Platform.Metadata;
using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Components.Attributes;
using TALXIS.Platform.Metadata.Serialization.Xml;
using TALXIS.Platform.Metadata.Validation;

namespace TALXIS.Platform.Metadata.Tests;

public class SolutionValidatorTests
{
    private static readonly string SamplePath = Path.Combine(AppContext.BaseDirectory, "TestData", "SampleWorkspace");

    [Fact]
    public void Validate_NonExistentPath_ReturnsError()
    {
        var report = new SolutionValidator().Validate("/nonexistent/path/that/does/not/exist");

        Assert.True(report.ErrorCount > 0);
        Assert.Null(report.Workspace);
        Assert.Contains(report.Results, r =>
            r.Severity == ValidationSeverity.Error && r.Message.Contains("Directory not found"));
    }

    [Fact]
    public void Validate_SampleSolution_LoadsWorkspaceAndSummary()
    {
        var report = new SolutionValidator().Validate(SamplePath);

        Assert.NotNull(report.Workspace);
        Assert.NotNull(report.LoadedComponents);
        Assert.True(report.LoadedComponents.Total > 0);
        Assert.DoesNotContain(report.Results, r => r.Message.Contains("No Other/Solution.xml"));
    }

    [Fact]
    public void Validate_MissingSolutionManifest_ReportsWarning()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"sol-test-manifest-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(tempDir);

            var report = new SolutionValidator().Validate(tempDir);

            Assert.Contains(report.Results, r =>
                r.Severity == ValidationSeverity.Warning && r.Message.Contains("No Other/Solution.xml"));
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void CmtDataSchemaRules_NotPartOfSolutionValidation()
    {
        // CMT packages ship in PD packages, never inside a solution, so the
        // updateCompare rule belongs to workspace/pd-package validation only.
        var tempDir = Path.Combine(Path.GetTempPath(), $"sol-test-cmt-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(Path.Combine(tempDir, "Data"));
            File.WriteAllText(Path.Combine(tempDir, "Data", "data_schema.xml"), """
                <entities>
                  <entity name="talxis_configuration">
                    <fields>
                      <field name="talxis_configurationid" type="guid" primaryKey="true" />
                    </fields>
                  </entity>
                </entities>
                """);

            var report = new SolutionValidator().Validate(tempDir);

            Assert.DoesNotContain(report.Results, r => r.Code == ValidationDiagnostics.CmtEntityMissingUpdateCompare);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void RelationshipRules_NotPartOfSolutionValidation()
    {
        var ws = new Workspace("test");
        var entity = new EntityMetadata { LogicalName = "pba_child" };
        entity.AddAttribute(new LookupAttributeMetadata { LogicalName = "pba_lookup", IsCustomAttribute = true });
        ws.AddEntity(entity);
        ws.AddRelationship(new OneToManyRelationshipMetadata
        {
            SchemaName = "pba_parent_pba_child",
            ReferencedEntity = "pba_parent",
            ReferencedAttribute = "pba_parentid",
            ReferencingEntity = "pba_child",
            ReferencingAttribute = "pba_missing",
        });

        var missingDir = Path.Combine(Path.GetTempPath(), $"sol-test-none-{Guid.NewGuid():N}");
        var results = new SolutionValidator().Validate(ws, missingDir).Results;

        Assert.DoesNotContain(results, r => r.Message.Contains("pba_missing"));
        Assert.DoesNotContain(results, r => r.Message.Contains("[Relationship]"));
    }

    // A record of a solution-aware table as SolutionPackager unpacks it from a Dataverse export.
    private const string RecordPath = "udpp_fileexplorerconfigurations/udpp_sharepoint_account_files/udpp_fileexplorerconfiguration.xml";
    private const string RecordXml = """
        <udpp_fileexplorerconfiguration udpp_uniquename="udpp_sharepoint_account_files">
          <iscustomizable>1</iscustomizable>
          <statecode>0</statecode>
          <statuscode>1</statuscode>
          <udpp_boundentitylogicalname>account</udpp_boundentitylogicalname>
          <udpp_fileprovider>100000000</udpp_fileprovider>
          <udpp_name>SharePoint Account Files</udpp_name>
          <udpp_storagepath>/sites/udpp/Shared Documents/Accounts</udpp_storagepath>
        </udpp_fileexplorerconfiguration>
        """;

    [Fact]
    public void SolutionAwareRecordFile_IsNotSchemaValidated()
    {
        var results = ValidateFiles((RecordPath, RecordXml));

        Assert.DoesNotContain(results, r => r.FilePath != null && r.FilePath.EndsWith("udpp_fileexplorerconfiguration.xml"));
    }

    [Fact]
    public void ScfComponentFile_WithExtraAttributesAndSiblingFiles_IsNotSchemaValidated()
    {
        var results = ValidateFiles(
            ("bots/tst_assistant/bot.xml", """<bot schemaname="tst_assistant" componenttype="0"><name>Assistant</name></bot>"""),
            ("bots/tst_assistant/configuration.json", "{}"));

        Assert.DoesNotContain(results, r => r.FilePath != null && r.FilePath.Contains("tst_assistant"));
    }

    [Fact]
    public void NestedChildComponentFile_IsNotSchemaValidated()
    {
        // Generative page (SCF) files as Dataverse exports them: each file is a child component inside its project's folder.
        const string projectId = "3f2a7c1e-5b4d-4e8f-9a6b-1c2d3e4f5a6b";
        const string fileId = "8d9e0f1a-2b3c-4d5e-8f60-7182a3b4c5d6";
        var results = ValidateFiles(
            ($"uxagentprojects/{projectId}/uxagentproject.xml",
             $"""<uxagentproject uxagentprojectid="{projectId}"><iscustomizable>1</iscustomizable><name>Orders</name><statecode>0</statecode><statuscode>1</statuscode></uxagentproject>"""),
            ($"uxagentprojects/{projectId}/uxagentprojectfiles/{fileId}/uxagentprojectfile.xml",
             $"""<uxagentprojectfile uxagentprojectfileid="{fileId}"><filecontent mimetype="text/plain">page.tsx</filecontent><filename>src/pages/page.tsx</filename><statecode>0</statecode><statuscode>1</statuscode></uxagentprojectfile>"""));

        Assert.DoesNotContain(results, r => r.FilePath != null && r.FilePath.Contains(projectId));
    }

    // Layouts Dataverse's source-control export writes (GenericExportHandler / ExportKeyHelper.CalculateFilePath).
    [Theory]
    [InlineData("tst_widgets/6f4d6c2e-0d1b-4f43-9a51-2a0c1b7e3c10/tst_widget.xml",
        """<tst_widget tst_widgetid="6f4d6c2e-0d1b-4f43-9a51-2a0c1b7e3c10"><tst_name>No export key</tst_name></tst_widget>""")]
    [InlineData("tst_widgets/Default%20widget/tst_widget.xml",
        """<tst_widget tst_name="Default widget"><statecode>0</statecode></tst_widget>""")]
    [InlineData("tst_widgets/tst_code=W1,tst_region=EU/tst_widget.xml",
        """<tst_widget tst_region="EU" tst_code="W1"><statecode>0</statecode></tst_widget>""")]
    [InlineData("tst_widgets/tst_code=W1,tst_region=EU/tst_widget.xml",
        """<tst_widget componenttype="0" tst_region="EU" tst_code="W1"><statecode>0</statecode></tst_widget>""")]
    [InlineData("Assets/tst_widgets.xml",
        """<tst_widgets><tst_widget tst_code="W1"><statecode>0</statecode></tst_widget></tst_widgets>""")]
    public void ComponentDataFile_IsNotSchemaValidated(string path, string xml)
    {
        var results = ValidateFiles((path, xml));

        Assert.DoesNotContain(results, r => r.FilePath != null && r.FilePath.EndsWith(Path.GetFileName(path)));
    }

    [Theory]
    [InlineData("udpp_fileexplorerconfigurations/udpp_sharepoint_account_files/udpp_other.xml", "root element differs from the file name")]
    [InlineData("udpp_fileexplorerconfigurations/udpp_other_files/udpp_fileexplorerconfiguration.xml", "no root attribute matches the folder")]
    [InlineData("udpp_fileexplorerconfigurations/udpp_fileexplorerconfiguration.xml", "not in a <folder>/<key> subfolder")]
    [InlineData("Assets/udpp_other.xml", "root element differs from the Assets file name")]
    [InlineData("udpp_fileexplorerconfigurations/udpp_sharepoint_account_files/UDPP_FileExplorerConfiguration.xml", "root element differs from the file name in case")]
    [InlineData("udpp_more/udpp_fileexplorerconfigurations/udpp_sharepoint_account_files/udpp_fileexplorerconfiguration.xml", "even number of segments: no <entity set>/<key> pair layout")]
    public void UndeclaredRootOutsideComponentDataLayout_ReportsNoSchemaWarning(string path, string because)
    {
        var results = ValidateFiles((path, RecordXml));

        var finding = Assert.Single(results, r => r.FilePath != null && r.FilePath.EndsWith(Path.GetFileName(path)));
        Assert.True(finding.Severity == ValidationSeverity.Warning, because);
        Assert.Equal(ValidationDiagnostics.SchemaNotFound, finding.Code);
    }

    [Theory]
    [InlineData("Assets/tst_widgets.xml", """<x:tst_widgets xmlns:x="urn:tst"><x:tst_widget /></x:tst_widgets>""")]
    [InlineData("Assets/solutioncomponentconfigurations.xml", """<SolutionComponentConfigurations />""")]
    public void ComponentDataLayout_WithNamespacedOrMiscasedRoot_ReportsNoSchemaWarning(string path, string xml)
    {
        var results = ValidateFiles((path, xml));

        Assert.Contains(results, r => r.Code == ValidationDiagnostics.SchemaNotFound && r.FilePath!.EndsWith(Path.GetFileName(path)));
    }

    [Fact]
    public void ComponentInstanceShapedFile_WithDeclaredRoot_IsStillSchemaValidated()
    {
        // The option set root is declared by OptionSet.xsd, so matching the component instance shape
        // must not exempt it from validation.
        var results = ValidateFiles(("tst_choices/tst_color/optionset.xml", """<optionset Name="tst_color"><tst_bogus /></optionset>"""));

        Assert.Contains(results, r => r.Severity == ValidationSeverity.Error && r.FilePath != null && r.FilePath.EndsWith("optionset.xml"));
    }

    [Theory]
    [InlineData("SampleWorkspace")]
    [InlineData("SavedQueryWorkspace")]
    public void KnownComponentFiles_AllHaveADeclaredRootElement(string workspace)
    {
        // TXM037 is only a warning, so a root element dropped from the XSDs would no longer fail validation on its own.
        var report = new SolutionValidator().Validate(Path.Combine(AppContext.BaseDirectory, "TestData", workspace));

        Assert.DoesNotContain(report.Results, r => r.Code == ValidationDiagnostics.SchemaNotFound);
    }

    private static IReadOnlyList<ValidationResult> ValidateFiles(params (string RelativePath, string Content)[] files)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"sol-test-files-{Guid.NewGuid():N}");
        try
        {
            foreach (var (relativePath, content) in files)
            {
                var fullPath = Path.Combine(tempDir, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                File.WriteAllText(fullPath, content);
            }

            return new SolutionValidator().Validate(tempDir).Results
                .Where(r => r.Stage == ValidationStage.Schema || r.Stage == ValidationStage.Json)
                .ToList();
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }
}
