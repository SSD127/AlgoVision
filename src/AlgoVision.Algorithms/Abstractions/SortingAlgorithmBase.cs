using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;

namespace AlgoVision.Algorithms.Abstractions;

public abstract class SortingAlgorithmBase : AlgorithmBase
{
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Sorting;

    protected static int[] ExtractArray(object input)
    {
        return input switch
        {
            int[] arr => (int[])arr.Clone(),
            IEnumerable<int> list => list.ToArray(),
            string str => str.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
                             .Select(int.Parse)
                             .ToArray(),
            _ => throw new ValidationException("Sıralama algoritması için geçerli bir tamsayı dizisi gereklidir.")
        };
    }

    protected static string SerializeState(int[] array)
    {
        return JsonSerializer.Serialize(array);
    }

    protected static void Swap(int[] array, int i, int j)
    {
        (array[i], array[j]) = (array[j], array[i]);
    }
}
