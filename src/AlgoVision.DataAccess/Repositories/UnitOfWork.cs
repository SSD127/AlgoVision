using AlgoVision.Core.Entities;
using AlgoVision.Core.Interfaces;
using AlgoVision.DataAccess.Context;

namespace AlgoVision.DataAccess.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AlgoVisionDbContext _context;

    public IRepository<User> Users { get; }
    public IRepository<AlgorithmCategory> AlgorithmCategories { get; }
    public IRepository<Algorithm> Algorithms { get; }
    public IRepository<SavedDataset> SavedDatasets { get; }
    public IRepository<Simulation> Simulations { get; }
    public IRepository<SimulationStepEntity> SimulationSteps { get; }
    public IRepository<PerformanceResult> PerformanceResults { get; }
    public IRepository<AIConversation> AIConversations { get; }
    public IRepository<AIConversationMessage> AIConversationMessages { get; }

    public UnitOfWork(AlgoVisionDbContext context)
    {
        _context = context;

        Users = new Repository<User>(_context);
        AlgorithmCategories = new Repository<AlgorithmCategory>(_context);
        Algorithms = new Repository<Algorithm>(_context);
        SavedDatasets = new Repository<SavedDataset>(_context);
        Simulations = new Repository<Simulation>(_context);
        SimulationSteps = new Repository<SimulationStepEntity>(_context);
        PerformanceResults = new Repository<PerformanceResult>(_context);
        AIConversations = new Repository<AIConversation>(_context);
        AIConversationMessages = new Repository<AIConversationMessage>(_context);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
