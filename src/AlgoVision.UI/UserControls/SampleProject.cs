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
            var source = System.IO.Path.Combine(dir.FullName, "src");
            if (!File.Exists(System.IO.Path.Combine(dir.FullName, "AlgoVision.sln"))) continue;

            var projects = new List<SampleProject> { new("AlgoVision (kendi kaynak kodu)", source) };
            if (Directory.Exists(samples))
                projects.AddRange(Directory.GetDirectories(samples).Order().Select(d => new SampleProject(System.IO.Path.GetFileName(d), d)));
            return projects;
        }
        return Array.Empty<SampleProject>();
    }
}
