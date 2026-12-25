using System.IO.Compression;
using AlgoVision.Core.Exceptions;

namespace AlgoVision.Engine.ArchitectureDesign;

public record SafeSourceFile(string RelativePath, string Content, long SizeBytes);

public static class SourceSafetyValidator
{
    private static readonly HashSet<string> IgnoredSegments = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".vs", ".vscode", "bin", "obj", "node_modules", ".venv", "venv", "__pycache__", "packages", "TestResults"
    };

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".py", ".js", ".ts", ".tsx", ".jsx", ".java", ".go", ".cpp", ".c", ".h", ".hpp", ".sql", ".json", ".yml", ".yaml", ".md"
    };

    public static void ValidatePublicGitHubUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            throw new SecurityValidationException("Geçerli bir GitHub URL adresi girilmelidir.");
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new SecurityValidationException("Yalnızca HTTPS protokolü desteklenir.");
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new SecurityValidationException("URL içinde kimlik bilgisi veya token bulunamaz.");
        }

        if (!string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
        {
            throw new SecurityValidationException("İlk aşamada yalnızca herkese açık github.com depoları desteklenir.");
        }

        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2)
        {
            throw new SecurityValidationException("GitHub URL formatı 'https://github.com/sahip/depo' şeklinde olmalıdır.");
        }
    }

    public static (List<SafeSourceFile> Files, List<string> Warnings) ReadDirectorySafely(
        string directoryPath,
        long maxFileBytes = 524_288,
        int maxTotalFiles = 500)
    {
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
        {
            throw new ValidationException("Analiz edilecek klasör bulunamadı.");
        }

        var root = Path.GetFullPath(directoryPath);
        var files = new List<SafeSourceFile>();
        var warnings = new List<string>();

        foreach (var filePath in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(root, filePath).Replace('\\', '/');
            if (IsIgnoredPath(rel)) continue;

            var ext = Path.GetExtension(filePath);
            if (!AllowedExtensions.Contains(ext)) continue;

            var info = new FileInfo(filePath);
            if (info.Length > maxFileBytes)
            {
                warnings.Add($"Boyut sınırı nedeniyle atlandı ({info.Length} B): {rel}");
                continue;
            }

            if (files.Count >= maxTotalFiles)
            {
                warnings.Add($"Dosya limiti ({maxTotalFiles}) aşıldığı için kalan dosyalar tarama dışı bırakıldı.");
                break;
            }

            var content = File.ReadAllText(filePath);
            files.Add(new SafeSourceFile(rel, content, info.Length));
        }

        return (files, warnings);
    }

    public static (List<SafeSourceFile> Files, List<string> Warnings) ReadZipSafely(
        string zipPath,
        long maxFileBytes = 524_288,
        int maxTotalFiles = 500)
    {
        if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
        {
            throw new ValidationException("ZIP arşivi bulunamadı.");
        }

        var files = new List<SafeSourceFile>();
        var warnings = new List<string>();
        var virtualRoot = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "AlgoVisionZipCheck"));

        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name)) continue; // Directory entry

            var normalized = entry.FullName.Replace('\\', '/');
            if (normalized.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(normalized))
            {
                throw new SecurityValidationException($"Güvensiz ZIP yolu reddedildi (Zip Slip): {entry.FullName}");
            }

            var resolved = Path.GetFullPath(Path.Combine(virtualRoot, normalized));
            if (!resolved.StartsWith(virtualRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new SecurityValidationException($"Arşiv sınırı dışı yol tespit edildi: {entry.FullName}");
            }

            if (IsIgnoredPath(normalized)) continue;

            var ext = Path.GetExtension(entry.Name);
            if (!AllowedExtensions.Contains(ext)) continue;

            if (entry.Length > maxFileBytes)
            {
                warnings.Add($"Boyut sınırı nedeniyle atlandı ({entry.Length} B): {normalized}");
                continue;
            }

            if (files.Count >= maxTotalFiles)
            {
                warnings.Add($"Dosya limiti ({maxTotalFiles}) aşıldı.");
                break;
            }

            using var stream = entry.Open();
            using var reader = new StreamReader(stream);
            files.Add(new SafeSourceFile(normalized, reader.ReadToEnd(), entry.Length));
        }

        return (files, warnings);
    }

    private static bool IsIgnoredPath(string relativePath)
    {
        var parts = relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Any(p => IgnoredSegments.Contains(p));
    }
}
