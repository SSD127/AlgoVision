using AlgoVision.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlgoVision.DataAccess.Context;

public class AlgoVisionDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<AlgorithmCategory> AlgorithmCategories => Set<AlgorithmCategory>();
    public DbSet<Algorithm> Algorithms => Set<Algorithm>();
    public DbSet<SavedDataset> SavedDatasets => Set<SavedDataset>();
    public DbSet<Simulation> Simulations => Set<Simulation>();
    public DbSet<SimulationStepEntity> SimulationSteps => Set<SimulationStepEntity>();
    public DbSet<PerformanceResult> PerformanceResults => Set<PerformanceResult>();
    public DbSet<AIConversation> AIConversations => Set<AIConversation>();
    public DbSet<AIConversationMessage> AIConversationMessages => Set<AIConversationMessage>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<RepositoryAnalysis> RepositoryAnalyses => Set<RepositoryAnalysis>();
    public DbSet<Finding> Findings => Set<Finding>();
    public DbSet<Recommendation> Recommendations => Set<Recommendation>();
    public DbSet<IdeaSession> IdeaSessions => Set<IdeaSession>();
    public DbSet<DesignOption> DesignOptions => Set<DesignOption>();

    public AlgoVisionDbContext() { }
    public AlgoVisionDbContext(DbContextOptions<AlgoVisionDbContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "algovision.db");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AlgoVisionDbContext).Assembly);
    }
}
