using System.Linq.Expressions;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Interfaces;
using AlgoVision.DataAccess.Context;
using Microsoft.EntityFrameworkCore;

namespace AlgoVision.DataAccess.Repositories;

public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly AlgoVisionDbContext Context;
    protected readonly DbSet<T> DbSet;

    public Repository(AlgoVisionDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await DbSet.FindAsync(new object[] { id }, cancellationToken);

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking().ToListAsync(cancellationToken);

    public virtual async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking().Where(predicate).ToListAsync(cancellationToken);

    public virtual async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) =>
        await DbSet.AnyAsync(predicate, cancellationToken);

    public virtual async Task AddAsync(T entity, CancellationToken cancellationToken = default) =>
        await DbSet.AddAsync(entity, cancellationToken);

    public virtual async Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default) =>
        await DbSet.AddRangeAsync(entities, cancellationToken);

    public virtual void Update(T entity) => DbSet.Update(entity);
    public virtual void Remove(T entity) => DbSet.Remove(entity);
    public virtual void RemoveRange(IEnumerable<T> entities) => DbSet.RemoveRange(entities);
}

public class AIConversationRepository : Repository<AIConversation>, IAIConversationRepository
{
    public AIConversationRepository(AlgoVisionDbContext context) : base(context) { }

    public async Task<AIConversation?> GetWithMessagesAsync(int conversationId, CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(c => c.Messages.OrderBy(m => m.Id))
            .FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken);

    public async Task<IReadOnlyList<AIConversation>> GetUserConversationsAsync(int userId, CancellationToken cancellationToken = default) =>
        await DbSet
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
}

public class UnitOfWork : IUnitOfWork
{
    private readonly AlgoVisionDbContext _context;

    public UnitOfWork(AlgoVisionDbContext context)
    {
        _context = context;
        Users = new Repository<User>(context);
        AlgorithmCategories = new Repository<AlgorithmCategory>(context);
        Algorithms = new Repository<Algorithm>(context);
        SavedDatasets = new Repository<SavedDataset>(context);
        Simulations = new Repository<Simulation>(context);
        SimulationSteps = new Repository<SimulationStepEntity>(context);
        PerformanceResults = new Repository<PerformanceResult>(context);
        AIConversations = new AIConversationRepository(context);
        AIConversationMessages = new Repository<AIConversationMessage>(context);
        Projects = new Repository<Project>(context);
        RepositoryAnalyses = new Repository<RepositoryAnalysis>(context);
        Findings = new Repository<Finding>(context);
        Recommendations = new Repository<Recommendation>(context);
        IdeaSessions = new Repository<IdeaSession>(context);
        DesignOptions = new Repository<DesignOption>(context);
    }

    public IRepository<User> Users { get; }
    public IRepository<AlgorithmCategory> AlgorithmCategories { get; }
    public IRepository<Algorithm> Algorithms { get; }
    public IRepository<SavedDataset> SavedDatasets { get; }
    public IRepository<Simulation> Simulations { get; }
    public IRepository<SimulationStepEntity> SimulationSteps { get; }
    public IRepository<PerformanceResult> PerformanceResults { get; }
    public IAIConversationRepository AIConversations { get; }
    public IRepository<AIConversationMessage> AIConversationMessages { get; }
    public IRepository<Project> Projects { get; }
    public IRepository<RepositoryAnalysis> RepositoryAnalyses { get; }
    public IRepository<Finding> Findings { get; }
    public IRepository<Recommendation> Recommendations { get; }
    public IRepository<IdeaSession> IdeaSessions { get; }
    public IRepository<DesignOption> DesignOptions { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);

    public void Dispose() => _context.Dispose();
}
