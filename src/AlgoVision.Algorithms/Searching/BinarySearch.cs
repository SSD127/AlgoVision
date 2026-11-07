using System.Diagnostics;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;

namespace AlgoVision.Algorithms.Searching;

public class BinarySearch : SearchingAlgorithmBase
{
    public override string Name => "Binary Search";
    public override AlgorithmType Type => AlgorithmType.BinarySearch;
    public override string Description => "Sıralı dizilerde arama alanını her adımda ikiye bölerek logaritmik sürede sonuca ulaşan son derece verimli arama algoritması.";
    public override string Pseudocode =>
@"low = 0, high = n - 1
while low <= high:
    mid = (low + high) / 2
    if arr[mid] == target: return mid
    else if arr[mid] < target: low = mid + 1
    else: high = mid - 1
return -1";

    public override string BestCaseComplexity => "Ω(1)";
    public override string AverageCaseComplexity => "Θ(log n)";
    public override string WorstCaseComplexity => "O(log n)";
    public override string SpaceComplexity => "O(1)";

    private static void ValidateSorted(int[] array)
    {
        for (int i = 0; i < array.Length - 1; i++)
        {
            if (array[i] > array[i + 1])
            {
                throw new ValidationException("Binary Search için girdi dizisi küçükten büyüğe sıralı olmalıdır!");
            }
        }
    }

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var searchInput = ExtractSearchInput(input);
        var array = searchInput.Array;
        var target = searchInput.Target;

        // Requirement: Sorted input validation
        ValidateSorted(array);

        var steps = new List<SimulationStep>();
        var n = array.Length;
        var stepNum = 1;
        long comparisons = 0;
        long ops = 0;

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Highlight,
            Array.Empty<int>(),
            SerializeState(array, target),
            $"Dizi doğrulandı (sıralı). Hedef: {target}, Dizi boyutu: {n}.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        int low = 0;
        int high = n - 1;
        int foundIdx = -1;

        while (low <= high)
        {
            int mid = low + (high - low) / 2;
            comparisons++;
            ops++;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.PivotSelect,
                new[] { low, mid, high },
                SerializeState(array, target),
                $"Arama aralığı: [{low}..{high}], Ortanca (mid) indeks {mid} ({array[mid]}).",
                new MetricsSnapshot(comparisons, 0, ops, 0)
            ));

            if (array[mid] == target)
            {
                foundIdx = mid;
                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Found,
                    new[] { mid },
                    SerializeState(array, target),
                    $"Hedef {target} indeks {mid}'de bulundu!",
                    new MetricsSnapshot(comparisons, 0, ops, 0)
                ));
                break;
            }
            else if (array[mid] < target)
            {
                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Compare,
                    new[] { mid },
                    SerializeState(array, target),
                    $"{array[mid]} < {target} olduğu için sol yarı elendi, sağ yarıya odaklanılıyor.",
                    new MetricsSnapshot(comparisons, 0, ops, 0)
                ));
                low = mid + 1;
            }
            else
            {
                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Compare,
                    new[] { mid },
                    SerializeState(array, target),
                    $"{array[mid]} > {target} olduğu için sağ yarı elendi, sol yarıya odaklanılıyor.",
                    new MetricsSnapshot(comparisons, 0, ops, 0)
                ));
                high = mid - 1;
            }
        }

        if (foundIdx == -1)
        {
            steps.Add(new SimulationStep(
                stepNum,
                StepOperationType.NotFound,
                Array.Empty<int>(),
                SerializeState(array, target),
                $"Hedef {target} dizide bulunamadı. Toplam {comparisons} karşılaştırma yapıldı.",
                new MetricsSnapshot(comparisons, 0, ops, 0)
            ));
        }
        else
        {
            steps.Add(new SimulationStep(
                stepNum,
                StepOperationType.Complete,
                new[] { foundIdx },
                SerializeState(array, target),
                $"Binary Search başarıyla tamamlandı (indeks {foundIdx}).",
                new MetricsSnapshot(comparisons, 0, ops, 0)
            ));
        }

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var searchInput = ExtractSearchInput(input);
        var array = searchInput.Array;
        var target = searchInput.Target;
        ValidateSorted(array);

        long comparisons = 0;
        long ops = 0;

        var sw = Stopwatch.StartNew();
        int low = 0;
        int high = array.Length - 1;
        while (low <= high)
        {
            int mid = low + (high - low) / 2;
            comparisons++;
            ops++;
            if (array[mid] == target) break;
            if (array[mid] < target) low = mid + 1;
            else high = mid - 1;
        }
        sw.Stop();

        return new MetricsSnapshot(comparisons, 0, ops, sw.Elapsed.TotalMilliseconds);
    }
}
