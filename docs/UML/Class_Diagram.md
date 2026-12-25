# AlgoVision — Birleşik Mimari ve UML Sınıf Diyagramı

Birleşik Mimari Dokümanı Bölüm 6, 8 ve 10 doğrultusunda katmanlı mimari ve ana sınıf sözleşmeleri:

```mermaid
classDiagram
    class IAlgorithm {
        <<interface>>
        +string Name
        +AlgorithmType Type
        +AlgorithmCategoryType Category
        +GenerateSteps(object input) IReadOnlyList~SimulationStep~
        +Benchmark(object input) MetricsSnapshot
    }
    class AlgorithmBase { <<abstract>> }
    class SortingAlgorithmBase { <<abstract>> }
    class SearchingAlgorithmBase { <<abstract>> }
    class GraphAlgorithmBase { <<abstract>> }

    IAlgorithm <|.. AlgorithmBase
    AlgorithmBase <|-- SortingAlgorithmBase
    AlgorithmBase <|-- SearchingAlgorithmBase
    AlgorithmBase <|-- BinarySearchTreeAlgorithm
    AlgorithmBase <|-- GraphAlgorithmBase

    class SimulationEngine {
        +PlaybackController Playback
        +SetupSimulation(AlgorithmType, object)
    }
    class BenchmarkService {
        +RunBenchmark(...) List~BenchmarkResultItemDto~
    }
    class IPolyMetricClient {
        <<interface>>
        +CheckHealthAsync()
        +AnalyzeAsync(AnalysisRequest)
    }
    class ArchitectureDesignEngine {
        +EvaluateRules(AnalysisResponse, files)
    }
    class IdeaArchitectureGenerator {
        +AnalyzeIdea(IdeaAnalysisInputDto) IdeaAnalysisResultDto
    }
    class IAssistantService {
        <<interface>>
        +SendPromptAsync(AIRequest)
        +ExplainFindingAsync(FindingDto, string)
        +AdviseOnIdeaAsync(IdeaAnalysisResultDto, string)
    }

    SimulationEngine --> IAlgorithm
    BenchmarkService --> IAlgorithm
    RepositoryIntelligenceUseCase --> IPolyMetricClient
    RepositoryIntelligenceUseCase --> ArchitectureDesignEngine
    IdeaToArchitectureUseCase --> IdeaArchitectureGenerator
    EngineeringAdvisorUseCase --> IAssistantService
```
