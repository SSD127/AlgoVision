using System.Text.Json;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;

namespace AlgoVision.Algorithms.Abstractions;

public record SearchInput(int[] Array, int Target);

public abstract class SearchingAlgorithmBase : AlgorithmBase
{
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Searching;

    protected static SearchInput ExtractSearchInput(object input)
    {
        return input switch
        {
            SearchInput si => si,
            ValueTuple<int[], int> tuple => new SearchInput(tuple.Item1, tuple.Item2),
            int[] arr => new SearchInput(arr, arr.Length > 0 ? arr[arr.Length / 2] : 0),
            _ => throw new ValidationException("Arama algoritması için dizi ve hedef değer gereklidir.")
        };
    }

    protected static string SerializeState(int[] array, int target)
    {
        return JsonSerializer.Serialize(new { Array = array, Target = target });
    }
}
