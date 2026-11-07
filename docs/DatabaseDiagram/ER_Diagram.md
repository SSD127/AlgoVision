# AlgoVision - Veritabanı ve İlişki (ER) Diyagramı

AlgoVision veritabanı **SQLite** üzerinde **Entity Framework Core Code-First** yaklaşımıyla yapılandırılmıştır.

```mermaid
erDiagram
    USERS ||--o{ SIMULATIONS : "oluşturur (1:N)"
    USERS ||--o{ SAVED_DATASETS : "kaydeder (1:N)"
    USERS ||--o{ AI_CONVERSATIONS : "yapar (1:N)"
    
    ALGORITHM_CATEGORIES ||--o{ ALGORITHMS : "barındırır (1:N)"
    ALGORITHMS ||--o{ SIMULATIONS : "yürütür (1:N)"
    
    SAVED_DATASETS ||--o{ SIMULATIONS : "kullanır (0..1:N)"
    
    SIMULATIONS ||--o{ SIMULATION_STEPS : "içerir (1:N)"
    SIMULATIONS ||--o| PERFORMANCE_RESULTS : "üretir (1:1)"
    
    AI_CONVERSATIONS ||--o{ AI_CONVERSATION_MESSAGES : "içerir (1:N)"

    USERS {
        int Id PK
        string Username
        string Email
        string PasswordHash
        string DisplayName
        datetime CreatedAt
    }

    ALGORITHM_CATEGORIES {
        int Id PK
        string Name
        string Description
        datetime CreatedAt
    }

    ALGORITHMS {
        int Id PK
        int CategoryId FK
        string Name
        string Description
        string Pseudocode
        string BestCase
        string AverageCase
        string WorstCase
        string SpaceComplexity
        int Type
        datetime CreatedAt
    }

    SAVED_DATASETS {
        int Id PK
        int UserId FK
        string Name
        string Data
        string DataType
        int ElementCount
        datetime CreatedAt
    }

    SIMULATIONS {
        int Id PK
        int UserId FK
        int AlgorithmId FK
        int DatasetId FK
        int Status
        string Note
        datetime CreatedAt
    }

    SIMULATION_STEPS {
        int Id PK
        int SimulationId FK
        int StepNumber
        int Operation
        string StateData
        string Description
        string AffectedIndices
        datetime CreatedAt
    }

    PERFORMANCE_RESULTS {
        int Id PK
        int SimulationId FK
        double ExecutionTimeMs
        long Comparisons
        long Swaps
        long MemoryMetricBytes
        int ElementCount
        datetime CreatedAt
    }

    AI_CONVERSATIONS {
        int Id PK
        int UserId FK
        string Title
        datetime CreatedAt
    }

    AI_CONVERSATION_MESSAGES {
        int Id PK
        int ConversationId FK
        string Role
        string Content
        datetime CreatedAt
    }
```
