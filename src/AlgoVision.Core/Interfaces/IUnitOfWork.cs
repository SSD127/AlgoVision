using AlgoVision.Core.Entities;

namespace AlgoVision.Core.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    IRepository<AlgorithmCategory> AlgorithmCategories { get; }
    IRepository<Algorithm> Algorithms { get; }
    IRepository<SavedDataset> SavedDatasets { get; }
    IRepository<Simulation> Simulations { get; }
    IRepository<SimulationStepEntity> SimulationSteps { get; }
    IRepository<PerformanceResult> PerformanceResults { get; }
    IRepository<AIConversation> AIConversations { get; }
    IRepository<AIConversationMessage> AIConversationMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
