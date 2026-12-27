using System.IO;

namespace AlgoVision.UI.UserControls;

/// <summary>Local projects that can be analyzed without internet: the samples folder and AlgoVision's own source.</summary>
public sealed record SampleProject(string Name, string Path)
{
    public static IReadOnlyList<SampleProject> Find(string startDirectory)
    {
        for (var dir = new DirectoryInfo(startDirectory); dir != null; dir = dir.Parent)
        {
            var samples = System.IO.Path.Combine(dir.FullName, "samples");
            var isRepository = File.Exists(System.IO.Path.Combine(dir.FullName, "AlgoVision.sln"));
            // An installed copy has the samples next to the executable but not AlgoVision's own source.
            var isInstalled = dir.FullName.TrimEnd('\\') == startDirectory.TrimEnd('\\') && Directory.Exists(samples);
            if (!isRepository && !isInstalled) continue;

            var projects = new List<SampleProject>();
            if (isRepository)
                projects.Add(new("AlgoVision (kendi kaynak kodu)", System.IO.Path.Combine(dir.FullName, "src")));
            if (Directory.Exists(samples))
                projects.AddRange(Directory.GetDirectories(samples).Order().Select(d => new SampleProject(System.IO.Path.GetFileName(d), d)));
            return projects;
        }
        return Array.Empty<SampleProject>();
    }
}
