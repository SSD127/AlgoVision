using System.Diagnostics;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Searching;

public class LinearSearch : SearchingAlgorithmBase
{
    public override string Name => "Linear Search";
    public override AlgorithmType Type => AlgorithmType.LinearSearch;
    public override string Description => "Dizideki her bir elemanı baştan sona tek tek kontrol eden arama algoritması. Sıralı olmayan dizilerde de çalışır.";
    public override string Pseudocode =>
@"for i = 0 to n-1:
    if arr[i] == target:
        return i
return -1";

    public override string BestCaseComplexity => "Ω(1)";
    public override string AverageCaseComplexity => "Θ(n)";
    public override string WorstCaseComplexity => "O(n)";
    public override string SpaceComplexity => "O(1)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var searchInput = ExtractSearchInput(input);
        var array = searchInput.Array;
        var target = searchInput.Target;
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
            $"Arama başlatıldı. Hedef: {target}, Dizi boyutu: {n}.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        int foundIdx = -1;
        for (int i = 0; i < n; i++)
        {
            comparisons++;
            ops++;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.Compare,
                new[] { i },
                SerializeState(array, target),
                $"İndeks {i} ({array[i]}) hedef {target} ile karşılaştırılıyor.",
                new MetricsSnapshot(comparisons, 0, ops, 0)
            ));

            if (array[i] == target)
            {
                foundIdx = i;
                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Found,
                    new[] { i },
                    SerializeState(array, target),
                    $"Hedef {target} indeks {i}'de bulundu!",
                    new MetricsSnapshot(comparisons, 0, ops, 0)
                ));
                break;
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
                $"Arama başarıyla sonuçlandı (indeks {foundIdx}).",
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
        long comparisons = 0;
        long ops = 0;

        var sw = Stopwatch.StartNew();
        for (int i = 0; i < array.Length; i++)
        {
            comparisons++;
            ops++;
            if (array[i] == target) break;
        }
        sw.Stop();

        return new MetricsSnapshot(comparisons, 0, ops, sw.Elapsed.TotalMilliseconds);
    }
}
