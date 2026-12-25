# AlgoVision — Veritabanı ve İlişki (ER) Diyagramı

AlgoVision veritabanı **SQLite** üzerinde **Entity Framework Core 8.0 Code-First** yaklaşımıyla yapılandırılmıştır (Birleşik Mimari Dokümanı Bölüm 9).

```mermaid
erDiagram
    USERS ||--o{ SIMULATIONS : "oluşturur (1:N)"
    USERS ||--o{ SAVED_DATASETS : "kaydeder (1:N)"
    USERS ||--o{ AI_CONVERSATIONS : "yapar (1:N)"
    USERS ||--o{ PROJECTS : "analiz eder (1:N)"
    USERS ||--o{ IDEA_SESSIONS : "tasarlar (1:N)"

    ALGORITHM_CATEGORIES ||--o{ ALGORITHMS : "barındırır (1:N)"
    ALGORITHMS ||--o{ SIMULATIONS : "yürütür (1:N)"
    SAVED_DATASETS ||--o{ SIMULATIONS : "kullanır (0..1:N)"
    SIMULATIONS ||--o{ SIMULATION_STEPS : "içerir (1:N)"
    SIMULATIONS ||--o| PERFORMANCE_RESULTS : "üretir (1:1)"

    AI_CONVERSATIONS ||--o{ AI_CONVERSATION_MESSAGES : "içerir (1:N)"

    PROJECTS ||--o{ REPOSITORY_ANALYSES : "sahiptir (1:N)"
    REPOSITORY_ANALYSES ||--o{ FINDINGS : "üretir (1:N)"
    REPOSITORY_ANALYSES ||--o{ RECOMMENDATIONS : "içerir (1:N)"
    FINDINGS ||--o{ RECOMMENDATIONS : "bağlanır (0..1:N)"

    IDEA_SESSIONS ||--o{ DESIGN_OPTIONS : "üretir (1:N)"
```
