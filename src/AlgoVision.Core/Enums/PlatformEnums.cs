namespace AlgoVision.Core.Enums;

public enum FindingCategory
{
    Complexity = 1,
    Dependency = 2,
    SOLID = 3,
    Pattern = 4,
    Security = 5,
    Architecture = 6,
    Performance = 7,
    AlgorithmChoice = 8,
    Maintainability = 9
}

public enum FindingSeverity
{
    Info = 0,
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum ConfidenceLevel
{
    Low = 1,
    Medium = 2,
    High = 3
}

public enum AnalysisSourceType
{
    GitHubPublicUrl = 1,
    ZipArchive = 2,
    LocalDirectory = 3
}

public enum AnalysisStatus
{
    Pending = 0,
    Validated = 1,
    Running = 2,
    Completed = 3,
    Partial = 4,
    Failed = 5
}

public enum ArchitectureStyle
{
    ModularMonolith = 1,
    LayeredNTier = 2,
    ServiceOriented = 3,
    EventDriven = 4,
    Microkernel = 5
}

public enum AIProviderType
{
    OfflineFallback = 0,
    Gemini = 1,
    OpenAI = 2
}

public enum AdvisorContextType
{
    General = 0,
    Algorithm = 1,
    RepositoryFinding = 2,
    IdeaSession = 3,
    Benchmark = 4
}
