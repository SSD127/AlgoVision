using System.IO.Compression;
using AlgoVision.Analysis.Contracts.Client;
using AlgoVision.Analysis.Contracts.Requests;
using AlgoVision.Analysis.Contracts.Responses;
using AlgoVision.Application.Commands;
using AlgoVision.Business.Managers;
using AlgoVision.Business.Mappers;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using AlgoVision.Engine.ArchitectureDesign;

namespace AlgoVision.Application.UseCases;

public class RepositoryIntelligenceUseCase
{
    private readonly IPolyMetricClient _polyMetricClient;
    private readonly LocalStaticAnalyzer _localAnalyzer = new();
    private readonly ArchitectureDesignEngine _architectureEngine = new();
    private readonly ProjectAnalysisManager _manager;

    public RepositoryIntelligenceUseCase(IPolyMetricClient polyMetricClient, ProjectAnalysisManager manager)
    {
        _polyMetricClient = polyMetricClient;
        _manager = manager;
    }

    public async Task<(AnalysisResponse Analysis, List<FindingDto> Findings, int SavedAnalysisId)> ExecuteAsync(
        AnalyzeRepositoryCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.SourceLocation))
            throw new ValidationException("Analiz kaynağı (klasör, ZIP yolu veya herkese açık GitHub URL) belirtilmelidir.");

        List<SafeSourceFile>? safeFiles = null;
        List<string> warnings = new();
        string effectiveLocation = command.SourceLocation.Trim();
        string effectiveSourceType = command.SourceType switch
        {
            AnalysisSourceType.ZipArchive => "zip",
            AnalysisSourceType.GitHubPublicUrl => "github_public",
            _ => "local_directory"
        };

        if (command.SourceType == AnalysisSourceType.GitHubPublicUrl)
        {
            SourceSafetyValidator.ValidatePublicGitHubUrl(effectiveLocation);
        }
        else if (command.SourceType == AnalysisSourceType.ZipArchive)
        {
            (safeFiles, warnings) = SourceSafetyValidator.ReadZipSafely(effectiveLocation);
        }
        else
        {
            (safeFiles, warnings) = SourceSafetyValidator.ReadDirectorySafely(effectiveLocation);
        }

        // 1. Prefer remote PolyMetric service when available
        AnalysisResponse? response = await _polyMetricClient.AnalyzeAsync(new AnalysisRequest
        {
            SourceType = effectiveSourceType,
            SourceLocation = effectiveLocation
        }, cancellationToken);

        // 2. If GitHub public URL & PolyMetric offline, safely download public zip archive from GitHub default branch (HEAD) without executing any code
        if (response == null && command.SourceType == AnalysisSourceType.GitHubPublicUrl)
        {
            (safeFiles, warnings) = await DownloadPublicGitHubZipSafelyAsync(effectiveLocation, cancellationToken);
        }

        if (response == null)
        {
            if (safeFiles == null || safeFiles.Count == 0)
            {
                throw new AnalysisServiceException(
                    "PolyMetric servisine erişilemedi ve analiz edilecek desteklenen kaynak dosya bulunamadı.");
            }
            response = _localAnalyzer.AnalyzeFiles(safeFiles, warnings);
        }

        // 3. Apply deterministic Architecture & Design Engine rules on top of AST/metrics
        _architectureEngine.EvaluateRules(response, safeFiles);

        int savedAnalysisId = 0;
        List<FindingDto> findingDtos;

        if (command.PersistResult)
        {
            var (_, savedAnalysis, dtos) = await _manager.SaveAnalysisAsync(
                command.UserId,
                command.ProjectName,
                command.SourceType,
                effectiveLocation,
                response);
            savedAnalysisId = savedAnalysis.Id;
            findingDtos = dtos;
        }
        else
        {
            findingDtos = response.Findings.Select(f => EntityMappers.ContractToDto(f)).ToList();
        }

        return (response, findingDtos, savedAnalysisId);
    }

    public Task<IReadOnlyList<(Project Project, RepositoryAnalysis? LatestAnalysis)>> GetHistoryAsync(int userId) =>
        _manager.GetUserProjectsAsync(userId);

    public Task<(Project Project, AnalysisResponse Analysis, List<FindingDto> Findings)> OpenAsync(int userId, int projectId) =>
        _manager.LoadLatestAnalysisAsync(userId, projectId);

    public Task DeleteAsync(int userId, int projectId) =>
        _manager.DeleteProjectAsync(userId, projectId);

    private static async Task<(List<SafeSourceFile> Files, List<string> Warnings)> DownloadPublicGitHubZipSafelyAsync(
        string repoUrl,
        CancellationToken cancellationToken)
    {
        var uri = new Uri(repoUrl);
        var parts = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        var owner = parts[0];
        var repo = parts[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? parts[1][..^4] : parts[1];

        var archiveUrl = $"https://codeload.github.com/{owner}/{repo}/zip/HEAD";
        var tempZip = Path.Combine(Path.GetTempPath(), $"algovision_{Guid.NewGuid():N}.zip");
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AlgoVision-RepositoryIntelligence/1.0");
            using var resp = await http.GetAsync(archiveUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!resp.IsSuccessStatusCode)
            {
                throw new AnalysisServiceException($"Herkese açık GitHub arşivi indirilemedi (HTTP {(int)resp.StatusCode}).");
            }

            if (resp.Content.Headers.ContentLength > 25 * 1024 * 1024)
            {
                throw new SecurityValidationException("GitHub arşivi 25 MB güvenlik sınırını aşıyor.");
            }

            await using (var fs = File.Create(tempZip))
            {
                await resp.Content.CopyToAsync(fs, cancellationToken);
            }

            return SourceSafetyValidator.ReadZipSafely(tempZip);
        }
        finally
        {
            if (File.Exists(tempZip)) File.Delete(tempZip);
        }
    }
}
