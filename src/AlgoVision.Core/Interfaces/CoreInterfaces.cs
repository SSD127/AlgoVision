using System.Linq.Expressions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;

namespace AlgoVision.Core.Interfaces;

public interface IAlgorithm
{
    string Name { get; }
    AlgorithmType Type { get; }
    AlgorithmCategoryType Category { get; }
    string Description { get; }
    string Pseudocode { get; }
    string BestCaseComplexity { get; }
    string AverageCaseComplexity { get; }
    string WorstCaseComplexity { get; }
    string SpaceComplexity { get; }

    IReadOnlyList<SimulationStep> GenerateSteps(object input);
    MetricsSnapshot Benchmark(object input);
}

public interface ISimulationService
{
    IReadOnlyList<SimulationStep> RunAndRecord(AlgorithmType algorithmType, object input);
}

public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);
    void Update(T entity);
    void Remove(T entity);
    void RemoveRange(IEnumerable<T> entities);
}

public interface IAIConversationRepository : IRepository<AIConversation>
{
    Task<AIConversation?> GetWithMessagesAsync(int conversationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AIConversation>> GetUserConversationsAsync(int userId, CancellationToken cancellationToken = default);
}

public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    IRepository<AlgorithmCategory> AlgorithmCategories { get; }
    IRepository<Algorithm> Algorithms { get; }
    IRepository<SavedDataset> SavedDatasets { get; }
    IRepository<Simulation> Simulations { get; }
    IRepository<SimulationStepEntity> SimulationSteps { get; }
    IRepository<PerformanceResult> PerformanceResults { get; }
    IAIConversationRepository AIConversations { get; }
    IRepository<AIConversationMessage> AIConversationMessages { get; }
    IRepository<Project> Projects { get; }
    IRepository<RepositoryAnalysis> RepositoryAnalyses { get; }
    IRepository<Finding> Findings { get; }
    IRepository<Recommendation> Recommendations { get; }
    IRepository<IdeaSession> IdeaSessions { get; }
    IRepository<DesignOption> DesignOptions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IAssistantService
{
    bool IsConfigured { get; }
    string ActiveProviderName { get; }
    Task<AIResponse> SendPromptAsync(AIRequest request, CancellationToken cancellationToken = default);
    Task<AIResponse> ExplainAlgorithmAsync(string algorithmName, string pseudocode, CancellationToken cancellationToken = default);
    Task<AIResponse> ExplainComplexityAsync(string algorithmName, string timeComplexity, string spaceComplexity, CancellationToken cancellationToken = default);
    Task<AIResponse> ExplainBenchmarkResultsAsync(string algorithmName, MetricsSnapshot metrics, CancellationToken cancellationToken = default);
    Task<AIResponse> GenerateQuizAsync(string algorithmName, CancellationToken cancellationToken = default);
    Task<AIResponse> ExplainFindingAsync(FindingDto finding, string? followUpQuestion = null, IReadOnlyList<(string Role, string Content)>? history = null, CancellationToken cancellationToken = default);
    Task<AIResponse> AdviseOnIdeaAsync(IdeaAnalysisResultDto idea, string? question = null, IReadOnlyList<(string Role, string Content)>? history = null, CancellationToken cancellationToken = default);
}

public interface IReportExporter
{
    string FileExtension { get; }
    byte[] ExportSimulationReport(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary);
    byte[] ExportBenchmarkReport(string title, IEnumerable<BenchmarkResultItemDto> items);
}
