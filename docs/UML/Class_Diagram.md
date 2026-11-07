# AlgoVision - Nesne Yönelimli Mimari & UML Sınıf Diyagramı

AlgoVision mimarisi, SOLID prensiplerine ve katmanlı mimariye (Clean Architecture) uygun olarak tasarlanmıştır.

```mermaid
classDiagram
    class IAlgorithm {
        <<interface>>
        +string Name
        +AlgorithmType Type
        +AlgorithmCategoryType Category
        +string BestCaseComplexity
        +string AverageCaseComplexity
        +string WorstCaseComplexity
        +string SpaceComplexity
        +GenerateSteps(object input) IReadOnlyList~SimulationStep~
        +Benchmark(object input) MetricsSnapshot
    }

    class AlgorithmBase {
        <<abstract>>
        +GenerateSteps(object input)*
        +Benchmark(object input)*
    }

    class SortingAlgorithmBase {
        <<abstract>>
        #ExtractArray(object input) int[]
        #SerializeState(int[] array) string
        #Swap(int[] array, int i, int j)
    }

    class BubbleSort {
        +GenerateSteps(object input)
        +Benchmark(object input)
    }

    class QuickSort {
        +GenerateSteps(object input)
        +Benchmark(object input)
    }

    class MergeSort {
        +GenerateSteps(object input)
        +Benchmark(object input)
    }

    class SearchingAlgorithmBase {
        <<abstract>>
        #ExtractSearchInput(object input) SearchInput
    }

    class BinarySearch {
        -ValidateSorted(int[] array)
        +GenerateSteps(object input)
        +Benchmark(object input)
    }

    class SimulationEngine {
        +PlaybackController Playback
        +IAlgorithm CurrentAlgorithm
        +IReadOnlyList~SimulationStep~ Steps
        +PerformanceResult LastPerformance
        +SetupSimulation(AlgorithmType type, object input)
    }

    class PlaybackController {
        -List~SimulationStep~ _steps
        -int _currentStepIndex
        -bool _isPlaying
        +int SpeedDelayMs
        +PlayAsync()
        +Pause()
        +StepForward() bool
        +StepBackward() bool
        +Reset()
    }

    class BenchmarkService {
        +GenerateDataset(int size, DatasetDistribution dist) int[]
        +RunBenchmark(IEnumerable~AlgorithmType~ algos, int[] sizes, DatasetDistribution dist)
    }

    class IAssistantService {
        <<interface>>
        +SendPromptAsync(AIRequest req) Task~AIResponse~
        +ExplainAlgorithmAsync(string name, string code) Task~AIResponse~
        +ExplainComplexityAsync(string name, string time, string space) Task~AIResponse~
        +GenerateQuizAsync(string name) Task~AIResponse~
    }

    class AIService {
        -HttpClient _httpClient
        -AIConfig _config
        +SendPromptAsync(AIRequest req)
    }

    IAlgorithm <|.. AlgorithmBase
    AlgorithmBase <|-- SortingAlgorithmBase
    AlgorithmBase <|-- SearchingAlgorithmBase
    SortingAlgorithmBase <|-- BubbleSort
    SortingAlgorithmBase <|-- QuickSort
    SortingAlgorithmBase <|-- MergeSort
    SearchingAlgorithmBase <|-- BinarySearch

    SimulationEngine --> PlaybackController : "yönetir"
    SimulationEngine --> IAlgorithm : "Strategy deseniyle çalıştırır"
    BenchmarkService --> IAlgorithm : "bağımsız çalıştırır"
    IAssistantService <|.. AIService
```
