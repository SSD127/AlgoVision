using System.Net.Http.Json;
using AlgoVision.Analysis.Contracts.Requests;
using AlgoVision.Analysis.Contracts.Responses;

namespace AlgoVision.Analysis.Contracts.Client;

public interface IPolyMetricClient
{
    string EndpointUrl { get; }
    Task<PolyMetricHealthResponse?> CheckHealthAsync(CancellationToken cancellationToken = default);
    Task<AnalysisResponse?> AnalyzeAsync(AnalysisRequest request, CancellationToken cancellationToken = default);
}

public class PolyMetricHttpClient : IPolyMetricClient
{
    private readonly HttpClient _httpClient;
    public string EndpointUrl { get; }

    public PolyMetricHttpClient(string? endpointUrl = null, HttpClient? httpClient = null)
    {
        EndpointUrl = (endpointUrl
                       ?? Environment.GetEnvironmentVariable("ALGOVISION_POLYMETRIC_URL")
                       ?? "http://127.0.0.1:8000").TrimEnd('/');
        _httpClient = httpClient ?? new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(60);
    }

    public async Task<PolyMetricHealthResponse?> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"{EndpointUrl}/health", cancellationToken);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<PolyMetricHealthResponse>(cancellationToken: cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<AnalysisResponse?> AnalyzeAsync(AnalysisRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync($"{EndpointUrl}/api/v1/analyze", request, cancellationToken);
            if (!response.IsSuccessStatusCode) return null;
            var result = await response.Content.ReadFromJsonAsync<AnalysisResponse>(cancellationToken: cancellationToken);
            if (result != null)
            {
                result.UsedRemotePolyMetric = true;
            }
            return result;
        }
        catch
        {
            return null;
        }
    }
}
