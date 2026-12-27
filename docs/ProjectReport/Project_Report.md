# AlgoVision — Proje Raporu

**Platform:** AlgoVision — AI-Powered Software Engineering Learning, Analysis and Design Platform  
**Referans Doküman:** Birleşik Gereksinim, Ürün Vizyonu, Mimari ve Geliştirme Dokümanı (16 Aralık 2026)  
**Teknoloji Yığını:** C# / .NET 8, Windows Forms + DevExpress 26.1.7, SQLite + EF Core 8, Python PolyMetric HTTP/JSON Sözleşmesi, xUnit

## 1. Özet
AlgoVision; algoritmaların adım adım görselleştirilmesi ve deneysel benchmark ölçümünü (Algorithm Lab), doğal dilden teknik mimari seçenekleri üreten **Idea-to-Architecture** modülünü, kaynak kod depolarını AST/metrik/bağımlılık/SOLID/güvenlik açısından analiz eden **Repository Intelligence** modülünü, kanıta dayalı **Engineering Advisor** asistanını ve DevExpress **XtraReport / DocumentViewer** raporlamasını tek platformda birleştirir.

## 2. Çözüm Katmanları (Bölüm 6)
1. `AlgoVision.Core`: Domain entity'leri, enumlar, sözleşme arayüzleri, DTO'lar, generic veri yapıları (`TreeNode<T>`, `Graph<T>`), PBKDF2-SHA256 güvenlik ve exception'lar.
2. `AlgoVision.Algorithms`: 21 algoritma (6 sıralama, 2 arama, 6 BST ekleme/arama/silme/dolaşma, 7 graf) — UI/DB/AI bağımlılığı olmadan saf çekirdek.
3. `AlgoVision.Analysis.Contracts`: PolyMetric HTTP/JSON istek/yanıt modelleri ve ortak `FindingContract` veri modeli.
4. `AlgoVision.Engine`: `SimulationEngine`, snapshot tabanlı `PlaybackController` (undo), `VisualizationController`, `BenchmarkService`, `ComplexityAnalyzer`, `SourceSafetyValidator`, `LocalStaticAnalyzer`, `ArchitectureDesignEngine` ve `IdeaArchitectureGenerator`.
5. `AlgoVision.DataAccess`: EF Core 8 SQLite `AlgoVisionDbContext`, Fluent API konfigürasyonları, `Repository<T>`, `UnitOfWork` ve `DbInitializer`.
6. `AlgoVision.AI`: Sağlayıcıdan bağımsız `IAssistantService` (Gemini, OpenAI ve çevrimdışı yerel fallback), `PromptBuilder`.
7. `AlgoVision.Business`: İş kuralları, doğrulayıcılar, mapper'lar, CRUD servisleri ve `ProjectAnalysisManager` / `IdeaSessionManager`.
8. `AlgoVision.Reporting`: DevExpress `XtraReport` şablonları, PDF, CSV/Excel, HTML ve Mermaid diyagram üretimi.
9. `AlgoVision.Application`: Use-case ve orkestrasyon katmanı (`AlgorithmLabUseCase`, `IdeaToArchitectureUseCase`, `RepositoryIntelligenceUseCase`, `EngineeringAdvisorUseCase`, `PlatformCoordinator`).
10. `AlgoVision.UI`: Dependency Injection tabanlı DevExpress WinForms masaüstü arayüzü (`AccordionControl`, `NavigationFrame`, `TileBar`, `GridControl`, `SearchControl`, `ChartControl`, `DiagramControl`, `DocumentViewer`, `VisualizerCanvas`).
11. `services/PolyMetric`: Bağımsız Python/FastAPI/Tree-sitter servisi entegrasyon sözleşmesi ve noktası.
