using System.Text.Json;
using AlgoVision.Business.Validators;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.Business.Services;

public class DatasetService
{
    private readonly IUnitOfWork _uow;

    public DatasetService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<IReadOnlyList<SavedDataset>> GetUserDatasetsAsync(int userId) =>
        (await _uow.SavedDatasets.FindAsync(d => d.UserId == userId))
        .OrderByDescending(d => d.CreatedAt)
        .ToList();

    public async Task<SavedDataset> SaveDatasetAsync(int userId, string name, string data, string dataType, int elementCount)
    {
        InputValidators.ValidateDataset(name, data);
        var entity = new SavedDataset(userId, name.Trim(), data.Trim(), dataType, elementCount);
        await _uow.SavedDatasets.AddAsync(entity);
        await _uow.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateDatasetAsync(int datasetId, string name, string data, int elementCount)
    {
        InputValidators.ValidateDataset(name, data);
        var entity = await _uow.SavedDatasets.GetByIdAsync(datasetId)
                     ?? throw new EntityNotFoundException(nameof(SavedDataset), datasetId);
        entity.Name = name.Trim();
        entity.Data = data.Trim();
        entity.ElementCount = elementCount;
        _uow.SavedDatasets.Update(entity);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteDatasetAsync(int datasetId)
    {
        var entity = await _uow.SavedDatasets.GetByIdAsync(datasetId)
                     ?? throw new EntityNotFoundException(nameof(SavedDataset), datasetId);
        _uow.SavedDatasets.Remove(entity);
        await _uow.SaveChangesAsync();
    }
}

public class SimulationHistoryService
{
    private readonly IUnitOfWork _uow;

    public SimulationHistoryService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<Simulation> SaveSimulationAsync(
        int userId,
        AlgorithmType algorithmType,
        int? datasetId,
        IReadOnlyList<SimulationStep> steps,
        PerformanceResult performance,
        string? note = null,
        bool saveSteps = true)
    {
        var algo = (await _uow.Algorithms.FindAsync(a => a.Type == algorithmType)).FirstOrDefault();
        if (algo == null)
            throw new ValidationException($"Veritabanında '{algorithmType}' algoritması bulunamadı.");

        var sim = new Simulation(userId, algo.Id, datasetId, note)
        {
            Status = SimulationStatus.Saved
        };
        await _uow.Simulations.AddAsync(sim);
        await _uow.SaveChangesAsync();

        performance.SimulationId = sim.Id;
        await _uow.PerformanceResults.AddAsync(performance);

        if (saveSteps && steps.Count > 0)
        {
            var stepEntities = steps.Select(s => new SimulationStepEntity
            {
                SimulationId = sim.Id,
                StepNumber = s.StepNumber,
                Operation = s.OperationType,
                StateData = s.StateData,
                Description = s.Description,
                AffectedIndices = JsonSerializer.Serialize(s.AffectedElements),
                MetricsJson = JsonSerializer.Serialize(s.MetricsSnapshot)
            });
            await _uow.SimulationSteps.AddRangeAsync(stepEntities);
        }

        await _uow.SaveChangesAsync();
        return sim;
    }

    public async Task<IReadOnlyList<(Simulation Sim, string AlgorithmName, AlgorithmType Type, PerformanceResult? Perf)>> GetUserSimulationsAsync(int userId)
    {
        var sims = (await _uow.Simulations.FindAsync(s => s.UserId == userId))
            .OrderByDescending(s => s.CreatedAt)
            .ToList();
        var algos = (await _uow.Algorithms.GetAllAsync()).ToDictionary(a => a.Id);
        var perfs = (await _uow.PerformanceResults.GetAllAsync()).ToDictionary(p => p.SimulationId);

        return sims.Select(s =>
        {
            algos.TryGetValue(s.AlgorithmId, out var a);
            perfs.TryGetValue(s.Id, out var p);
            return (s, a?.Name ?? $"Algo#{s.AlgorithmId}", a?.Type ?? AlgorithmType.BubbleSort, p);
        }).ToList();
    }

    public async Task<IReadOnlyList<SimulationStep>> LoadSimulationStepsAsync(int simulationId, string visualMode = "Array")
    {
        var entities = (await _uow.SimulationSteps.FindAsync(st => st.SimulationId == simulationId))
            .OrderBy(st => st.StepNumber)
            .ToList();

        return entities.Select(e =>
        {
            var affected = string.IsNullOrWhiteSpace(e.AffectedIndices)
                ? Array.Empty<int>()
                : JsonSerializer.Deserialize<int[]>(e.AffectedIndices) ?? Array.Empty<int>();
            var metrics = string.IsNullOrWhiteSpace(e.MetricsJson)
                ? new MetricsSnapshot(0, 0, 0, 0)
                : JsonSerializer.Deserialize<MetricsSnapshot>(e.MetricsJson) ?? new MetricsSnapshot(0, 0, 0, 0);
            return new SimulationStep(e.StepNumber, e.Operation, affected, e.StateData, e.Description, metrics, visualMode);
        }).ToList();
    }

    public async Task DeleteSimulationAsync(int simulationId)
    {
        var sim = await _uow.Simulations.GetByIdAsync(simulationId)
                  ?? throw new EntityNotFoundException(nameof(Simulation), simulationId);
        _uow.Simulations.Remove(sim);
        await _uow.SaveChangesAsync();
    }
}

public class ComparisonService
{
    public ComparisonResultDto Compare(IReadOnlyList<BenchmarkResultItemDto> items)
    {
        if (items.Count == 0)
        {
            return new ComparisonResultDto(items, "-", "-", "-", "Karşılaştırma için sonuç bulunmuyor.");
        }

        var maxSize = items.Max(x => x.DataSize);
        var atMax = items.Where(x => x.DataSize == maxSize).ToList();

        var fastest = atMax.OrderBy(x => x.ElapsedMilliseconds).First();
        var fewestCmp = atMax.OrderBy(x => x.Comparisons).First();
        var lowestMem = atMax.OrderBy(x => x.MemoryBytes).First();

        var summary = $"N={maxSize} boyutunda en hızlı: {fastest.AlgorithmName} ({fastest.ElapsedMilliseconds:F4} ms), " +
                      $"en az karşılaştırma: {fewestCmp.AlgorithmName} ({fewestCmp.Comparisons}), " +
                      $"en düşük ek bellek: {lowestMem.AlgorithmName} ({lowestMem.MemoryBytes} B).";

        return new ComparisonResultDto(items, fastest.AlgorithmName, fewestCmp.AlgorithmName, lowestMem.AlgorithmName, summary);
    }
}

public class ConversationService
{
    private readonly IUnitOfWork _uow;

    public ConversationService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<AIConversation> StartConversationAsync(int userId, string title, AdvisorContextType contextType = AdvisorContextType.General, int? contextRefId = null)
    {
        var conv = new AIConversation
        {
            UserId = userId,
            Title = string.IsNullOrWhiteSpace(title) ? "Yeni Sohbet" : title.Trim(),
            ContextType = contextType,
            ContextRefId = contextRefId
        };
        await _uow.AIConversations.AddAsync(conv);
        await _uow.SaveChangesAsync();
        return conv;
    }

    public Task<IReadOnlyList<AIConversation>> GetUserConversationsAsync(int userId) =>
        _uow.AIConversations.GetUserConversationsAsync(userId);

    public Task<AIConversation?> GetConversationWithMessagesAsync(int conversationId) =>
        _uow.AIConversations.GetWithMessagesAsync(conversationId);

    public async Task AddMessageAsync(int conversationId, string role, string content, string? evidenceRef = null)
    {
        await _uow.AIConversationMessages.AddAsync(new AIConversationMessage
        {
            ConversationId = conversationId,
            Role = role,
            Content = content,
            EvidenceRef = evidenceRef
        });
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteConversationAsync(int userId, int conversationId)
    {
        var conv = await _uow.AIConversations.GetByIdAsync(conversationId);
        if (conv == null || conv.UserId != userId)
            throw new EntityNotFoundException(nameof(AIConversation), conversationId);
        _uow.AIConversations.Remove(conv);
        await _uow.SaveChangesAsync();
    }
}
