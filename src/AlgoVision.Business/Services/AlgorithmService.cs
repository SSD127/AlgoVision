using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.Business.Services;

public class AlgorithmService
{
    private readonly IUnitOfWork _uow;

    public AlgorithmService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<IReadOnlyList<AlgorithmCategory>> GetCategoriesAsync()
    {
        return await _uow.AlgorithmCategories.GetAllAsync();
    }

    public async Task<IReadOnlyList<AlgorithmDto>> GetAllAlgorithmsAsync()
    {
        var algorithms = await _uow.Algorithms.GetAllAsync();
        var categories = (await _uow.AlgorithmCategories.GetAllAsync()).ToDictionary(c => c.Id, c => c.Name);

        return algorithms.Select(a => new AlgorithmDto(
            a.Id,
            a.CategoryId,
            categories.TryGetValue(a.CategoryId, out var catName) ? catName : "Genel",
            a.Name,
            a.Description,
            a.Pseudocode,
            a.BestCase,
            a.AverageCase,
            a.WorstCase,
            a.SpaceComplexity,
            a.Type
        )).ToList();
    }

    public async Task<AlgorithmDto?> GetAlgorithmByIdAsync(int id)
    {
        var a = await _uow.Algorithms.GetByIdAsync(id);
        if (a == null) return null;

        var category = await _uow.AlgorithmCategories.GetByIdAsync(a.CategoryId);

        return new AlgorithmDto(
            a.Id,
            a.CategoryId,
            category?.Name ?? "Genel",
            a.Name,
            a.Description,
            a.Pseudocode,
            a.BestCase,
            a.AverageCase,
            a.WorstCase,
            a.SpaceComplexity,
            a.Type
        );
    }

    public async Task<AlgorithmDto> AddAlgorithmAsync(AlgorithmDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new ValidationException("Algoritma adı boş bırakılamaz.");
        }

        var algorithm = new Algorithm(
            dto.CategoryId,
            dto.Name.Trim(),
            dto.Description,
            dto.Pseudocode,
            dto.BestCase,
            dto.AverageCase,
            dto.WorstCase,
            dto.SpaceComplexity,
            dto.Type
        );

        await _uow.Algorithms.AddAsync(algorithm);
        await _uow.SaveChangesAsync();

        return dto with { Id = algorithm.Id };
    }

    public async Task DeleteAlgorithmAsync(int id)
    {
        var algo = await _uow.Algorithms.GetByIdAsync(id);
        if (algo == null) throw new EntityNotFoundException(nameof(Algorithm), id);

        _uow.Algorithms.Remove(algo);
        await _uow.SaveChangesAsync();
    }
}
