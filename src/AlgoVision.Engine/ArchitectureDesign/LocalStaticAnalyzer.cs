using System.Text.RegularExpressions;
using AlgoVision.Analysis.Contracts.Models;
using AlgoVision.Analysis.Contracts.Responses;

namespace AlgoVision.Engine.ArchitectureDesign;

public class LocalStaticAnalyzer
{
    private static readonly Dictionary<string, string> ExtensionToLanguage = new(StringComparer.OrdinalIgnoreCase)
    {
        [".cs"] = "C#",
        [".py"] = "Python",
        [".ts"] = "TypeScript",
        [".tsx"] = "TypeScript",
        [".js"] = "JavaScript",
        [".jsx"] = "JavaScript",
        [".java"] = "Java",
        [".go"] = "Go",
        [".cpp"] = "C++",
        [".c"] = "C",
        [".sql"] = "SQL"
    };

    private static readonly Regex CSharpClassRx = new(@"\b(?:class|record|interface|struct)\s+([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.Compiled);
    private static readonly Regex CSharpMethodRx = new(@"(?:public|private|protected|internal)\s+(?:static\s+|async\s+|virtual\s+|override\s+)*[A-Za-z0-9_<>\[\],\?\s]+\s+([A-Za-z_][A-Za-z0-9_]*)\s*\(([^)]*)\)", RegexOptions.Compiled);
    private static readonly Regex PythonClassRx = new(@"^\s*class\s+([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.Compiled);
    private static readonly Regex PythonDefRx = new(@"^\s*(?:async\s+)?def\s+([A-Za-z_][A-Za-z0-9_]*)\s*\(([^)]*)\)", RegexOptions.Compiled);
    private static readonly Regex JsClassRx = new(@"\bclass\s+([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.Compiled);
    private static readonly Regex JsFuncRx = new(@"(?:\bfunction\s+([A-Za-z_][A-Za-z0-9_]*)\s*\(([^)]*)\)|(?:const|let)\s+([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(?:async\s+)?\(([^)]*)\)\s*=>)", RegexOptions.Compiled);
    private static readonly Regex ImportRx = new(@"^\s*(?:using\s+([A-Za-z0-9_.]+)|from\s+([A-Za-z0-9_.]+)\s+import|import\s+([A-Za-z0-9_.]+)|import\s+.*?from\s+['""]([^'""]+)['""])", RegexOptions.Compiled);
    private static readonly Regex BranchRx = new(@"\b(?:if|elif|for|foreach|while|case|catch|except|and|or)\b|&&|\|\||\s\?\s", RegexOptions.Compiled);
    private static readonly Regex TokenRx = new(@"[A-Za-z_][A-Za-z0-9_]*|\d+|==|!=|<=|>=|&&|\|\||[+\-*/=<>!]", RegexOptions.Compiled);

    public AnalysisResponse AnalyzeFiles(IReadOnlyList<SafeSourceFile> files, IReadOnlyList<string>? initialWarnings = null)
    {
        var response = new AnalysisResponse
        {
            EngineVersion = "AlgoVision yerel analiz (metin kalıpları)",
            UsedRemotePolyMetric = false,
            Warnings = initialWarnings?.ToList() ?? new List<string>()
        };

        response.Warnings.Add("PolyMetric çalışmadığı için AST yerine metin kalıplarına dayanan yerel analiz kullanıldı; ölçümler yaklaşıktır.");

        var langStats = new Dictionary<string, (int Files, int Lines)>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            var ext = Path.GetExtension(file.RelativePath);
            if (!ExtensionToLanguage.TryGetValue(ext, out var lang)) continue;

            var lines = file.Content.Replace("\r\n", "\n").Split('\n');
            langStats.TryGetValue(lang, out var cur);
            langStats[lang] = (cur.Files + 1, cur.Lines + lines.Length);

            var summary = AnalyzeSingleFile(file.RelativePath, lang, file.Content, lines);
            response.Files.Add(summary);
        }

        foreach (var kv in langStats.OrderByDescending(x => x.Value.Lines))
        {
            bool full = kv.Key is "C#" or "Python" or "TypeScript" or "JavaScript" or "Java";
            response.LanguageInventory.Add(new LanguageInventoryItem
            {
                Language = kv.Key,
                FileCount = kv.Value.Files,
                LineCount = kv.Value.Lines,
                AstSupported = false,
                MetricsSupported = full,
                DependencySupported = full,
                SecuritySupported = full
            });
        }

        BuildDependencyGraph(response);

        response.Metrics.TotalFiles = response.Files.Count;
        response.Metrics.TotalLines = response.Files.Sum(f => f.LineCount);
        if (response.Files.Count > 0)
        {
            var complexities = response.Files.SelectMany(f => f.Methods).Select(m => m.CyclomaticComplexity).DefaultIfEmpty(0).ToList();
            response.Metrics.AverageCyclomaticComplexity = Math.Round(complexities.Average(), 2);
            response.Metrics.MaxCyclomaticComplexity = complexities.Max();
            response.Metrics.AverageHalsteadVolume = Math.Round(response.Files.Average(f => f.HalsteadVolume), 2);
            response.Metrics.HotspotFiles = response.Files
                .OrderByDescending(f => f.HotspotScore)
                .Take(5)
                .Select(f => f.FilePath)
                .ToList();
        }

        return response;
    }

    private static FileAstSummaryModel AnalyzeSingleFile(string path, string lang, string content, string[] lines)
    {
        var summary = new FileAstSummaryModel
        {
            FilePath = path,
            Language = lang,
            LineCount = lines.Length
        };

        int maxNesting = 0;
        int curBraceDepth = 0;
        var activeMethods = new List<(string Name, string? ClassName, int StartLine, int Params, int IndentOrBrace)>();

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            int lineNo = i + 1;

            var imp = ImportRx.Match(line);
            if (imp.Success)
            {
                var target = imp.Groups.Cast<Group>().Skip(1).FirstOrDefault(g => g.Success)?.Value;
                if (!string.IsNullOrWhiteSpace(target) && !summary.Imports.Contains(target))
                {
                    summary.Imports.Add(target);
                }
            }

            if (lang is "C#" or "Java")
            {
                var cm = CSharpClassRx.Match(line);
                if (cm.Success && !summary.Classes.Contains(cm.Groups[1].Value))
                    summary.Classes.Add(cm.Groups[1].Value);

                var mm = CSharpMethodRx.Match(line);
                if (mm.Success && !line.TrimStart().StartsWith("//"))
                {
                    var name = mm.Groups[1].Value;
                    if (name is not ("if" or "for" or "while" or "switch" or "catch" or "using"))
                    {
                        int paramCount = string.IsNullOrWhiteSpace(mm.Groups[2].Value)
                            ? 0
                            : mm.Groups[2].Value.Split(',', StringSplitOptions.RemoveEmptyEntries).Length;
                        activeMethods.Add((name, summary.Classes.LastOrDefault(), lineNo, paramCount, curBraceDepth));
                    }
                }

                curBraceDepth += line.Count(c => c == '{') - line.Count(c => c == '}');
                curBraceDepth = Math.Max(0, curBraceDepth);
                maxNesting = Math.Max(maxNesting, curBraceDepth);
            }
            else if (lang == "Python")
            {
                var pcm = PythonClassRx.Match(line);
                if (pcm.Success) summary.Classes.Add(pcm.Groups[1].Value);

                var pdm = PythonDefRx.Match(line);
                if (pdm.Success)
                {
                    int indent = line.TakeWhile(char.IsWhiteSpace).Count();
                    int paramCount = string.IsNullOrWhiteSpace(pdm.Groups[2].Value)
                        ? 0
                        : pdm.Groups[2].Value.Split(',', StringSplitOptions.RemoveEmptyEntries).Count(p => p.Trim() is not ("self" or "cls"));
                    activeMethods.Add((pdm.Groups[1].Value, summary.Classes.LastOrDefault(), lineNo, paramCount, indent));
                }

                if (!string.IsNullOrWhiteSpace(line))
                {
                    int indentDepth = line.TakeWhile(c => c == ' ').Count() / 4;
                    maxNesting = Math.Max(maxNesting, indentDepth);
                }
            }
            else
            {
                var jcm = JsClassRx.Match(line);
                if (jcm.Success) summary.Classes.Add(jcm.Groups[1].Value);

                var jfm = JsFuncRx.Match(line);
                if (jfm.Success)
                {
                    var name = jfm.Groups[1].Success ? jfm.Groups[1].Value : jfm.Groups[3].Value;
                    var parms = jfm.Groups[2].Success ? jfm.Groups[2].Value : jfm.Groups[4].Value;
                    int pCount = string.IsNullOrWhiteSpace(parms) ? 0 : parms.Split(',').Length;
                    activeMethods.Add((name, summary.Classes.LastOrDefault(), lineNo, pCount, curBraceDepth));
                }

                curBraceDepth += line.Count(c => c == '{') - line.Count(c => c == '}');
                curBraceDepth = Math.Max(0, curBraceDepth);
                maxNesting = Math.Max(maxNesting, curBraceDepth);
            }
        }

        int totalBranches = BranchRx.Matches(content).Count;
        summary.CyclomaticComplexity = 1 + totalBranches;

        var tokens = TokenRx.Matches(content).Select(m => m.Value).ToList();
        int n1And2 = Math.Max(2, tokens.Distinct().Count());
        summary.HalsteadVolume = Math.Round(tokens.Count * Math.Log2(n1And2), 2);

        for (int idx = 0; idx < activeMethods.Count; idx++)
        {
            var m = activeMethods[idx];
            int endLine = idx + 1 < activeMethods.Count ? activeMethods[idx + 1].StartLine - 1 : lines.Length;
            int len = Math.Max(1, endLine - m.StartLine + 1);
            var slice = string.Join('\n', lines.Skip(m.StartLine - 1).Take(len));
            int cc = 1 + BranchRx.Matches(slice).Count;
            summary.Methods.Add(new MethodMetricModel
            {
                Name = m.Name,
                ClassName = m.ClassName,
                StartLine = m.StartLine,
                EndLine = endLine,
                LineCount = len,
                CyclomaticComplexity = cc,
                NestingDepth = maxNesting,
                ParameterCount = m.Params
            });
        }

        summary.HotspotScore = Math.Round(summary.CyclomaticComplexity * 1.8 + summary.LineCount * 0.15 + maxNesting * 2.5, 2);
        return summary;
    }

    private static void BuildDependencyGraph(AnalysisResponse response)
    {
        var nodes = new Dictionary<string, DependencyNodeModel>(StringComparer.OrdinalIgnoreCase);

        static string InferLayer(string path)
        {
            var lower = path.ToLowerInvariant();
            if (lower.Contains(".ui") || lower.Contains("/forms") || lower.Contains("/usercontrols") || lower.Contains("frontend")) return "Presentation";
            if (lower.Contains("application") || lower.Contains("usecase")) return "Application";
            if (lower.Contains("business") || lower.Contains("service")) return "Business";
            if (lower.Contains("dataaccess") || lower.Contains("repository") || lower.Contains("dbcontext")) return "DataAccess";
            if (lower.Contains("algorithm")) return "Algorithms";
            if (lower.Contains("engine")) return "Engine";
            if (lower.Contains("core") || lower.Contains("domain")) return "Core";
            if (lower.Contains("ai")) return "AI";
            if (lower.Contains("test")) return "Tests";
            return "Module";
        }

        static string ModuleKey(string path)
        {
            var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && parts[0].Equals("src", StringComparison.OrdinalIgnoreCase)) return parts[1];
            if (parts.Length >= 2) return parts[0];
            return Path.GetFileNameWithoutExtension(path);
        }

        foreach (var file in response.Files)
        {
            var mod = ModuleKey(file.FilePath);
            if (!nodes.ContainsKey(mod))
            {
                nodes[mod] = new DependencyNodeModel { Id = mod, Label = mod, Layer = InferLayer(file.FilePath) };
            }
        }

        var edgeSet = new HashSet<(string Src, string Dst)>();
        foreach (var file in response.Files)
        {
            var srcMod = ModuleKey(file.FilePath);
            foreach (var imp in file.Imports)
            {
                var target = nodes.Keys
                    .Where(k => !k.Equals(srcMod, StringComparison.OrdinalIgnoreCase) &&
                                (imp + ".").StartsWith(k + ".", StringComparison.OrdinalIgnoreCase))
                    .MaxBy(k => k.Length);

                if (target != null && edgeSet.Add((srcMod, target)))
                {
                    response.DependencyGraph.Edges.Add(new DependencyEdgeModel
                    {
                        Source = srcMod,
                        Target = target,
                        RelationType = "depends_on"
                    });
                    nodes[srcMod].CouplingOut++;
                    nodes[target].CouplingIn++;
                }
            }
        }

        response.DependencyGraph.Nodes = nodes.Values.ToList();
        response.DependencyGraph.Cycles = DetectCycles(response.DependencyGraph);
    }

    public static List<List<string>> DetectCycles(DependencyGraphModel graph)
    {
        var adj = graph.Nodes.ToDictionary(n => n.Id, _ => new List<string>(), StringComparer.OrdinalIgnoreCase);
        foreach (var e in graph.Edges)
        {
            if (adj.TryGetValue(e.Source, out var list)) list.Add(e.Target);
        }

        var cycles = new List<List<string>>();
        var state = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); // 0=unvisited,1=visiting,2=done
        var stack = new List<string>();

        void Dfs(string node)
        {
            state[node] = 1;
            stack.Add(node);
            if (adj.TryGetValue(node, out var neighbors))
            {
                foreach (var next in neighbors)
                {
                    state.TryGetValue(next, out var st);
                    if (st == 1)
                    {
                        int idx = stack.IndexOf(next);
                        if (idx >= 0)
                        {
                            var cycle = stack.Skip(idx).Append(next).ToList();
                            cycles.Add(cycle);
                        }
                    }
                    else if (st == 0)
                    {
                        Dfs(next);
                    }
                }
            }
            stack.RemoveAt(stack.Count - 1);
            state[node] = 2;
        }

        foreach (var n in graph.Nodes)
        {
            if (!state.ContainsKey(n.Id)) Dfs(n.Id);
        }

        return cycles;
    }
}
