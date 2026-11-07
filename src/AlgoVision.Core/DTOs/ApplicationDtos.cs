using AlgoVision.Core.Enums;

namespace AlgoVision.Core.DTOs;

public record UserDto(int Id, string Username, string Email, string? DisplayName, DateTime CreatedAt);

public record UserRegisterDto(string Username, string Email, string Password, string? DisplayName = null);

public record UserLoginDto(string Username, string Password);

public record AlgorithmDto(
    int Id,
    int CategoryId,
    string CategoryName,
    string Name,
    string Description,
    string Pseudocode,
    string BestCase,
    string AverageCase,
    string WorstCase,
    string SpaceComplexity,
    AlgorithmType Type);

public record BenchmarkRequestDto(
    AlgorithmType AlgorithmType,
    int[] DataSizes,
    DatasetDistribution Distribution = DatasetDistribution.Random);

public enum DatasetDistribution
{
    Random = 1,
    Sorted = 2,
    ReverseSorted = 3,
    NearlySorted = 4,
    FewUnique = 5
}

public record BenchmarkResultItemDto(
    string AlgorithmName,
    int DataSize,
    double ElapsedMilliseconds,
    long Comparisons,
    long Swaps,
    long MemoryBytes);
