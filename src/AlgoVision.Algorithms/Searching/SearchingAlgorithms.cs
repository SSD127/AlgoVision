using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;

namespace AlgoVision.Algorithms.Searching;

public class LinearSearch : SearchingAlgorithmBase
{
    public override string Name => "Linear Search";
    public override AlgorithmType Type => AlgorithmType.LinearSearch;
    public override string Description => "Diziyi baştan sona sırayla tarayarak aranan hedef değeri bulur.";
    public override string Pseudocode =>
@"for i = 0 to n - 1:
    if A[i] == target:
        return i
return -1";
    public override string BestCaseComplexity => "Ω(1)";
    public override string AverageCaseComplexity => "Θ(n)";
    public override string WorstCaseComplexity => "O(n)";
    public override string SpaceComplexity => "O(1)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var search = ExtractSearchInput(input);
        var arr = search.Array;
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        var stateJson = JsonSerializer.Serialize(arr);

        for (int i = 0; i < arr.Length; i++)
        {
            comparisons++;
            steps.Add(new SimulationStep(stepNum++, StepOperationType.Compare, new[] { i }, stateJson,
                $"İndeks {i}: A[{i}]={arr[i]} == {search.Target} kontrol ediliyor.",
                new MetricsSnapshot(comparisons, 0, comparisons, 0), "Array"));

            if (arr[i] == search.Target)
            {
                steps.Add(new SimulationStep(stepNum, StepOperationType.Found, new[] { i }, stateJson,
                    $"Hedef {search.Target}, indeks {i} konumunda bulundu.",
                    new MetricsSnapshot(comparisons, 0, comparisons, 0), "Array"));
                return steps;
            }
        }

        steps.Add(new SimulationStep(stepNum, StepOperationType.NotFound, Array.Empty<int>(), stateJson,
            $"Hedef {search.Target} dizide bulunamadı.",
            new MetricsSnapshot(comparisons, 0, comparisons, 0), "Array"));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var search = ExtractSearchInput(input);
        var arr = search.Array;
        long comparisons = 0;
        var sw = Stopwatch.StartNew();

        for (int i = 0; i < arr.Length; i++)
        {
            comparisons++;
            if (arr[i] == search.Target) break;
        }

        sw.Stop();
        return new MetricsSnapshot(comparisons, 0, comparisons, sw.Elapsed.TotalMilliseconds, 32);
    }
}

public class BinarySearch : SearchingAlgorithmBase
{
    public override string Name => "Binary Search";
    public override AlgorithmType Type => AlgorithmType.BinarySearch;
    public override string Description => "Sıralı dizide arama aralığını her adımda yarıya indirerek hedefi O(log n) sürede arar.";
    public override string Pseudocode =>
@"low = 0, high = n - 1
while low <= high:
    mid = low + (high - low) / 2
    if A[mid] == target: return mid
    if A[mid] < target: low = mid + 1
    else: high = mid - 1
return -1";
    public override string BestCaseComplexity => "Ω(1)";
    public override string AverageCaseComplexity => "Θ(log n)";
    public override string WorstCaseComplexity => "O(log n)";
    public override string SpaceComplexity => "O(1)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var search = ExtractSearchInput(input);
        var arr = search.Array;
        if (!IsSortedAscending(arr))
        {
            throw new ValidationException("Binary Search yalnızca artan sırada diziler üzerinde çalıştırılabilir.");
        }

        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        var stateJson = JsonSerializer.Serialize(arr);
        int low = 0, high = arr.Length - 1;

        while (low <= high)
        {
            int mid = low + (high - low) / 2;
            comparisons++;
            steps.Add(new SimulationStep(stepNum++, StepOperationType.Compare, new[] { low, mid, high }, stateJson,
                $"Aralık [{low}..{high}], orta indeks mid={mid} (A[mid]={arr[mid]}) ile hedef {search.Target} karşılaştırılıyor.",
                new MetricsSnapshot(comparisons, 0, comparisons, 0), "Array"));

            if (arr[mid] == search.Target)
            {
                steps.Add(new SimulationStep(stepNum, StepOperationType.Found, new[] { mid }, stateJson,
                    $"Hedef {search.Target}, indeks {mid} konumunda bulundu.",
                    new MetricsSnapshot(comparisons, 0, comparisons, 0), "Array"));
                return steps;
            }

            if (arr[mid] < search.Target) low = mid + 1;
            else high = mid - 1;
        }

        steps.Add(new SimulationStep(stepNum, StepOperationType.NotFound, Array.Empty<int>(), stateJson,
            $"Hedef {search.Target} sıralı dizide bulunamadı.",
            new MetricsSnapshot(comparisons, 0, comparisons, 0), "Array"));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var search = ExtractSearchInput(input);
        var arr = search.Array;
        if (!IsSortedAscending(arr))
        {
            throw new ValidationException("Binary Search yalnızca artan sırada diziler üzerinde çalıştırılabilir.");
        }

        long comparisons = 0;
        var sw = Stopwatch.StartNew();
        int low = 0, high = arr.Length - 1;

        while (low <= high)
        {
            int mid = low + (high - low) / 2;
            comparisons++;
            if (arr[mid] == search.Target) break;
            if (arr[mid] < search.Target) low = mid + 1;
            else high = mid - 1;
        }

        sw.Stop();
        return new MetricsSnapshot(comparisons, 0, comparisons, sw.Elapsed.TotalMilliseconds, 32);
    }
}
