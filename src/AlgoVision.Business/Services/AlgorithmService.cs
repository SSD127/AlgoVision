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
        if (!await _uow.AlgorithmCategories.ExistsAsync(c => c.Id == dto.CategoryId))
            throw new ValidationException("Seçilen kategori bulunamadı.");
        if (await _uow.Algorithms.ExistsAsync(a => a.Type == dto.Type))
            throw new ValidationException("Bu algoritma türü katalogda zaten mevcut.");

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

    public async Task<AlgorithmDto> UpdateAlgorithmAsync(AlgorithmDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ValidationException("Algoritma adı boş bırakılamaz.");
        var algorithm = await _uow.Algorithms.GetByIdAsync(dto.Id)
            ?? throw new EntityNotFoundException(nameof(Algorithm), dto.Id);
        if (!await _uow.AlgorithmCategories.ExistsAsync(c => c.Id == dto.CategoryId))
            throw new ValidationException("Seçilen kategori bulunamadı.");
        if (await _uow.Algorithms.ExistsAsync(a => a.Id != dto.Id && a.Type == dto.Type))
            throw new ValidationException("Bu algoritma türü başka bir katalog kaydında kullanılıyor.");

        algorithm.CategoryId = dto.CategoryId;
        algorithm.Name = dto.Name.Trim();
        algorithm.Description = dto.Description;
        algorithm.Pseudocode = dto.Pseudocode;
        algorithm.BestCase = dto.BestCase;
        algorithm.AverageCase = dto.AverageCase;
        algorithm.WorstCase = dto.WorstCase;
        algorithm.SpaceComplexity = dto.SpaceComplexity;
        algorithm.Type = dto.Type;
        _uow.Algorithms.Update(algorithm);
        await _uow.SaveChangesAsync();
        return dto with { Name = algorithm.Name };
    }

    public async Task<AlgorithmCategory> AddCategoryAsync(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ValidationException("Kategori adı boş bırakılamaz.");
        if (await _uow.AlgorithmCategories.ExistsAsync(c => c.Name.ToUpper() == name.Trim().ToUpper()))
            throw new ValidationException("Bu kategori zaten mevcut.");
        var category = new AlgorithmCategory(name.Trim(), description.Trim());
        await _uow.AlgorithmCategories.AddAsync(category);
        await _uow.SaveChangesAsync();
        return category;
    }

    public async Task UpdateCategoryAsync(int id, string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ValidationException("Kategori adı boş bırakılamaz.");
        var category = await _uow.AlgorithmCategories.GetByIdAsync(id)
            ?? throw new EntityNotFoundException(nameof(AlgorithmCategory), id);
        if (await _uow.AlgorithmCategories.ExistsAsync(c => c.Id != id && c.Name.ToUpper() == name.Trim().ToUpper()))
            throw new ValidationException("Bu kategori zaten mevcut.");
        category.Name = name.Trim();
        category.Description = description.Trim();
        _uow.AlgorithmCategories.Update(category);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteCategoryAsync(int id)
    {
        var category = await _uow.AlgorithmCategories.GetByIdAsync(id)
            ?? throw new EntityNotFoundException(nameof(AlgorithmCategory), id);
        if (await _uow.Algorithms.ExistsAsync(a => a.CategoryId == id))
            throw new ValidationException("İçinde algoritma bulunan kategori silinemez.");
        _uow.AlgorithmCategories.Remove(category);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAlgorithmAsync(int id)
    {
        var algo = await _uow.Algorithms.GetByIdAsync(id);
        if (algo == null) throw new EntityNotFoundException(nameof(Algorithm), id);

        _uow.Algorithms.Remove(algo);
        await _uow.SaveChangesAsync();
    }
}
