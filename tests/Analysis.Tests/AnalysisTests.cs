using System.IO.Compression;
using AlgoVision.AI.Configuration;
using AlgoVision.AI.Services;
using AlgoVision.Analysis.Contracts.Client;
using AlgoVision.Analysis.Contracts.Models;
using AlgoVision.Analysis.Contracts.Requests;
using AlgoVision.Analysis.Contracts.Responses;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using AlgoVision.Engine.ArchitectureDesign;
using AlgoVision.Reporting.Exporters;
using AlgoVision.Reporting.Services;
using Xunit;

namespace AlgoVision.Analysis.Tests;

public class AnalysisTests
{
    [Fact]
    public void SourceSafetyValidator_RejectsUnsafeUrlsAndZipSlip()
    {
        Assert.Throws<SecurityValidationException>(() => SourceSafetyValidator.ValidatePublicGitHubUrl("http://github.com/a/b"));
        Assert.Throws<SecurityValidationException>(() => SourceSafetyValidator.ValidatePublicGitHubUrl("https://user:token@github.com/a/b"));
        Assert.Throws<SecurityValidationException>(() => SourceSafetyValidator.ValidatePublicGitHubUrl("https://localhost/a/b"));
        SourceSafetyValidator.ValidatePublicGitHubUrl("https://github.com/dotnet/runtime");

        var zipPath = Path.Combine(Path.GetTempPath(), $"unsafe_{Guid.NewGuid():N}.zip");
        try
        {
            using (var z = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                var entry = z.CreateEntry("../escape.cs");
                using var w = new StreamWriter(entry.Open());
                w.Write("class Evil {}");
            }

            Assert.Throws<SecurityValidationException>(() => SourceSafetyValidator.ReadZipSafely(zipPath));
        }
        finally
        {
            if (File.Exists(zipPath)) File.Delete(zipPath);
        }
    }

    [Fact]
    public void LocalStaticAnalyzer_And_ArchitectureEngine_DetectComplexityCyclesAndSecurityWithConfidence()
    {
        var files = new[]
        {
            new SafeSourceFile("src/AlgoVision.UI/LeakyForm.cs",
                "using AlgoVision.DataAccess;\nclass LeakyForm {\n" +
                "  public void Run(string id) {\n" +
                "    var q = \"SELECT * FROM Users WHERE id=\" + id;\n" +
                "    if (id != null) { if (id.Length > 1) { if (id == \"a\") { } } }\n" +
                "    switch(id) { case \"1\": break; case \"2\": break; case \"3\": break; case \"4\": break; case \"5\": break; case \"6\": break; }\n" +
                "  }\n}", 300),
            new SafeSourceFile("src/AlgoVision.DataAccess/CycleHelper.cs",
                "using AlgoVision.UI;\nclass CycleHelper { }", 50)
        };

        var analyzer = new LocalStaticAnalyzer();
        var resp = analyzer.AnalyzeFiles(files);
        Assert.Single(resp.LanguageInventory);
        Assert.Equal("C#", resp.LanguageInventory[0].Language);
        Assert.NotEmpty(resp.DependencyGraph.Cycles);

        var engine = new ArchitectureDesignEngine();
        engine.EvaluateRules(resp, files);
        Assert.Contains(resp.Findings, f => f.RuleId == "DEP-CYCLE-001");
        Assert.Contains(resp.Findings, f => f.RuleId == "ARCH-LAYER-001");
        Assert.Contains(resp.Findings, f => f.RuleId == "SEC-SQLI-001");
        Assert.Contains(resp.Findings, f => f.RuleId == "PATTERN-OCP-001");
    }

    [Theory]
    [InlineData("Kütüphane Randevu Sistemi", "Öğrenciler çalışma masaları için randevu alabilsin ve iptal edebilsin.", "class Appointment {", "class Student {", "class Desk {")]
    [InlineData("Çoklu Kargo Takip", "Birden fazla kargo firmasıyla gönderi takibi.", "class Shipment {", "class Company {", "IShipmentProvider <|.. ShipmentProviderA")]
    [InlineData("Online Restoran", "Müşteriler sipariş verip ödeme yapsın.", "class Order {", "class Customer {", "class IPaymentProvider {")]
    [InlineData("Arı Kovanı İzleme", "Sıcaklığı kaydeden masaüstü uygulaması.", "class Ari {", "class AriService {", "class IAriRepository {")]
    public void IdeaArchitectureGenerator_NamesDiagramsAfterTheIdea(string title, string idea, params string[] expected)
    {
        var option = new IdeaArchitectureGenerator().AnalyzeIdea(new IdeaAnalysisInputDto(title, idea, null, null)).Options[0];
        Assert.All(expected, text => Assert.Contains(text, option.UmlClassMermaid));
    }

    [Theory]
    [InlineData("Odak süresini ölçen masaüstü programı", "class Room {")]
    [InlineData("Odak süresini ölçen masaüstü programı", "class Desk {")]
    [InlineData("Hastanelerin listesini gösteren program", "class Patient {")]
    public void IdeaArchitectureGenerator_IgnoresWordsThatOnlyStartLikeAConcept(string idea, string unexpected)
    {
        var option = new IdeaArchitectureGenerator().AnalyzeIdea(new IdeaAnalysisInputDto("Deneme", idea, null, null)).Options[0];
        Assert.DoesNotContain(unexpected, option.UmlClassMermaid);
    }

    [Fact]
    public void IdeaArchitectureGenerator_FlagsAmbiguitiesAndBuildsOptionsWithUml()
    {
        var gen = new IdeaArchitectureGenerator();
        var result = gen.AnalyzeIdea(new IdeaAnalysisInputDto(
            "Kargo Takip",
            "Birden fazla kargo firmasıyla çalışabilen, gönderi takibi yapan ve yeni firmaların kolayca eklenebildiği bir platform geliştirmek istiyorum."));

        Assert.True(result.NeedsClarification);
        Assert.NotEmpty(result.AmbiguitiesAndQuestions);
        Assert.True(result.Options.Count >= 2);
        Assert.Contains("Strategy", string.Join(" ", result.Options[0].RecommendedPatterns));
        Assert.Contains("classDiagram", result.Options[0].UmlClassMermaid);
        Assert.Contains("sequenceDiagram", result.Options[0].UmlSequenceMermaid);
    }

    [Fact]
    public async Task AIService_OfflineFallback_And_ReportingExporters_WorkReliably()
    {
        var ai = new AIService(new AIConfig { Provider = AIProviderType.OfflineFallback, ApiKey = "" });
        Assert.False(ai.IsConfigured);

        var findingResp = await ai.ExplainFindingAsync(new FindingDto
        {
            FindingId = "F-0001",
            Title = "Test Bulgu",
            FilePath = "Program.cs",
            StartLine = 10,
            Evidence = "McCabe=15",
            Severity = FindingSeverity.High,
            Confidence = ConfidenceLevel.High,
            ConfidenceScore = 0.9
        });
        Assert.True(findingResp.Success);
        Assert.True(findingResp.IsFallback);
        Assert.Contains("Program.cs", findingResp.Content);

        var reporting = new ReportingService();
        var analysis = new AnalysisResponse
        {
            EngineVersion = "TestEngine",
            Findings =
            {
                new FindingContract
                {
                    FindingId = "F-0001",
                    Category = "Security",
                    Title = "=FormulaTest",
                    Location = new FindingLocationModel { FilePath = "App.cs", StartLine = 4 },
                    Evidence = "Test",
                    Severity = "High",
                    Confidence = "Low",
                    Recommendation = "Fix",
                    Tradeoffs = "None"
                }
            }
        };

        var pdf = reporting.ExportRepositoryPdf("Sample", analysis);
        Assert.True(pdf.Length > 100);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));

        var csv = System.Text.Encoding.UTF8.GetString(reporting.ExportRepositoryCsv("Sample", analysis));
        Assert.Contains("'=FormulaTest", csv); // Formula injection protection

        var html = System.Text.Encoding.UTF8.GetString(reporting.ExportRepositoryHtml("Sample", analysis));
        Assert.Contains("AlgoVision Repository Intelligence", html);
    }

    [Fact]
    public async Task PolyMetricClient_ReturnsNullCleanlyWhenServiceOffline()
    {
        var client = new PolyMetricHttpClient("http://127.0.0.1:59999");
        var health = await client.CheckHealthAsync();
        Assert.Null(health);
        var analyze = await client.AnalyzeAsync(new AnalysisRequest { SourceLocation = "." });
        Assert.Null(analyze);
    }

    [Fact]
    public async Task ManagedPolyMetricClient_StartsBundledServiceAndAnalyzesWithAst()
    {
        using var client = new ManagedPolyMetricClient();
        var health = await client.CheckHealthAsync();
        if (health == null)
        {
            // Machines without services/PolyMetric/.venv must get a reason instead of an exception.
            Assert.NotNull(client.UnavailableReason);
            return;
        }

        var response = await client.AnalyzeAsync(new AnalysisRequest
        {
            Files =
            {
                new SourceFileModel("Ui/Form.cs", "using App.Data; namespace App.Ui; class Form { int F(int a, int b) { if (a > 0 && b > 0) return 1; return new Repo().X; } }"),
                new SourceFileModel("Data/Repo.cs", "namespace App.Data; class Repo { public int X; }")
            }
        });

        Assert.NotNull(response);
        Assert.True(response!.UsedRemotePolyMetric);
        var method = Assert.Single(response.Files.SelectMany(f => f.Methods));
        Assert.Equal(("F", "Form", 3, 2), (method.Name, method.ClassName, method.CyclomaticComplexity, method.ParameterCount));
        Assert.Equal("low", method.RiskLevel);
        var edge = Assert.Single(response.DependencyGraph.Edges);
        Assert.Equal(("Ui/Form.cs", "Data/Repo.cs"), (edge.Source, edge.Target));

        client.Dispose();
        Assert.Null(await client.CheckHealthAsync());
    }

    [Fact]
    public async Task ManagedPolyMetricClient_ReportsReasonWhenNotInstalled()
    {
        using var client = new ManagedPolyMetricClient(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        Assert.Null(await client.AnalyzeAsync(new AnalysisRequest()));
        Assert.Contains("setup.ps1", client.UnavailableReason);
    }

    [Fact]
    public void QualityScore_IsRelativeToProjectSizeAndConfidence()
    {
        var findings = Enumerable.Range(0, 10).Select(_ => new FindingContract { Severity = "High", ConfidenceScore = 1.0 }).ToList();
        Assert.Equal(10.0, ArchitectureDesignEngine.CalculateQualityScore(findings, 500));
        Assert.Equal(91.0, ArchitectureDesignEngine.CalculateQualityScore(findings, 10_000));
        Assert.Equal(100.0, ArchitectureDesignEngine.CalculateQualityScore(Array.Empty<FindingContract>(), 0));
        Assert.Equal(0.0, ArchitectureDesignEngine.CalculateQualityScore(findings.Concat(findings), 100));
        findings.ForEach(f => f.ConfidenceScore = 0.5);
        Assert.Equal(95.5, ArchitectureDesignEngine.CalculateQualityScore(findings, 10_000));
    }

    [Fact]
    public void EvaluateRules_RanksRiskiestFunctionsFirst()
    {
        var response = new AnalysisResponse
        {
            Files =
            {
                new FileAstSummaryModel
                {
                    FilePath = "a.cs",
                    Methods =
                    {
                        new MethodMetricModel { Name = "Simple", CyclomaticComplexity = 2 },
                        new MethodMetricModel { Name = "Complex", ClassName = "K", CyclomaticComplexity = 25 },
                        new MethodMetricModel { Name = "Dense", CyclomaticComplexity = 12, RiskLevel = "critical" }
                    }
                }
            }
        };
        new ArchitectureDesignEngine().EvaluateRules(response, null);

        Assert.Equal(new[] { "Dense", "K.Complex", "Simple" }, response.Metrics.HotspotFunctions.Select(f => f.Function));
        Assert.Equal(new[] { "critical", "high", "low" }, response.Metrics.HotspotFunctions.Select(f => f.RiskLevel));
    }

    [Fact]
    public void LocalStaticAnalyzer_CountsLogicalOperatorsAndDoesNotClaimAst()
    {
        var response = new LocalStaticAnalyzer().AnalyzeFiles(new[]
        {
            new SafeSourceFile("a.cs", "class A {\n  public int F(int a, int b) {\n    if (a > 0 && b > 0 || a < 5) { return 1; }\n    return 2;\n  }\n}", 100)
        });
        Assert.Equal(4, response.Metrics.MaxCyclomaticComplexity);
        Assert.False(response.LanguageInventory[0].AstSupported);
    }
}
