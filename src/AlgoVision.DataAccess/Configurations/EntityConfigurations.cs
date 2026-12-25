using AlgoVision.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlgoVision.DataAccess.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Username).IsRequired().HasMaxLength(50);
        builder.HasIndex(u => u.Username).IsUnique();
        builder.Property(u => u.Email).IsRequired().HasMaxLength(150);
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Property(u => u.PasswordHash).IsRequired();

        builder.HasMany(u => u.Simulations).WithOne(s => s.User).HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(u => u.SavedDatasets).WithOne(d => d.User).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(u => u.AIConversations).WithOne(c => c.User).HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(u => u.Projects).WithOne(p => p.User).HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(u => u.IdeaSessions).WithOne(i => i.User).HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class AlgorithmCategoryConfiguration : IEntityTypeConfiguration<AlgorithmCategory>
{
    public void Configure(EntityTypeBuilder<AlgorithmCategory> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Description).HasMaxLength(500);
        builder.HasMany(c => c.Algorithms).WithOne(a => a.Category).HasForeignKey(a => a.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AlgorithmConfiguration : IEntityTypeConfiguration<Algorithm>
{
    public void Configure(EntityTypeBuilder<Algorithm> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Name).IsRequired().HasMaxLength(120);
        builder.Property(a => a.BestCase).HasMaxLength(50);
        builder.Property(a => a.AverageCase).HasMaxLength(50);
        builder.Property(a => a.WorstCase).HasMaxLength(50);
        builder.Property(a => a.SpaceComplexity).HasMaxLength(50);
        builder.HasMany(a => a.Simulations).WithOne(s => s.Algorithm).HasForeignKey(s => s.AlgorithmId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SimulationConfiguration : IEntityTypeConfiguration<Simulation>
{
    public void Configure(EntityTypeBuilder<Simulation> builder)
    {
        builder.HasKey(s => s.Id);
        builder.HasOne(s => s.Dataset).WithMany(d => d.Simulations).HasForeignKey(s => s.DatasetId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(s => s.Steps).WithOne(st => st.Simulation).HasForeignKey(st => st.SimulationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(s => s.PerformanceResult).WithOne(p => p.Simulation).HasForeignKey<PerformanceResult>(p => p.SimulationId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class AIConversationConfiguration : IEntityTypeConfiguration<AIConversation>
{
    public void Configure(EntityTypeBuilder<AIConversation> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Title).IsRequired().HasMaxLength(200);
        builder.HasMany(c => c.Messages).WithOne(m => m.Conversation).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(160);
        builder.Property(p => p.SourceLocation).IsRequired().HasMaxLength(500);
        builder.HasMany(p => p.Analyses).WithOne(a => a.Project).HasForeignKey(a => a.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class RepositoryAnalysisConfiguration : IEntityTypeConfiguration<RepositoryAnalysis>
{
    public void Configure(EntityTypeBuilder<RepositoryAnalysis> builder)
    {
        builder.HasKey(a => a.Id);
        builder.HasMany(a => a.Findings).WithOne(f => f.Analysis).HasForeignKey(f => f.AnalysisId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(a => a.Recommendations).WithOne(r => r.Analysis).HasForeignKey(r => r.AnalysisId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class FindingConfiguration : IEntityTypeConfiguration<Finding>
{
    public void Configure(EntityTypeBuilder<Finding> builder)
    {
        builder.HasKey(f => f.Id);
        builder.Property(f => f.FindingKey).IsRequired().HasMaxLength(64);
        builder.Property(f => f.Title).IsRequired().HasMaxLength(240);
        builder.Property(f => f.FilePath).IsRequired().HasMaxLength(400);
        builder.HasMany(f => f.Recommendations).WithOne(r => r.Finding).HasForeignKey(r => r.FindingId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class IdeaSessionConfiguration : IEntityTypeConfiguration<IdeaSession>
{
    public void Configure(EntityTypeBuilder<IdeaSession> builder)
    {
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Title).IsRequired().HasMaxLength(200);
        builder.HasMany(i => i.DesignOptions).WithOne(d => d.IdeaSession).HasForeignKey(d => d.IdeaSessionId).OnDelete(DeleteBehavior.Cascade);
    }
}
