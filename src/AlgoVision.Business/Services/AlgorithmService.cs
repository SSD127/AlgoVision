using AlgoVision.Business.Mappers;
using AlgoVision.Business.Validators;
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

    public async Task<IReadOnlyList<AlgorithmCategory>> GetAllCategoriesAsync() =>
        await _uow.AlgorithmCategories.GetAllAsync();

    public async Task<AlgorithmCategory> AddCategoryAsync(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ValidationException("Kategori adı boş olamaz.");

        var category = new AlgorithmCategory(name.Trim(), description.Trim());
        await _uow.AlgorithmCategories.AddAsync(category);
        await _uow.SaveChangesAsync();
        return category;
    }

    public async Task UpdateCategoryAsync(int id, string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ValidationException("Kategori adı boş olamaz.");

        var cat = await _uow.AlgorithmCategories.GetByIdAsync(id)
                  ?? throw new EntityNotFoundException(nameof(AlgorithmCategory), id);
        cat.Name = name.Trim();
        cat.Description = description.Trim();
        _uow.AlgorithmCategories.Update(cat);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteCategoryAsync(int id)
    {
        var cat = await _uow.AlgorithmCategories.GetByIdAsync(id)
                  ?? throw new EntityNotFoundException(nameof(AlgorithmCategory), id);
        if (await _uow.Algorithms.ExistsAsync(a => a.CategoryId == id))
            throw new ValidationException("Bu kategoriye bağlı algoritmalar olduğu için silinemez.");
        _uow.AlgorithmCategories.Remove(cat);
        await _uow.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AlgorithmDto>> GetAllAlgorithmsAsync()
    {
        var categories = (await _uow.AlgorithmCategories.GetAllAsync()).ToDictionary(c => c.Id, c => c.Name);
        var algos = await _uow.Algorithms.GetAllAsync();
        return algos.Select(a => EntityMappers.ToDto(a, categories.GetValueOrDefault(a.CategoryId, "Genel"))).ToList();
    }

    public async Task<IReadOnlyList<AlgorithmDto>> SearchAlgorithmsAsync(string? query, int? categoryId = null)
    {
        var all = await GetAllAlgorithmsAsync();
        return all.Where(a =>
            (!categoryId.HasValue || a.CategoryId == categoryId.Value) &&
            (string.IsNullOrWhiteSpace(query) ||
             a.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             a.Description.Contains(query, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    public async Task<AlgorithmDto> AddAlgorithmAsync(int categoryId, string name, string description, string pseudocode,
        string bestCase, string averageCase, string worstCase, string spaceComplexity, AlgorithmType type)
    {
        InputValidators.ValidateAlgorithmInput(name, bestCase, averageCase, worstCase, spaceComplexity);
        var cat = await _uow.AlgorithmCategories.GetByIdAsync(categoryId)
                  ?? throw new EntityNotFoundException(nameof(AlgorithmCategory), categoryId);

        var entity = new Algorithm(categoryId, name.Trim(), description.Trim(), pseudocode, bestCase.Trim(),
            averageCase.Trim(), worstCase.Trim(), spaceComplexity.Trim(), type);
        await _uow.Algorithms.AddAsync(entity);
        await _uow.SaveChangesAsync();
        return EntityMappers.ToDto(entity, cat.Name);
    }

    public async Task UpdateAlgorithmAsync(int id, int categoryId, string name, string description, string pseudocode,
        string bestCase, string averageCase, string worstCase, string spaceComplexity, AlgorithmType type)
    {
        InputValidators.ValidateAlgorithmInput(name, bestCase, averageCase, worstCase, spaceComplexity);
        var entity = await _uow.Algorithms.GetByIdAsync(id)
                     ?? throw new EntityNotFoundException(nameof(Algorithm), id);
        entity.CategoryId = categoryId;
        entity.Name = name.Trim();
        entity.Description = description.Trim();
        entity.Pseudocode = pseudocode;
        entity.BestCase = bestCase.Trim();
        entity.AverageCase = averageCase.Trim();
        entity.WorstCase = worstCase.Trim();
        entity.SpaceComplexity = spaceComplexity.Trim();
        entity.Type = type;

        _uow.Algorithms.Update(entity);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAlgorithmAsync(int id)
    {
        var entity = await _uow.Algorithms.GetByIdAsync(id)
                     ?? throw new EntityNotFoundException(nameof(Algorithm), id);
        _uow.Algorithms.Remove(entity);
        await _uow.SaveChangesAsync();
    }
}
