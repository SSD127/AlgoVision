using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using AlgoVision.Analysis.Contracts.Requests;
using AlgoVision.Analysis.Contracts.Responses;

namespace AlgoVision.Analysis.Contracts.Client;

/// <summary>
/// Runs the bundled PolyMetric service (services/PolyMetric) as a child process on a free local port.
/// If it is not installed or does not start, calls return null and the caller uses the local analyzer.
/// </summary>
public sealed class ManagedPolyMetricClient : IPolyMetricClient, IDisposable
{
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(30);

    private readonly string? _serviceDirectory;
    private readonly SemaphoreSlim _startLock = new(1, 1);
    private PolyMetricHttpClient? _client;
    private Process? _process;
    private bool _disposed;

    public ManagedPolyMetricClient(string? serviceDirectory = null)
    {
        _serviceDirectory = serviceDirectory ?? FindServiceDirectory(AppContext.BaseDirectory);
    }

    public string EndpointUrl => _client?.EndpointUrl ?? string.Empty;

    /// <summary>Why the service is unavailable; null while it is running or has not been tried.</summary>
    public string? UnavailableReason { get; private set; }

    public async Task<PolyMetricHealthResponse?> CheckHealthAsync(CancellationToken cancellationToken = default) =>
        await EnsureStartedAsync(cancellationToken) is { } client ? await client.CheckHealthAsync(cancellationToken) : null;

    public async Task<AnalysisResponse?> AnalyzeAsync(AnalysisRequest request, CancellationToken cancellationToken = default) =>
        await EnsureStartedAsync(cancellationToken) is { } client ? await client.AnalyzeAsync(request, cancellationToken) : null;

    /// <summary>Starts the service if needed. Safe to call from several places; a crashed service is restarted.</summary>
    public async Task<PolyMetricHttpClient?> EnsureStartedAsync(CancellationToken cancellationToken = default)
    {
        await _startLock.WaitAsync(cancellationToken);
        try
        {
            if (_disposed) return null;
            if (_client != null && _process is { HasExited: false }) return _client;
            Stop();

            var python = FindPython(_serviceDirectory);
            if (python == null)
            {
                UnavailableReason = "PolyMetric kurulu değil; services/PolyMetric/setup.ps1 dosyasını bir kez çalıştırın.";
                return null;
            }

            var port = FindFreePort();
            _process = Process.Start(new ProcessStartInfo(python)
            {
                ArgumentList = { "run_service.py", port.ToString() },
                WorkingDirectory = Path.Combine(_serviceDirectory!, "backend"),
                UseShellExecute = false,
                CreateNoWindow = true,
                // The service exits when this pipe closes, so it cannot outlive AlgoVision.
                RedirectStandardInput = true
            });

            var client = new PolyMetricHttpClient($"http://127.0.0.1:{port}");
            var waited = Stopwatch.StartNew();
            while (_process is { HasExited: false } && waited.Elapsed < StartTimeout)
            {
                if (await client.CheckHealthAsync(cancellationToken) != null)
                {
                    UnavailableReason = null;
                    return _client = client;
                }
                await Task.Delay(200, cancellationToken);
            }

            Stop();
            UnavailableReason = "PolyMetric servisi başlatılamadı.";
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Stop();
            UnavailableReason = $"PolyMetric servisi başlatılamadı: {ex.Message}";
            return null;
        }
        finally
        {
            _startLock.Release();
        }
    }

    /// <summary>Walks up from the executable to the repository's services/PolyMetric folder.</summary>
    public static string? FindServiceDirectory(string startDirectory)
    {
        for (var dir = new DirectoryInfo(startDirectory); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "services", "PolyMetric");
            if (File.Exists(Path.Combine(candidate, "backend", "run_service.py"))) return candidate;
        }
        return null;
    }

    /// <summary>The development .venv, or the Python copy that the installer places next to the service.</summary>
    private static string? FindPython(string? serviceDirectory) =>
        serviceDirectory == null
            ? null
            : new[]
            {
                Path.Combine(serviceDirectory, ".venv", "Scripts", "python.exe"),
                Path.Combine(serviceDirectory, "python", "python.exe")
            }.FirstOrDefault(File.Exists);

    private static int FindFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private void Stop()
    {
        _client = null;
        if (_process == null) return;
        try
        {
            if (!_process.HasExited) _process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // It exited in between.
        }
        _process.Dispose();
        _process = null;
    }

    public void Dispose()
    {
        _disposed = true;
        Stop();
    }
}
