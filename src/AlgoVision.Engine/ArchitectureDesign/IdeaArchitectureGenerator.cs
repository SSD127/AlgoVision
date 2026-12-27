using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Engine.ArchitectureDesign;

/// <summary>
/// Section 2.2 Idea-to-Architecture generator: extracts requirements, detects missing context,
/// avoids over-claiming certainty, and provides justified algorithm/pattern/architecture options.
/// </summary>
public class IdeaArchitectureGenerator
{
    public IdeaAnalysisResultDto AnalyzeIdea(IdeaAnalysisInputDto input)
    {
        var text = $"{input.ProblemStatement} {input.Clarifications} {input.Constraints}".ToLowerInvariant();
        var result = new IdeaAnalysisResultDto
        {
            Title = string.IsNullOrWhiteSpace(input.Title) ? "Yeni Sistem Tasarımı" : input.Title.Trim(),
            ProblemStatement = input.ProblemStatement.Trim()
        };

        // 1. Functional Requirements extraction
        if (ContainsAny(text, "kargo", "gönderi", "takip", "sipariş", "arama", "sorgu", "tracking"))
            result.FunctionalRequirements.Add("FR-1: Benzersiz takip/kayıt numarası ile hızlı arama ve durum takibi.");
        if (ContainsAny(text, "rota", "harita", "yol", "teslimat", "dağıtım", "en kısa", "graf", "route"))
            result.FunctionalRequirements.Add("FR-2: Dağıtım noktaları arasında maliyet/süre optimizasyonlu rota hesaplama.");
        if (ContainsAny(text, "firma", "entegrasyon", "sağlayıcı", "çoklu", "adapter", "eklenebil", "plugin"))
            result.FunctionalRequirements.Add("FR-3: Yeni iş ortaklarının/sağlayıcıların çekirdek kodu bozmadan entegre edilebilmesi.");
        if (ContainsAny(text, "kullanıcı", "giriş", "yetki", "rol", "hesap", "auth"))
            result.FunctionalRequirements.Add("FR-4: Kimlik doğrulama, rol/yetki kontrolü ve kullanıcı oturum yönetimi.");
        if (ContainsAny(text, "rapor", "analiz", "grafik", "pdf", "excel", "dışa aktar"))
            result.FunctionalRequirements.Add("FR-5: Analiz ve operasyon verilerinin raporlanıp dışa aktarılabilmesi.");
        if (result.FunctionalRequirements.Count == 0)
        {
            result.FunctionalRequirements.Add("FR-1: Temel alan varlıkları için CRUD, listeleme ve doğrulama akışları.");
            result.FunctionalRequirements.Add("FR-2: Kullanıcı senaryolarını koordine eden servis/API sözleşmesi.");
        }

        // 2. Non-functional Requirements
        // Only the matching requirements were added, so they are numbered here without gaps.
        for (int i = 0; i < result.FunctionalRequirements.Count; i++)
        {
            var requirement = result.FunctionalRequirements[i];
            result.FunctionalRequirements[i] = $"FR-{i + 1}{requirement[requirement.IndexOf(':')..]}";
        }

        result.NonFunctionalRequirements.Add("NFR-1 (Genişletilebilirlik): Yeni entegrasyon veya kuralların açık-kapalı (OCP) ilkesiyle eklenebilmesi.");
        result.NonFunctionalRequirements.Add("NFR-2 (Performans): Sorgulama ve sıralama işlemlerinin veri büyüdükçe öngörülebilir karmaşıklıkta kalması.");
        result.NonFunctionalRequirements.Add("NFR-3 (Güvenlik & Güvenilirlik): Girdi doğrulama, hata izolasyonu ve gizli bilgilerin kaynak kod dışında saklanması.");

        // 3. Ambiguity detection (Section 2.2: never claim one absolute answer on insufficient context)
        if (!ContainsAny(text, "kullanıcı sayısı", "trafik", "eşzamanlı", "saniye", "ölçek", "yük", "veri boyutu"))
            result.AmbiguitiesAndQuestions.Add("Beklenen günlük işlem hacmi ve eşzamanlı kullanıcı sayısı nedir? (Tek sunucu/SQLite vs ölçeklenebilir DB seçimini değiştirir)");
        if (!ContainsAny(text, "web", "masaüstü", "mobil", "desktop", "api", "winforms"))
            result.AmbiguitiesAndQuestions.Add("Hedef platform nedir? (Masaüstü uygulama, Web/API veya hibrit)");
        if (!ContainsAny(text, "gerçek zaman", "webhook", "senkron", "asenkron", "kuyruk", "bildirim"))
            result.AmbiguitiesAndQuestions.Add("Dış sistem güncellemeleri anlık webhook/bildirim mi yoksa periyodik sorgu (polling) ile mi alınacak?");
        if (!string.IsNullOrWhiteSpace(input.Clarifications))
            result.AmbiguitiesAndQuestions.Add("Ek bağlam dikkate alındı; kalan belirsizlikler mimari seçeneklerde varsayım olarak işaretlendi.");

        result.NeedsClarification = string.IsNullOrWhiteSpace(input.Clarifications) || result.AmbiguitiesAndQuestions.Count >= 2;

        // 4. Algorithm & Data Structure selection tied to problem signals
        var algorithms = new List<string>();
        var dataStructures = new List<string>();

        if (ContainsAny(text, "takip", "numara", "id", "arama", "sorgu", "anahtar", "hash"))
        {
            dataStructures.Add("Hash Table / Dictionary<string, T> + B-Tree İndeks: Takip/kayıt numarasıyla O(1) bellek içi veya O(log n) DB indeksli sorgulama.");
            algorithms.Add("Hash Lookup (O(1)) & Binary Search (O(log n)) sıralı zaman aralığı sorguları için.");
        }
        if (ContainsAny(text, "rota", "en kısa", "dağıtım", "yol", "graf", "ağ"))
        {
            dataStructures.Add("Adjacency List (Graph<T>) + PriorityQueue: Seyrek yol ağlarında bellek verimli temsil.");
            algorithms.Add("Dijkstra O((V+E) log V): Pozitif ağırlıklı rota maliyetleri için en kısa yol; negatif ceza maliyeti varsa Bellman-Ford.");
        }
        if (ContainsAny(text, "sıra", "öncelik", "kuyruk", "planlama", "zamanlama"))
        {
            dataStructures.Add("Min-Heap / PriorityQueue + Queue: Öncelikli işlem ve FIFO olay işleme.");
            algorithms.Add("Heap-tabanlı öncelik zamanlaması O(log n) ekleme/çıkarma.");
        }
        if (algorithms.Count == 0)
        {
            dataStructures.Add("İlişkisel Tablo + B-Tree İndeks + Repository soyutlaması.");
            algorithms.Add("Standart CRUD ve arama senaryoları için indekslenmiş sorgulama (ek karmaşık algoritma gerekmez).");
        }

        // 5. Design pattern justification (including NOT forcing patterns)
        var patterns = new List<string>();
        string patternNote;
        if (ContainsAny(text, "firma", "çoklu", "sağlayıcı", "ödeme", "kargo", "entegrasyon"))
        {
            patterns.Add("Strategy + Adapter: Farklı dış sağlayıcıların aynı sözleşme arkasında değiştirilebilir olması için.");
            patterns.Add("Factory Method: Konfigürasyona/seçime göre uygun sağlayıcıyı üretmek için.");
            if (ContainsAny(text, "bildirim", "takip", "durum", "olay"))
                patterns.Add("Observer / Domain Event: Durum değişikliklerinde bildirim ve log akışlarını çekirdekten ayırmak için.");
            patternNote = "Çoklu sağlayıcı ve durum bildirimi gereksinimi nedeniyle Strategy/Adapter/Observer uygundur; yalnızca 1-2 sabit tip olsaydı Factory gereksiz olurdu.";
        }
        else
        {
            patterns.Add("Repository + Dependency Injection (Temel katman ayrımı için yeterli).");
            patternNote = "Her probleme Strategy/Observer eklenmez; mevcut kapsamda yalnızca Repository ve DI yeterli, gereksiz desen karmaşıklığından kaçınılmalıdır.";
        }

        // Option 1: Modular Monolith (Recommended baseline)
        result.Options.Add(new DesignOptionDto
        {
            OptionName = "Seçenek A: Modüler Monolit (Önerilen Başlangıç)",
            ArchitectureStyle = ArchitectureStyle.ModularMonolith,
            Summary = "Tek dağıtım birimi içinde sınırları net modüller (Core, Application, Domain Services, Integrations, DataAccess). Başlangıç ve orta ölçek için en düşük operasyonel risk.",
            RecommendedAlgorithms = algorithms,
            RecommendedDataStructures = dataStructures,
            RecommendedPatterns = patterns,
            PatternJustification = patternNote,
            ApiDrafts = BuildApiDrafts(text),
            DataModelSummary = "Users, CoreEntities (örn. Shipments/Records), IntegrationProviders, AuditLogs/Events (1:N ilişkili, indekslenmiş anahtarlar).",
            Pros = new() { "Tek repo ve düşük dağıtım karmaşıklığı", "Modül sınırları sayesinde ileride servise bölünebilir", "Hızlı MVP teslimi ve kolay hata ayıklama" },
            Cons = new() { "Tüm modüller aynı süreçte ölçeklenir", "Ekip çok büyürse modül sınırı disiplini gerekir" },
            Assumptions = new() { "Orta düzey trafik (<1000 istek/sn)", "Tek veya küçük geliştirme ekibi" },
            Risks = new() { "Modüller arası doğrudan DB tablosu paylaşılırsa spagetti yapıya kayma riski." },
            RoadmapSteps = new() { "1. Çekirdek sözleşmeler & veri modeli", "2. İlk sağlayıcı/modül ile uçtan uca akış", "3. Otomatik testler & raporlama", "4. Yeni sağlayıcı/entegrasyonların eklenmesi" },
            UmlClassMermaid = BuildClassDiagram(result.Title, ContainsAny(text, "firma", "kargo", "sağlayıcı")),
            UmlSequenceMermaid = BuildSequenceDiagram(result.Title),
            UmlComponentMermaid = BuildComponentDiagram(isServiceOriented: false),
            Confidence = result.NeedsClarification ? ConfidenceLevel.Medium : ConfidenceLevel.High
        });

        // Option 2: Layered N-Tier Desktop/Classic
        result.Options.Add(new DesignOptionDto
        {
            OptionName = "Seçenek B: Klasik Katmanlı Mimari (N-Tier)",
            ArchitectureStyle = ArchitectureStyle.LayeredNTier,
            Summary = "UI → Business → DataAccess yatay katmanları. Akademik/NTP ve hızlı masaüstü projeleri için doğrudan anlaşılır yapı.",
            RecommendedAlgorithms = algorithms,
            RecommendedDataStructures = dataStructures,
            RecommendedPatterns = new() { "Repository Pattern", "Service Layer", "Factory (yalnızca çoklu algoritma/sağlayıcı varsa)" },
            PatternJustification = "Küçük ve tek ekibin geliştirdiği sistemlerde en sade desen seti yeterlidir.",
            ApiDrafts = BuildApiDrafts(text),
            DataModelSummary = "Katmanlı EF Core modelleri; SQLite veya PostgreSQL ile Code-First şema.",
            Pros = new() { "Öğrenme eğrisi çok düşük", "Klasik ORM/WinForms/Web araçlarıyla tam uyum" },
            Cons = new() { "Alan büyüdükçe Business katmanı şişebilir (God Service riski)" },
            Assumptions = new() { "Sınırlı entegrasyon sayısı", "Hızlı prototipleme önceliği" },
            Risks = new() { "İş kurallarının UI veya DataAccess içine sızması." },
            RoadmapSteps = new() { "1. Entity & DbContext", "2. Business servisleri", "3. UI ekranları & testler" },
            UmlClassMermaid = BuildClassDiagram(result.Title, false),
            UmlSequenceMermaid = BuildSequenceDiagram(result.Title),
            UmlComponentMermaid = BuildComponentDiagram(isServiceOriented: false),
            Confidence = ConfidenceLevel.High
        });

        // Option 3: Service-Oriented (only when scale/integration signals exist)
        if (ContainsAny(text, "yüksek", "mikroservis", "dağıtık", "entegrasyon", "çoklu", "python", "servis", "ölçek"))
        {
            result.Options.Add(new DesignOptionDto
            {
                OptionName = "Seçenek C: Servis Tabanlı Ayrık Mimari",
                ArchitectureStyle = ArchitectureStyle.ServiceOriented,
                Summary = "Çekirdek uygulama API'si + bağımsız çalışan entegrasyon/analiz worker servisleri (JSON/HTTP veya mesaj kuyruğu üzerinden).",
                RecommendedAlgorithms = algorithms,
                RecommendedDataStructures = dataStructures,
                RecommendedPatterns = patterns.Concat(new[] { "Outbox / Retry Queue: Dış servis kesintilerinde veri kaybını önlemek için." }).ToList(),
                PatternJustification = "Ağ sınırları devreye girdiği için dayanıklılık (Circuit Breaker / Retry) desenleri gerekir; küçük MVP için erken optimizasyondur.",
                ApiDrafts = BuildApiDrafts(text),
                DataModelSummary = "Servis başına ayrık veri şeması veya olay günlüğü (Event Log) destekli ilişkisel tablo.",
                Pros = new() { "Yoğun iş yükü olan analiz/entegrasyon servisleri bağımsız ölçeklenir", "Farklı dillerde (C# + Python gibi) servis yazılabilir" },
                Cons = new() { "Dağıtık hata ayıklama, ağ gecikmesi ve sürümleme maliyeti artar" },
                Assumptions = new() { "Ağır CPU/IO işi veya ayrı dilde servis ihtiyacı kesinleşmiştir" },
                Risks = new() { "Erken aşamada gereksiz operasyon yükü oluşturması." },
                RoadmapSteps = new() { "1. Ortak JSON/OpenAPI sözleşmesi", "2. Çekirdek API", "3. Ayrık worker/analiz servisi", "4. Dayanıklılık & izleme" },
                UmlClassMermaid = BuildClassDiagram(result.Title, true),
                UmlSequenceMermaid = BuildSequenceDiagram(result.Title),
                UmlComponentMermaid = BuildComponentDiagram(isServiceOriented: true),
                Confidence = ConfidenceLevel.Medium
            });
        }

        return result;
    }

    private static List<string> BuildApiDrafts(string text)
    {
        var endpoints = new List<string>
        {
            "POST /api/v1/items — Yeni kayıt oluşturma ve doğrulama",
            "GET  /api/v1/items/{id} — Tekil kayıt sorgulama"
        };
        if (ContainsAny(text, "kargo", "gönderi", "takip"))
            endpoints.Add("GET  /api/v1/shipments/track/{trackingNo} — Sağlayıcı bağımsız gönderi durum sorgusu");
        if (ContainsAny(text, "rota", "yol"))
            endpoints.Add("POST /api/v1/routes/optimize — En kısa/düşük maliyetli rota hesaplama");
        if (ContainsAny(text, "analiz", "rapor"))
            endpoints.Add("POST /api/v1/analyses — Analiz başlatma ve bulgu raporu üretme");
        return endpoints;
    }

    private static string BuildClassDiagram(string title, bool withProviderStrategy)
    {
        if (withProviderStrategy)
        {
            return """
classDiagram
    class ApplicationService {
        +ExecuteAsync(request)
    }
    class IProviderStrategy {
        <<interface>>
        +string ProviderName
        +ProcessAsync(payload)
    }
    class ConcreteProviderA {
        +ProcessAsync(payload)
    }
    class ConcreteProviderB {
        +ProcessAsync(payload)
    }
    class IRepository {
        <<interface>>
        +SaveAsync(entity)
        +GetByIdAsync(id)
    }
    ApplicationService --> IProviderStrategy
    ApplicationService --> IRepository
    IProviderStrategy <|.. ConcreteProviderA
    IProviderStrategy <|.. ConcreteProviderB
""";
        }

        return """
classDiagram
    class DomainService {
        +HandleAsync(command)
    }
    class CoreEntity {
        +int Id
        +DateTime CreatedAt
    }
    class IRepository {
        <<interface>>
        +GetByIdAsync(id)
        +AddAsync(entity)
    }
    DomainService --> IRepository
    IRepository ..> CoreEntity
""";
    }

    private static string BuildSequenceDiagram(string title) => """
sequenceDiagram
    participant User
    participant Presentation
    participant ApplicationService
    participant DomainEngine
    participant Repository
    User->>Presentation: İstek / Girdi
    Presentation->>ApplicationService: Doğrulanmış Komut
    ApplicationService->>DomainEngine: İş Mantığı / Algoritma
    DomainEngine-->>ApplicationService: Sonuç & Kanıt
    ApplicationService->>Repository: Kalıcı Kayıt
    Repository-->>ApplicationService: OK
    ApplicationService-->>Presentation: Yanıt DTO
""";

    private static string BuildComponentDiagram(bool isServiceOriented)
    {
        if (isServiceOriented)
        {
            return """
flowchart LR
    UI["Presentation / Client"] --> API["Core Application API"]
    API --> Domain["Domain & Business"]
    API --> Worker["External Service / Analyzer (HTTP/JSON)"]
    Domain --> DB[("SQLite / PostgreSQL")]
""";
        }

        return """
flowchart LR
    UI["Presentation Layer"] --> App["Application / UseCases"]
    App --> Biz["Business & Domain Engine"]
    Biz --> Data["DataAccess (EF Core)"]
    Data --> DB[("Database")]
""";
    }

    private static bool ContainsAny(string text, params string[] keywords) =>
        keywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase));
}
